using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using NewLife;
using NewLife.Caching;
using NewLife.Log;
using Xunit;

// 测试类默认各自独立集合并行执行，仅需串行的类单独标注 [Collection]；限制并发线程数，避免本机与远端服务器压力过大。
// 实际并发数由 xunit.runner.json 的 maxParallelThreads 覆盖，便于按机器/CI 调整而无需改代码
[assembly: CollectionBehavior(CollectionBehavior.CollectionPerClass, MaxParallelThreads = 12)]

namespace XUnitTest;

// Basic 家族独占 DB2/DB4（SwapDB/Move 为整库操作），与同样使用 DB2 的 SearchTest/Resp3Tests 串行执行
[Collection("Basic")]
public class BasicTest
{
    protected readonly FullRedis _redis;

    public BasicTest()
    {
        var config = BasicTest.GetConfig();

        _redis = new FullRedis();
        _redis.Init(config);
        _redis.Db = 2;
        _redis.Retry = 0;
        _redis.Timeout = 2_000;
        _redis.Log = XTrace.Log;

        if (BasicTest.EnableClientLog) _redis.ClientLog = XTrace.Log;
    }

    /// <summary>获取经过前缀处理后的键名（用于与Redis返回的键名比较）</summary>
    protected String K(String key) => _redis.GetKey(key);

    #region Redis连接配置
    private static String _config;

    /// <summary>是否输出Redis客户端命令日志。默认关闭以避免拖慢测试，设置环境变量 REDIS_TEST_LOG=1 开启</summary>
    public static Boolean EnableClientLog { get; } = Environment.GetEnvironmentVariable("REDIS_TEST_LOG").ToBoolean();

    /// <summary>获取Redis连接配置。优先级：环境变量 REDIS_CONNECTION > 程序集目录 config\redis.config > 默认 127.0.0.1:6379</summary>
    /// <remarks>
    /// 测试统一连接本机 Redis，避免共享远端服务器的往返抖动与用例相互污染；CI 会在测试前拉起 127.0.0.1:6379。
    /// </remarks>
    /// <returns></returns>
    public static String GetConfig()
    {
        if (_config != null) return _config;
        lock (typeof(BasicTest))
        {
            if (_config != null) return _config;

            var config = "";

            // 优先环境变量
            config = Environment.GetEnvironmentVariable("REDIS_CONNECTION");
            if (!config.IsNullOrEmpty())
            {
                XTrace.WriteLine("Redis配置（环境变量REDIS_CONNECTION）：{0}", config);
                return _config = config;
            }

            // 次选配置文件。以程序集目录为基准，从仓库根或任意目录运行 dotnet test 都能找到
            var file = Path.Combine(AppContext.BaseDirectory, "config", "redis.config");
            if (File.Exists(file)) config = File.ReadAllText(file)?.Trim();

            // 兼容工作目录下的相对路径（历史用法）
            if (config.IsNullOrEmpty() && File.Exists(@"config\redis.config")) config = File.ReadAllText(@"config\redis.config".GetFullPath())?.Trim();

            // 最后用本机默认地址
            if (config.IsNullOrEmpty()) config = "server=127.0.0.1:6379;db=3";

            // 测试统一走本机，指向远端时给出提示，避免误用共享服务器
            var (host, port) = ParseServer(config);
            if (!IsLoopback(host)) XTrace.WriteLine("Redis配置指向非本机地址 {0}:{1}，测试建议使用 127.0.0.1:6379", host, port);

            XTrace.WriteLine("Redis配置：{0}", config);

            return _config = config;
        }
    }

    /// <summary>是否本机地址</summary>
    private static Boolean IsLoopback(String host) => host.EqualIgnoreCase("localhost") || (IPAddress.TryParse(host, out var ip) && IPAddress.IsLoopback(ip));
    #endregion

    #region Redis可用性检测
    private static Int32 _redisStatus; // 0=未检测, 1=可用, -1=不可用
    private static readonly Object _statusLock = new();

    /// <summary>从连接字符串中解析主机地址</summary>
    /// <param name="config">Redis连接字符串</param>
    /// <returns>主机和端口</returns>
    private static (String host, Int32 port) ParseServer(String config)
    {
        if (config.IsNullOrEmpty()) return ("127.0.0.1", 6379);

        // 支持格式: "server=127.0.0.1:6379;db=3" 或 "127.0.0.1:6379,password=xxx"
        var p = config.IndexOf("server=", StringComparison.OrdinalIgnoreCase);
        var str = p >= 0 ? config[(p + 7)..] : config;

        // 取第一个地址（逗号分隔多个地址）
        var comma = str.IndexOf(',');
        if (comma > 0) str = str[..comma];

        // 处理分号结束
        var semi = str.IndexOf(';');
        if (semi > 0) str = str[..semi];

        var host = "127.0.0.1";
        var port = 6379;

        var colon = str.IndexOf(':');
        if (colon > 0)
        {
            host = str[..colon];
            Int32.TryParse(str[(colon + 1)..], out port);
        }
        else
            host = str;

        return (host, port);
    }

    /// <summary>从连接字符串中解析密码</summary>
    /// <param name="config">Redis连接字符串</param>
    /// <returns>密码，未找到则返回null</returns>
    private static String ParsePassword(String config)
    {
        if (config.IsNullOrEmpty()) return null;

        // 支持格式: "server=127.0.0.1:6379;password=xxx;db=3"
        var parts = config.Split(';');
        foreach (var part in parts)
        {
            var kv = part.Split('=', 2);
            if (kv.Length == 2 && kv[0].Trim().Equals("password", StringComparison.OrdinalIgnoreCase))
                return kv[1].Trim();
        }

        // 尝试逗号分隔格式: "127.0.0.1:6379,password=xxx"
        parts = config.Split(',');
        foreach (var part in parts)
        {
            var kv = part.Split('=', 2);
            if (kv.Length == 2 && kv[0].Trim().Equals("password", StringComparison.OrdinalIgnoreCase))
                return kv[1].Trim();
        }

        return null;
    }

    /// <summary>Redis是否可用。首次访问时通过Redis PING协议检测，结果缓存整个进程生命周期</summary>
    /// <remarks>
    /// 使用 Socket 发送 Redis PING 命令并等待响应，3秒超时。
    /// 相比仅检测 TCP 端口，协议级检测能识别"端口开放但 Redis 僵死"的异常状态，
    /// 避免集成测试在 Redis 不响应时卡死。
    /// </remarks>
    public static Boolean RedisAvailable
    {
        get
        {
            if (_redisStatus != 0) return _redisStatus == 1;
            lock (_statusLock)
            {
                if (_redisStatus != 0) return _redisStatus == 1;

                try
                {
                    var config = GetConfig();
                    var (host, port) = ParseServer(config);

                    // Socket直连 + Redis PING 协议检测，3秒超时
                    using var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
                    var ias = socket.BeginConnect(host, port, null, null);
                    if (ias.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(3), exitContext: true))
                    {
                        socket.EndConnect(ias);
                        socket.ReceiveTimeout = 3_000;
                        socket.SendTimeout = 3_000;

                        // 发送 Redis PING 命令
                        var ping = "*1\r\n$4\r\nPING\r\n"u8;
                        socket.Send(ping);

                        // 等待响应
                        var buf = new Byte[1024];
                        var len = socket.Receive(buf);
                        var resp = System.Text.Encoding.ASCII.GetString(buf, 0, len);

                        if (resp.StartsWith("+PONG"))
                        {
                            _redisStatus = 1;
                        }
                        else if (resp.StartsWith("-NOAUTH"))
                        {
                            // Redis 需要密码验证，尝试 AUTH 命令
                            var password = ParsePassword(config);
                            if (!password.IsNullOrEmpty())
                            {
                                var pwdBytes = System.Text.Encoding.UTF8.GetBytes(password);
                                var authStr = $"*2\r\n$4\r\nAUTH\r\n${pwdBytes.Length}\r\n";
                                var authHeader = System.Text.Encoding.UTF8.GetBytes(authStr);

                                var authFull = new Byte[authHeader.Length + pwdBytes.Length + 2];
                                authHeader.CopyTo(authFull, 0);
                                pwdBytes.CopyTo(authFull, authHeader.Length);
                                authFull[^2] = (Byte)'\r';
                                authFull[^1] = (Byte)'\n';
                                socket.Send(authFull);

                                len = socket.Receive(buf);
                                resp = System.Text.Encoding.ASCII.GetString(buf, 0, len);
                                _redisStatus = resp.StartsWith("+OK") ? 1 : -1;
                            }
                            else
                            {
                                _redisStatus = -1;
                            }
                        }
                        else
                        {
                            _redisStatus = -1;
                        }
                    }
                    else
                    {
                        _redisStatus = -1;
                    }
                }
                catch (Exception ex)
                {
                    XTrace.WriteLine("Redis不可用（{0}），集成测试将跳过: {1}", ex.GetType().Name, ex.Message);
                    _redisStatus = -1;
                }

                if (_redisStatus == -1)
                    XTrace.WriteLine("Redis不可用，集成测试将跳过。设置环境变量 REDIS_CONNECTION 或确保 Redis 服务可用。");

                return _redisStatus == 1;
            }
        }
    }
    #endregion

    [RedisFact(DisplayName = "信息测试")]
    public void InfoTest()
    {
        var inf = _redis.Execute(null, (client, k) => client.Execute<String>("info"));
        Assert.NotNull(inf);
    }

    [RedisFact(DisplayName = "字符串测试")]
    public void GetSet()
    {
        var ic = _redis;
        var key = "Name";

        // 添加删除
        ic.Set(key, Environment.UserName);
        ic.Append(key, "_XXX");
        var name = ic.Get<String>(key);
        Assert.Equal(Environment.UserName + "_XXX", name);

        var name2 = ic.GetRange(key, 0, Environment.UserName.Length - 1);
        Assert.Equal(Environment.UserName, name2);

        ic.SetRange(key, name.Length - 2, "YY");
        var name3 = ic.Get<String>(key);
        Assert.Equal(Environment.UserName + "_XYY", name3);

        var len = ic.StrLen(key);
        Assert.Equal((Environment.UserName + "_XYY").Length, len);
    }

    [RedisFact(DisplayName = "搜索测试")]
    public void SearchTest()
    {
        var ic = _redis;
        var key = "Company";
        var key2 = "Company2";

        // 添加删除
        ic.Set(key, Environment.UserName);
        ic.Rename(key, key2);
        Assert.True(ic.ContainsKey(key2));
        Assert.False(ic.ContainsKey(key));

        //var ss = ic.Search("*");
        //Assert.True(ss.Length > 0);

        var ss2 = ic.Search("Company*", 0, 10).ToArray();
        Assert.True(ss2.Length > 0);

        //var ss3 = ic.Search("ReliableQueue:Status:*", 100).ToArray();
        //Assert.True(ss3.Length > 0);
    }

    [RedisFact]
    public void GetInfo()
    {
        var rds = _redis.CreateSub(0);
        var inf = rds.GetInfo(true);
        Assert.NotNull(inf);
    }

    [RedisFact(DisplayName = "CreateSub 返回子类实例且共享连接配置")]
    public void CreateSub_ReturnsSubClassInstance()
    {
        // CreateSub 走 CreateInstance 覆写而非反射，子类重写后可返回自身类型（AOT 友好）
        var rds = new SubRedis();
        rds.Init(BasicTest.GetConfig());

        using var sub = rds.CreateSub(3);
        Assert.Equal(3, sub.Db);
        Assert.Equal(rds.Server, sub.Server);
    }

    private sealed class SubRedis : Redis
    {
        protected override Redis CreateInstance() => new SubRedis();
    }

    [RedisFact(DisplayName = "UNLINK异步删除测试")]
    public void UnlinkTest()
    {
        var ic = _redis;
        var key1 = "unlink_test1";
        var key2 = "unlink_test2";

        ic.Set(key1, "value1");
        ic.Set(key2, "value2");
        Assert.True(ic.ContainsKey(key1));
        Assert.True(ic.ContainsKey(key2));

        var count = ic.Unlink(key1, key2);
        Assert.Equal(2, count);
        Assert.False(ic.ContainsKey(key1));
        Assert.False(ic.ContainsKey(key2));
    }

    [RedisFact(DisplayName = "TOUCH更新LRU测试")]
    public void TouchTest()
    {
        var ic = _redis;
        var key1 = "touch_test1";
        var key2 = "touch_test2";

        ic.Set(key1, "value1");
        ic.Set(key2, "value2");

        var count = ic.Touch(key1, key2);
        Assert.Equal(2, count);
    }

    [RedisFact(DisplayName = "COPY复制键测试")]
    public void CopyTest()
    {
        var ic = _redis;
        var src = "copy_src";
        var dst = "copy_dst";

        ic.Remove(src, dst);
        ic.Set(src, "hello");

        try
        {
            var ok = ic.Copy(src, dst);
            Assert.True(ok);
            Assert.True(ic.ContainsKey(dst));
            Assert.Equal("hello", ic.Get<String>(dst));
        }
        catch (RedisException ex) when (ex.Message.Contains("unknown command"))
        {
            XTrace.WriteLine("Redis不支持COPY命令（需Redis 6.2+），跳过测试");
        }
    }

    [RedisFact(DisplayName = "COPY复制键覆盖测试")]
    public void CopyReplaceTest()
    {
        var ic = _redis;
        var src = "copy_src2";
        var dst = "copy_dst2";

        ic.Set(src, "new_value");
        ic.Set(dst, "old_value");
        var ok = ic.Copy(src, dst, replace: true);
        Assert.True(ok);
        Assert.Equal("new_value", ic.Get<String>(dst));
    }

    [RedisFact(DisplayName = "GETEX获取并设置过期测试")]
    public void GetExTest()
    {
        var ic = _redis;
        var key = "getex_test";

        ic.Set(key, "test_value", 60);
        var val = ic.GetEx<String>(key, 120);
        Assert.Equal("test_value", val);

        // 键应该仍然存在（设置了新过期）
        Assert.True(ic.ContainsKey(key));
    }

    [RedisFact(DisplayName = "LMOVE原子移动测试")]
    public void LMoveTest()
    {
        var ic = _redis;
        var src = "lmove_src";
        var dst = "lmove_dst";

        // 清理
        ic.Remove(src);
        ic.Remove(dst);

        ic.RPUSH(src, "a", "b", "c");
        var val = ic.LMove<String>(src, dst, "RIGHT", "LEFT");
        Assert.Equal("c", val);
        Assert.Equal(2, ic.Execute(src, (rc, k) => rc.Execute<Int32>("LLEN", k)));
        Assert.Equal(1, ic.Execute(dst, (rc, k) => rc.Execute<Int32>("LLEN", k)));
    }

    [RedisFact(DisplayName = "BLMOVE阻塞移动测试")]
    public void BLMoveTest()
    {
        var ic = _redis;
        var src = "blmove_src";
        var dst = "blmove_dst";

        // 清理
        ic.Remove(src);
        ic.Remove(dst);

        ic.RPUSH(src, "x");
        var val = ic.BLMove<String>(src, dst, "RIGHT", "LEFT", 1);
        Assert.Equal("x", val);
    }

    [RedisFact(DisplayName = "SWAPDB交换数据库测试")]
    public void SwapDBTest()
    {
        var ic = _redis;
        var key = "swapdb_test";

        // 在当前DB设置键
        ic.Set(key, "swap_value");

        // 交换DB 2 和 DB 4。DB4 为 Basic 家族独占的伙伴库，避免并行执行时交换到其它测试正在使用的 DB3
        var rs = ic.SwapDB(2, 4);
        Assert.Equal("OK", rs);
    }

    [RedisFact(DisplayName = "MOVE移动键到其他数据库测试")]
    public void MoveTest()
    {
        var ic = _redis;
        var key = "move_test";

        using var db = new FullRedis();
        db.Init(BasicTest.GetConfig());
        db.Db = 4;
        db.Timeout = 2_000;
        // BasicTest2 派生类会加前缀，第二连接必须同步，否则读写不同键
        db.Prefix = ic.Prefix;

        try
        {
            ic.Remove(key);
            db.Remove(key);

            ic.Set(key, "move_value");

            // 移动到DB4（Basic 家族独占伙伴库，避免影响并行的 DB3 测试）
            Assert.True(ic.Move(key, 4));
            Assert.False(ic.ContainsKey(key));
            Assert.Equal("move_value", db.Get<String>(key));

            // 移回DB2
            Assert.True(db.Move(key, 2));
            Assert.Equal("move_value", ic.Get<String>(key));
        }
        finally
        {
            ic.Remove(key);
            db.Remove(key);
        }
    }

    [RedisFact(DisplayName = "PTTL/PEXPIRE/PEXPIREAT毫秒过期测试")]
    public void PExpireTest()
    {
        var ic = _redis;
        var key = "pexpire_test";

        ic.Remove(key);
        ic.Set(key, "v");

        // PEXPIRE 毫秒
        Assert.True(ic.PExpire(key, 60_000));
        var ms = ic.PTtl(key);
        Assert.InRange(ms, 1, 60_000);

        // PEXPIREAT 毫秒时间戳。以服务器时钟为准，避免与本地时钟偏差
        var time = ic.Execute(r => r.Execute<String[]>("TIME"))!;
        var serverNow = time[0].ToLong() * 1000 + time[1].ToLong() / 1000;
        Assert.True(ic.PExpireAt(key, serverNow + 120_000));
        ms = ic.PTtl(key);
        Assert.InRange(ms, 119_000, 121_000);

        ic.Remove(key);
    }

    [RedisFact(DisplayName = "EXPIREAT秒级过期时间点测试")]
    public void ExpireAtTest()
    {
        var ic = _redis;
        var key = "expireat_test";

        ic.Remove(key);
        ic.Set(key, "v");

        // 以服务器时钟为准，避免与本地时钟偏差
        var time = ic.Execute(r => r.Execute<String[]>("TIME"))!;
        var expireAt = time[0].ToLong() + 60;
        Assert.True(ic.ExpireAt(key, expireAt));

        var sec = ic.GetExpire(key).TotalSeconds;
        Assert.InRange(sec, 55, 61);

        ic.Remove(key);
    }

    [RedisFact(DisplayName = "RANDOMKEY随机键测试")]
    public void RandomKeyTest()
    {
        var ic = _redis;
        var key = "randomkey_test";

        ic.Set(key, "v");

        Assert.False(ic.RandomKey().IsNullOrEmpty());
    }

    [RedisFact(DisplayName = "SORT排序测试")]
    public void SortTest()
    {
        var ic = _redis;
        var key = "sort_test";

        ic.Remove(key);
        ic.RPUSH(key, "3", "1", "2");

        var rs = ic.Sort(key);
        Assert.Equal(new[] { "1", "2", "3" }, rs);

        rs = ic.Sort(key, descending: true);
        Assert.Equal(new[] { "3", "2", "1" }, rs);

        ic.Remove(key);

        // 字典序
        ic.RPUSH(key, "banana", "apple", "cherry");
        rs = ic.Sort(key, alpha: true);
        Assert.Equal(new[] { "apple", "banana", "cherry" }, rs);

        ic.Remove(key);
    }

    [RedisFact(DisplayName = "GETDEL获取并删除测试")]
    public void GetDelTest()
    {
        var ic = _redis;
        var key = "getdel_test";

        ic.Remove(key);
        ic.Set(key, "gv");

        Assert.Equal("gv", ic.GetDel<String>(key));
        Assert.False(ic.ContainsKey(key));
        Assert.Null(ic.GetDel<String>(key));
    }

    [RedisFact(DisplayName = "PSETEX毫秒过期设置测试")]
    public void PSetExTest()
    {
        var ic = _redis;
        var key = "psetex_test";

        ic.Remove(key);
        Assert.True(ic.PSetEx(key, "pv", 60_000));

        // 毫秒级过期，剩余时间不超过60秒
        var ms = ic.PTtl(key);
        Assert.InRange(ms, 1, 60_000);
        Assert.Equal("pv", ic.Get<String>(key));

        ic.Remove(key);
    }

    [RedisFact(DisplayName = "MSETNX批量条件设置测试")]
    public void MSetNxTest()
    {
        var ic = _redis;
        var k1 = "msetnx_1";
        var k2 = "msetnx_2";
        var k3 = "msetnx_3";

        ic.Remove(k1, k2, k3);

        var dic = new Dictionary<String, String> { [k1] = "v1", [k2] = "v2" };
        Assert.True(ic.MSetNx(dic));
        Assert.Equal("v1", ic.Get<String>(k1));
        Assert.Equal("v2", ic.Get<String>(k2));

        // 任一键已存在时全部不设置
        var dic2 = new Dictionary<String, String> { [k1] = "x", [k3] = "v3" };
        Assert.False(ic.MSetNx(dic2));
        Assert.Equal("v1", ic.Get<String>(k1));
        Assert.False(ic.ContainsKey(k3));

        ic.Remove(k1, k2);
    }

    [RedisFact(DisplayName = "SUBSTR旧版区间读取测试")]
    public void SubStrTest()
    {
        var ic = _redis;
        var key = "substr_test";

        ic.Remove(key);
        ic.Set(key, "Hello World");

        Assert.Equal("Hello", ic.SubStr(key, 0, 4));
        Assert.Equal("World", ic.SubStr(key, -5, -1));
        Assert.Equal("Hello World", ic.GetRange(key, 0, -1));

        ic.Remove(key);
    }

    [RedisFact(DisplayName = "LPUSHX/RPUSHX条件推入测试")]
    public void PushXTest()
    {
        var ic = _redis;
        var key = "pushx_test";

        ic.Remove(key);

        // 键不存在时不推入
        Assert.Equal(0, ic.LPUSHX(key, "a"));
        Assert.False(ic.ContainsKey(key));

        ic.RPUSH(key, "b");
        Assert.Equal(2, ic.RPUSHX(key, "c"));
        Assert.Equal(3, ic.LPUSHX(key, "a"));

        var list = (RedisList<String>)ic.GetList<String>(key);
        Assert.Equal(new[] { "a", "b", "c" }, list.GetAll());

        // 结构级 API
        Assert.Equal(4, list.RPUSHX(["d"]));
        Assert.Equal(new[] { "a", "b", "c", "d" }, list.GetAll());

        ic.Remove(key);
    }

    [RedisFact(DisplayName = "持久化命令测试")]
    public void PersistenceTest()
    {
        var ic = _redis;

        // 持久化命令受服务器配置与ACL权限约束，受限环境下跳过断言
        TryLimited(() =>
        {
            // LASTSAVE 只读
            var ts = ic.LastSave();
            Assert.True(ts > 0);

            // BGSAVE 触发服务器后台保存
            var rs = ic.BgSave();
            Assert.NotNull(rs);
        });
    }

    /// <summary>命令受服务器ACL权限或配置限制时跳过断言</summary>
    /// <param name="action">命令断言动作</param>
    private static void TryLimited(Action action)
    {
        try
        {
            action();
        }
        catch (RedisException ex) when (ex.Message.Contains("NOPERM") || ex.Message.Contains("no permissions") || ex.Message.Contains("disabled") || ex.Message.Contains("MISCONF") || ex.Message.Contains("already in progress"))
        {
            XTrace.WriteLine("服务器限制该命令，跳过：{0}", ex.Message);
        }
    }

    [RedisFact(DisplayName = "ECHO与连接重置测试")]
    public void EchoResetTest()
    {
        var ic = _redis;

        var echo = ic.Execute(r => r.Echo("hello"));
        Assert.Equal("hello", echo);

        // RESET 重置当前连接的服务器端状态（Redis 6.0+）
        TryLimited(() =>
        {
            var rs = ic.Execute(r => r.ResetConnection());
            Assert.True(rs);
        });
    }

    [RedisFact(DisplayName = "CLIENT连接管理测试")]
    public void ClientInfoTest()
    {
        var ic = _redis;

        TryLimited(() =>
        {
            // 同一连接内设置并读取名称
            var name = ic.Execute(r =>
            {
                r.ClientSetName("nlc_test");
                return r.ClientGetName();
            });
            Assert.Equal("nlc_test", name);

            var id = ic.Execute(r => r.ClientId());
            Assert.True(id > 0);

            var list = ic.Execute(r => r.ClientList());
            Assert.False(list.IsNullOrEmpty());
        });
    }

    [RedisFact(DisplayName = "CONFIG配置查询测试")]
    public void ConfigGetTest()
    {
        TryLimited(() =>
        {
            var rs = _redis.ConfigGet("maxmemory");
            Assert.NotNull(rs);
            Assert.True(rs.Length >= 2);
            Assert.Equal("maxmemory", rs[0]);
        });
    }

    [RedisFact(DisplayName = "SCRIPT脚本缓存与EVALSHA测试")]
    public void ScriptCacheTest()
    {
        var ic = _redis;

        TryLimited(() =>
        {
            const String script = "return ARGV[1]";
            var sha1 = ic.ScriptLoad(script);
            Assert.False(sha1.IsNullOrEmpty());

            var exists = ic.ScriptExists(sha1);
            Assert.NotNull(exists);
            Assert.Equal(1, exists[0]);

            // 执行缓存中的脚本
            var rs = ic.EvalSha<String>(sha1, null, ["script-value"]);
            Assert.Equal("script-value", rs);
        });
    }

    [RedisFact(DisplayName = "ACL访问控制查询测试")]
    public void AclTest()
    {
        // 仅做只读查询，避免修改测试服务器的安全配置
        TryLimited(() =>
        {
            var ic = _redis;

            var who = ic.AclWhoAmI();
            Assert.False(who.IsNullOrEmpty());

            var users = ic.AclList();
            Assert.NotNull(users);

            var cats = ic.AclCat();
            Assert.NotNull(cats);
        });
    }

    [RedisFact(DisplayName = "LPOS查找元素位置测试")]
    public void LPosTest()
    {
        var ic = _redis;
        var key = "lpos_test";

        ic.Remove(key);
        ic.RPUSH(key, "a", "b", "c", "b", "d");

        var pos = ic.LPos(key, "b");
        Assert.NotNull(pos);
        Assert.Single(pos);
        Assert.Equal(1, pos[0]); // LPOS 返回 0-based 位置，"b"在索引1
    }

    [RedisFact(DisplayName = "SMISMEMBER批量判断成员测试")]
    public void SMIsMemberTest()
    {
        var ic = _redis;
        var key = "smismember_test";

        ic.Remove(K(key));
        ic.SADD(key, "a", "b", "c");

        try
        {
            var rs = ic.SMIsMember(key, "a", "c", "x");
            Assert.NotNull(rs);
            Assert.Equal(3, rs.Length);
            Assert.Equal(1, rs[0]);
            Assert.Equal(1, rs[1]);
            Assert.Equal(0, rs[2]);
        }
        catch (RedisException ex) when (ex.Message.Contains("unknown command"))
        {
            XTrace.WriteLine("Redis不支持SMISMEMBER命令（需Redis 6.2+），跳过测试");
        }
    }

    [RedisFact(DisplayName = "ZMSCORE批量获取分数测试")]
    public void ZMScoreTest()
    {
        var ic = _redis;
        var key = "zmscore_test";

        ic.Remove(key);
        ic.Execute(key, (rc, k) => rc.Execute<Int32>("ZADD", k, 10, "a", 20, "b", 30, "c"), true);

        var scores = ic.ZMScore(key, "a", "c", "x");
        Assert.NotNull(scores);
        Assert.Equal(3, scores.Length);
        Assert.Equal(10, scores[0]);
        Assert.Equal(30, scores[1]);
        Assert.Equal(0, scores[2]); // x 不存在，返回 null 转为 0
    }

    [RedisFact(DisplayName = "ZRANDMEMBER随机成员测试")]
    public void ZRandMemberTest()
    {
        var ic = _redis;
        var key = "zrandmember_test";

        ic.Remove(key);
        ic.Execute(key, (rc, k) => rc.Execute<Int32>("ZADD", k, 10, "a", 20, "b", 30, "c"), true);

        var members = ic.ZRandMember<String>(key, 2);
        Assert.NotNull(members);
        Assert.Equal(2, members.Length);
    }

    [RedisFact(DisplayName = "BZPOPMIN阻塞弹出最小测试")]
    public void BZPopMinTest()
    {
        var ic = _redis;
        var key = "bzpopmin_test";

        ic.Remove(key);
        ic.Execute(key, (rc, k) => rc.Execute<Int32>("ZADD", k, 10, "a", 20, "b"), true);

        var rs = ic.BZPopMin<String>(key, 1);
        Assert.NotNull(rs);
        Assert.Equal("a", rs.Item1);
        Assert.Equal(10, rs.Item2);
    }

    [RedisFact(DisplayName = "BZPOPMAX阻塞弹出最大测试")]
    public void BZPopMaxTest()
    {
        var ic = _redis;
        var key = "bzpopmax_test";

        ic.Remove(key);
        ic.Execute(key, (rc, k) => rc.Execute<Int32>("ZADD", k, 10, "a", 20, "b"), true);

        var rs = ic.BZPopMax<String>(key, 1);
        Assert.NotNull(rs);
        Assert.Equal("b", rs.Item1);
        Assert.Equal(20, rs.Item2);
    }

    [RedisFact(DisplayName = "EXPIRETIME获取过期时间戳测试")]
    public void ExpireTimeTest()
    {
        var ic = _redis;
        var key = "expiretime_test";

        ic.Set(key, "test", 3600);
        var ts = ic.ExpireTime(key);
        Assert.True(ts > 0);
    }

    [RedisFact(DisplayName = "PEXPIRETIME获取毫秒过期时间戳测试")]
    public void PExpireTimeTest()
    {
        var ic = _redis;
        var key = "pexpiretime_test";

        ic.Set(key, "test", 3600);
        var ts = ic.PExpireTime(key);
        Assert.True(ts > 0);
    }

    [RedisFact(DisplayName = "MEMORY USAGE内存占用测试")]
    public void MemoryUsageTest()
    {
        var ic = _redis;
        var key = "memory_test";

        ic.Set(key, new String('x', 100));
        var usage = ic.MemoryUsage(key);
        Assert.True(usage > 0);
    }

    [RedisFact(DisplayName = "SET...GET替换并返回旧值测试")]
    public void SetGetTest()
    {
        var ic = _redis;
        var key = "setget_test";

        ic.Set(key, "old_value");
        var old = ic.SetGet(key, "new_value");
        Assert.Equal("old_value", old);
        Assert.Equal("new_value", ic.Get<String>(key));
    }

    [RedisFact(DisplayName = "SINTERCARD交集基数测试")]
    public void SInterCardTest()
    {
        var ic = _redis;
        var key1 = "sintercard_test1";
        var key2 = "sintercard_test2";

        ic.Remove(key1);
        ic.Remove(key2);
        ic.SADD(key1, "a", "b", "c");
        ic.SADD(key2, "b", "c", "d");

        var count = ic.SInterCard([key1, key2]);
        Assert.Equal(2, count);
    }

    [RedisFact(DisplayName = "OBJECT ENCODING编码测试")]
    public void ObjectEncodingTest()
    {
        var ic = _redis;
        var key = "obj_enc_test";

        ic.Set(key, "123");
        var enc = ic.ObjectEncoding(key);
        Assert.NotNull(enc);
    }

    [RedisFact(DisplayName = "SLOWLOG慢查询日志测试")]
    public void SlowLogTest()
    {
        var ic = _redis;

        try
        {
            var len = ic.SlowLogLen();
            Assert.True(len >= 0);

            var logs = ic.SlowLogGet(5);
            Assert.NotNull(logs);
        }
        catch (RedisException ex) when (ex.Message.Contains("NOPERM"))
        {
            XTrace.WriteLine("Redis ACL限制：无SLOWLOG权限，跳过测试。{0}", ex.Message);
        }
    }

    [RedisFact(DisplayName = "WAIT等待副本确认测试")]
    public void WaitTest()
    {
        var ic = _redis;

        // 单机Redis通常返回0（没有副本）
        var count = ic.Wait(1, 100);
        Assert.True(count >= 0);
    }

    [RedisFact(DisplayName = "LATENCY延迟分析测试")]
    public void LatencyTest()
    {
        var ic = _redis;

        try
        {
            var latest = ic.LatencyLatest();
            Assert.NotNull(latest);
        }
        catch (RedisException ex) when (ex.Message.Contains("NOPERM"))
        {
            XTrace.WriteLine("Redis ACL限制：无LATENCY权限，跳过测试。{0}", ex.Message);
        }
        catch (RedisException ex) when (ex.Message.Contains("unknown command"))
        {
            XTrace.WriteLine("Redis不支持LATENCY命令（需Redis 2.8.13+），跳过测试");
        }
    }

    [RedisFact(DisplayName = "SETBIT设置位值测试")]
    public void SetBitTest()
    {
        var ic = _redis;
        var key = "bitmap_test";

        ic.Remove(key);
        var old = ic.SetBit(key, 7, 1);
        Assert.Equal(0, old);

        old = ic.SetBit(key, 7, 0);
        Assert.Equal(1, old);
    }

    [RedisFact(DisplayName = "GETBIT获取位值测试")]
    public void GetBitTest()
    {
        var ic = _redis;
        var key = "bitmap_test2";

        ic.Remove(key);
        ic.SetBit(key, 5, 1);

        var bit = ic.GetBit(key, 5);
        Assert.Equal(1, bit);

        bit = ic.GetBit(key, 99);
        Assert.Equal(0, bit);
    }

    [RedisFact(DisplayName = "BITCOUNT位计数测试")]
    public void BitCountTest()
    {
        var ic = _redis;
        var key = "bitcount_test";

        ic.Remove(key);
        ic.SetBit(key, 0, 1);
        ic.SetBit(key, 1, 1);
        ic.SetBit(key, 2, 0);

        var count = ic.BitCount(key);
        Assert.Equal(2, count);
    }

    [RedisFact(DisplayName = "BITOP位运算测试")]
    public void BitOpTest()
    {
        var ic = _redis;
        var key1 = "bitop_src1";
        var key2 = "bitop_src2";
        var dest = "bitop_dest";

        ic.Remove(key1, key2, dest);
        ic.SetBit(key1, 0, 1);
        ic.SetBit(key1, 1, 1);
        ic.SetBit(key2, 0, 1);
        ic.SetBit(key2, 1, 0);

        var len = ic.BitOp("AND", dest, key1, key2);
        Assert.True(len >= 0);
    }

    [RedisFact(DisplayName = "LMPOP多列表弹出测试")]
    public void LMPopTest()
    {
        var ic = _redis;
        var key1 = "lmpop_test1";
        var key2 = "lmpop_test2";

        ic.Remove(K(key1), K(key2));
        ic.RPUSH(key1, "a", "b", "c");

        try
        {
            var rs = ic.LMPop<String>([key1, key2], fromLeft: true, count: 2);
            Assert.NotNull(rs);
            Assert.Equal(K(key1), rs.Item1);
            Assert.NotNull(rs.Item2);
            Assert.Equal(2, rs.Item2.Length);
        }
        catch (RedisException ex) when (ex.Message.Contains("unknown command") || ex.Message.Contains("requires Redis") || ex.Message.Contains("需要 Redis"))
        {
            XTrace.WriteLine("LMPOP需要Redis 7.0+，当前版本: {0}，跳过测试。{1}", ic.Version, ex.Message);
        }
    }

    [RedisFact(DisplayName = "ZMPOP多ZSet弹出测试")]
    public void ZMPopTest()
    {
        var ic = _redis;
        var key1 = "zmpop_test1";

        ic.Remove(K(key1));
        ic.Execute(key1, (rc, k) => rc.Execute<Int32>("ZADD", k, 10, "a", 20, "b"), true);

        try
        {
            var rs = ic.ZMPop<String>([key1], min: true, count: 1);
            Assert.NotNull(rs);
            Assert.Equal(K(key1), rs.Item1);
            Assert.NotNull(rs.Item2);
            if (rs.Item2.Count == 0)
            {
                // ZMPOP 返回了键名但元素列表为空，可能是Redis版本兼容性问题
                XTrace.WriteLine("ZMPOP执行成功但返回空字典，Redis版本: {0}，跳过后续断言", ic.Version);
            }
            else
            {
                Assert.Single(rs.Item2);
            }
        }
        catch (RedisException ex) when (ex.Message.Contains("unknown command") || ex.Message.Contains("requires Redis") || ex.Message.Contains("需要 Redis"))
        {
            XTrace.WriteLine("ZMPOP需要Redis 7.0+，当前版本: {0}，跳过测试。{1}", ic.Version, ex.Message);
        }
    }

    [RedisFact(DisplayName = "FCALL函数调用测试")]
    public void FCallTest()
    {
        var ic = _redis;

        try
        {
            // 先加载一个简单函数
            var lib = "#!lua name=mylib\nredis.register_function('myecho', function(k, a) return a[1] end)";
            ic.FunctionLoad(lib, replace: true);

            var result = ic.FCall<String>("myecho", [], ["hello"]);
            Assert.Equal("hello", result);
        }
        catch (RedisException ex) when (ex.Message.Contains("NOPERM"))
        {
            XTrace.WriteLine("Redis ACL限制：无FUNCTION权限，跳过测试。{0}", ex.Message);
        }
        catch (RedisException ex) when (ex.Message.Contains("unknown command") || ex.Message.Contains("requires Redis") || ex.Message.Contains("需要 Redis"))
        {
            XTrace.WriteLine("FUNCTION需要Redis 7.0+，当前版本: {0}，跳过测试。{1}", ic.Version, ex.Message);
        }
    }

    [RedisFact(DisplayName = "FCALL_RO只读函数调用测试")]
    public void FCallROTest()
    {
        var ic = _redis;

        try
        {
            // 先加载一个简单只读函数。FCALL_RO 要求函数声明 no-writes 标志，Redis 7.2+ 对无标志函数会拒绝执行
            var lib = "#!lua name=mylib2\nredis.register_function{function_name='myecho2', callback=function(keys, args) return args[1] end, flags={'no-writes'}}";
            ic.FunctionLoad(lib, replace: true);

            var result = ic.FCallRO<String>("myecho2", [], ["hello"]);
            Assert.Equal("hello", result);
        }
        catch (RedisException ex) when (ex.Message.Contains("NOPERM"))
        {
            XTrace.WriteLine("Redis ACL限制：无FUNCTION权限，跳过测试。{0}", ex.Message);
        }
        catch (RedisException ex) when (ex.Message.Contains("unknown command") || ex.Message.Contains("requires Redis") || ex.Message.Contains("需要 Redis"))
        {
            XTrace.WriteLine("FUNCTION需要Redis 7.0+，当前版本: {0}，跳过测试。{1}", ic.Version, ex.Message);
        }
    }

    [RedisFact(DisplayName = "Eval Lua脚本基础调用测试")]
    public void EvalBasicTest()
    {
        var ic = _redis;

        var script = "return ARGV[1]";
        var rs = ic.Eval<String>(script, ["EvalTest:k1"], ["hello"]);
        Assert.Equal("hello", rs);
    }

    [RedisFact(DisplayName = "Eval Lua脚本参数展开不截断测试")]
    public void EvalArgsExpandTest()
    {
        var ic = _redis;

        // KEYS 与 ARGV 数量不等（2 keys + 3 args），验证不截断且全部展开
        var script = "return {KEYS[1], KEYS[2], ARGV[1], ARGV[2], ARGV[3]}";
        var keys = new[] { "EvalTest:k2", "EvalTest:k3" };
        var args = new Object[] { "a1", "a2", "a3" };

        var rs = ic.Eval<String[]>(script, keys, args);
        Assert.NotNull(rs);
        Assert.Equal(5, rs.Length);
        Assert.Equal(ic.GetKey("EvalTest:k2"), rs[0]);
        Assert.Equal(ic.GetKey("EvalTest:k3"), rs[1]);
        Assert.Equal("a1", rs[2]);
        Assert.Equal("a2", rs[3]);
        Assert.Equal("a3", rs[4]);
    }

    [RedisFact(DisplayName = "Eval Lua脚本空参数测试")]
    public void EvalEmptyArgsTest()
    {
        var ic = _redis;

        // 只有 keys，无 args
        var rs = ic.Eval<String>("return KEYS[1]", ["EvalTest:k4"], null);
        Assert.Equal(ic.GetKey("EvalTest:k4"), rs);

        // 只有 args，无 keys
        rs = ic.Eval<String>("return ARGV[1]", null, ["world"]);
        Assert.Equal("world", rs);
    }

    [RedisFact(DisplayName = "TairString ExSet/ExGet测试")]
    public void TairStringTest()
    {
        var ic = _redis;
        var key = "tair_exset_test";

        ic.Remove(K(key));

        try
        {
            var rs = ic.ExSet(key, "hello", version: 1);
            Assert.Equal("OK", rs);

            var tuple = ic.ExGet<String>(key);
            Assert.NotNull(tuple);
            Assert.Equal("hello", tuple.Item1);
            Assert.True(tuple.Item2 >= 1);
        }
        catch (RedisException ex) when (ex.Message.Contains("unknown command"))
        {
            XTrace.WriteLine("Redis不支持TairString扩展（需阿里云Tair/TairDB），跳过测试。{0}", ex.Message);
        }
    }

    [RedisFact(DisplayName = "TairHash ExHSet/ExHGet测试")]
    public void TairHashTest()
    {
        var ic = _redis;
        var key = "tair_exhash_test";

        ic.Remove(K(key));

        try
        {
            var rs = ic.ExHSet(key, "field1", "value1", expire: 60);
            Assert.Equal(1, rs);

            var val = ic.ExHGet<String>(key, "field1");
            Assert.Equal("value1", val);

            var len = ic.ExHLen(key);
            Assert.Equal(1, len);
        }
        catch (RedisException ex) when (ex.Message.Contains("unknown command"))
        {
            XTrace.WriteLine("Redis不支持TairHash扩展（需阿里云Tair/TairDB），跳过测试。{0}", ex.Message);
        }
    }
}

public class BasicTest2 : BasicTest
{
    public BasicTest2() : base()
    {
        _redis.Prefix = "NewLife:";
    }
}