using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Net.Sockets;
using System.Text;
using NewLife.Caching.Clusters;
using NewLife.Caching.Models;
using NewLife.Caching.Queues;
using NewLife.Caching.Services;
using NewLife.Collections;
using NewLife.Data;
using NewLife.Log;
using NewLife.Messaging;
using NewLife.Model;
using NewLife.Security;
using NewLife;

namespace NewLife.Caching;

/// <summary>增强版Redis</summary>
/// <remarks>
/// 文档 https://newlifex.com/core/redis
/// 
/// 强烈建议保持唯一的Redis对象供多次使用，Redis内部有连接池并且支持多线程并发访问。
/// 高级功能需要引用NewLife.Redis，然后实例化FullRedis类。
/// 
/// 网络层Broken pipe异常，可以在Server设置多个一样的地址（逗号隔开），让Redis客户端在遇到网络错误时进行重试。
/// </remarks>
public class FullRedis : Redis
{
    #region 静态
    /// <summary>根据连接字符串创建</summary>
    /// <param name="config"></param>
    /// <returns></returns>
    public static FullRedis Create(String config)
    {
        var rds = new FullRedis();
        rds.Init(config);

        return rds;
    }
    #endregion

    #region 属性
    /// <summary>键前缀</summary>
    public String? Prefix { get; set; }

    /// <summary>自动检测集群节点。默认false</summary>
    /// <remarks>
    /// 公有云Redis一般放在代理背后，主从架构，如果开启自动检测，将会自动识别主从，导致得到无法连接的内网主从库地址。
    /// </remarks>
    public Boolean AutoDetect { get; set; }

    /// <summary>模式</summary>
    public String? Mode { get; private set; }

    /// <summary>集群。包括集群、主从复制、哨兵，一旦存在则从Cluster获取节点进行连接，而不是当前实例的Pool池</summary>
    public IRedisCluster? Cluster { get; set; }

    /// <summary>检查Redis版本是否满足最低要求，不满足则抛出明确异常</summary>
    /// <param name="requiredVersion">最低版本要求，如 "7.0"</param>
    /// <param name="commandName">命令名称，用于错误提示</param>
    /// <exception cref="RedisException">版本不满足时抛出，包含当前版本和所需版本信息</exception>
    protected void RequireVersion(String requiredVersion, String commandName)
    {
        var minVer = new Version(requiredVersion);
        if (Version < minVer)
            throw new RedisException(L.T("Command {0} requires Redis {1}+, but the current server version is {2}. Please upgrade Redis or use a compatible version.", commandName, requiredVersion, Version));
    }
    #endregion

    #region 构造
    /// <summary>实例化增强版Redis</summary>
    public FullRedis() : base() { }

    /// <summary>实例化增强版Redis</summary>
    /// <param name="server"></param>
    /// <param name="password"></param>
    /// <param name="db"></param>
    public FullRedis(String server, String password, Int32 db) : base(server, password, db) { }

    /// <summary>实例化增强版Redis</summary>
    /// <param name="server">服务器</param>
    /// <param name="userName">用户名。Redis6.0支持</param>
    /// <param name="password">密码</param>
    /// <param name="db"></param>
    public FullRedis(String server, String userName, String password, Int32 db) : base(server, userName, password, db) { }

    /// <summary>实例化增强版Redis</summary>
    /// <param name="options"></param>
    public FullRedis(RedisOptions options)
    {
        if (!options.InstanceName.IsNullOrEmpty())
            Name = options.InstanceName;

        Server = options.Server;
        UserName = options.UserName;
        Password = options.Password;
        Db = options.Db;
        if (options.Timeout > 0)
            Timeout = options.Timeout;
        Prefix = options.Prefix;
        if (options.ProtocolVersion > 0)
            ProtocolVersion = options.ProtocolVersion;

        if (!options.Configuration.IsNullOrEmpty())
            Init(options.Configuration);
    }

    /// <summary>按照配置服务实例化Redis，用于NETCore依赖注入</summary>
    /// <param name="provider">服务提供者，将要解析IConfigProvider</param>
    /// <param name="name">缓存名称，也是配置中心key</param>
    public FullRedis(IServiceProvider provider, String name) : base(provider, name) { }

    /// <summary>按照配置服务实例化Redis，用于NETCore依赖注入</summary>
    /// <param name="provider">服务提供者，将要解析IConfigProvider</param>
    /// <param name="options">Redis链接配置</param>
    public FullRedis(IServiceProvider provider, RedisOptions options) : this(options) => Tracer = provider.GetService<ITracer>();

    /// <summary>销毁</summary>
    /// <param name="disposing"></param>
    protected override void Dispose(Boolean disposing)
    {
        base.Dispose(disposing);

        Cluster.TryDispose();
    }

    private String? _configOld;
    /// <summary>初始化配置</summary>
    /// <param name="config"></param>
    public override void Init(String config)
    {
        if (config == _configOld) return;

        // 更换Redis连接字符串时，清空相关信息
        if (!_configOld.IsNullOrEmpty())
        {
            Mode = null;
            Cluster = null;
        }

        base.Init(config);

        _initCluster = false;

        if (config.IsNullOrEmpty()) return;

        var dic = ParseConfig(config);
        if (dic.Count > 0)
        {
            if (dic.TryGetValue("Prefix", out var str))
                Prefix = str;
            if (dic.TryGetValue("AutoDetect", out str))
                AutoDetect = str.ToBoolean();
        }

        _configOld = config;
    }
    #endregion

    #region 方法
    private Boolean _initCluster;
    /// <summary>初始化集群</summary>
    public void InitCluster()
    {
        if (_initCluster) return;
        lock (this)
        {
            if (_initCluster) return;

            // 访问一次info信息，解析工作模式，以判断是否集群
            var info = Info;
            if (info != null)
            {
                if (info.TryGetValue("redis_mode", out var mode)) Mode = mode;
                // 主从复制时，仅master有connected_slaves，因此Server地址必须把master节点放在第一位
                info.TryGetValue("role", out var role);
                info.TryGetValue("connected_slaves", out var connected_slaves);

                if (!AutoDetect)
                {
                    Cluster = null;
                }
                else
                {
                    WriteLog("Init[{0}]: mode={1}, role={2}", Name, mode, role);

                    // 集群模式初始化节点
                    if (mode == "cluster")
                    {
                        var cluster = new RedisCluster(this);
                        cluster.StartMonitor();
                        Cluster = cluster;
                    }
                    else if (mode.EqualIgnoreCase("sentinel"))
                    {
                        var cluster = new RedisSentinel(this) { SetHostServer = true };
                        cluster.StartMonitor();
                        Cluster = cluster;
                    }
                    else if (mode.EqualIgnoreCase("standalone") && (connected_slaves.ToInt() > 0 || role == "slave"))
                    {
                        var cluster = new RedisReplication(this) { SetHostServer = true };
                        cluster.StartMonitor();
                        Cluster = cluster;
                    }
                    // 特别支持kvrocks（底层RockDB）
                    else if (mode.IsNullOrEmpty() && role.EqualIgnoreCase("master", "slave"))
                    {
                        try
                        {
                            var cluster = new RedisCluster(this);
                            cluster.StartMonitor();
                            Cluster = cluster;
                        }
                        catch
                        {
                            var cluster = new RedisReplication(this) { SetHostServer = true };
                            cluster.StartMonitor();
                            Cluster = cluster;
                        }
                    }
                }
            }

            _initCluster = true;
        }
    }

    private ConcurrentDictionary<String, IPool<RedisClient>> _pools = new();
    /// <summary>获取指定节点的连接池</summary>
    /// <param name="node"></param>
    /// <returns></returns>
    public IPool<RedisClient> GetPool(IRedisNode node)
    {
        return _pools.GetOrAdd(node.EndPoint, k =>
        {
            WriteLog("Using Redis node: {0}", k);

            return CreatePool(() => new RedisClient(this, k) { Name = k.Replace(':', '-'), Log = ClientLog });
        });
    }

    /// <summary>获取经前缀处理后的键名</summary>
    /// <param name="key"></param>
    /// <returns></returns>
    public String GetKey(String key) => !Prefix.IsNullOrEmpty() ? key.EnsureStart(Prefix) : key;

    /// <summary>键映射，供事务等组件复用前缀规则</summary>
    /// <param name="key">键</param>
    /// <returns>实际键</returns>
    internal override String MapKey(String key) => GetKey(key);

    /// <summary>重载执行，支持集群</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key">用于选择集群节点的key</param>
    /// <param name="func">命令函数</param>
    /// <param name="write">是否写入操作</param>
    /// <returns></returns>
    public override T Execute<T>(String key, Func<RedisClient, String, T> func, Boolean write = false)
    {
        InitCluster();

        key = GetKey(key);

        // 如果不支持集群，直接返回
        if (Cluster == null) return base.Execute(key, func, write);

        var node = Cluster.SelectNode(key, write);
        //?? throw new XException($"集群[{Name}]没有可用节点");
        if (node == null) return base.Execute(key, func, write);

        return ExecuteOnNode(key, func, write, Cluster, node);
    }

    /// <summary>在指定集群节点上执行命令</summary>
    /// <typeparam name="T"></typeparam>
    /// <typeparam name="TKey"></typeparam>
    /// <param name="key">用于选择集群节点的key</param>
    /// <param name="func">命令函数</param>
    /// <param name="write">是否写入操作</param>
    /// <param name="cluster">集群</param>
    /// <param name="node">选中的节点</param>
    /// <returns></returns>
    public virtual T ExecuteOnNode<T, TKey>(TKey key, Func<RedisClient, TKey, T> func, Boolean write, IRedisCluster cluster, IRedisNode node)
    {
        // 统计性能
        var sw = Counter?.StartCount();

        var i = 0;
        var delay = 500;
        do
        {
            var pool = GetPool(node);

            // 每次重试都需要重新从池里借出连接
            var client = pool.Get();
            try
            {
                client.Reset();
                var rs = func(client, key);

                cluster.ResetNode(node);

                return rs;
            }
            //catch (RedisException) { throw; }
            catch (Exception ex)
            {
                // 先销毁，再判断是否已到重试上限。顺序反过来时，最后一次失败会在销毁前抛出，finally 把坏连接归还进空闲池。
                // 销毁后仍要 Return：ObjectPool 见到 Disposed 只释放槽位，不会放回空闲集合。
                client.TryDispose();

                if (++i >= Retry) throw;

                // 使用新的节点
                var k = key is IList<String> ks ? ks[0] : key + "";
                var node2 = cluster.ReselectNode(k, write, node, ex);
                if (node2 != null)
                    node = node2;
                else
                    Thread.Sleep(delay *= 2);
            }
            finally
            {
                pool.Return(client);

                Counter?.StopCount(sw);
            }
        } while (true);
    }

    /// <summary>在指定集群节点上执行命令</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="keys">用于选择集群节点的key</param>
    /// <param name="func">命令函数</param>
    /// <param name="write">是否写入操作</param>
    /// <returns></returns>
    public virtual T[] Execute<T>(String[] keys, Func<RedisClient, String[], T> func, Boolean write)
    {
        if (keys == null || keys.Length == 0) return [];

        InitCluster();

        // 不修改调用方传入的数组，复制后加前缀
        var ks = new String[keys.Length];
        for (var i = 0; i < keys.Length; i++)
        {
            ks[i] = GetKey(keys[i]);
        }

        // 如果不支持集群，或者只有一个key，直接执行
        if (Cluster == null || ks.Length == 1) return [Execute(ks[0], (rds, k) => func(rds, ks), write)];

        // 计算每个key所在的节点，字典保持输入首次出现顺序
        var dic = new Dictionary<String, List<String>>();
        var nodes = new Dictionary<String, IRedisNode>();
        var sets = new Dictionary<String, HashSet<String>>();
        foreach (var key in ks)
        {
            var node = Cluster.SelectNode(key, true);
            if (node != null)
            {
                var k = node.EndPoint;
                if (!dic.TryGetValue(k, out var list))
                {
                    dic[k] = list = [];
                    nodes[k] = node;
                    sets[k] = [];
                }

                // HashSet去重，避免List.Contains的O(n²)开销
                if (sets[k].Add(key)) list.Add(key);
            }
        }

        // 分组批量执行，按节点首次出现顺序返回
        var rs = new List<T>();
        foreach (var item in dic)
        {
            if (nodes.TryGetValue(item.Key, out var node))
            {
                rs.Add(ExecuteOnNode<T, String[]>([.. item.Value], func, write, Cluster, node));
            }
        }

        return [.. rs];
    }

    /// <summary>直接执行命令，不考虑集群读写</summary>
    /// <typeparam name="TResult">返回类型</typeparam>
    /// <param name="func">回调函数</param>
    /// <param name="node">回调函数</param>
    /// <returns></returns>
    public virtual TResult Execute<TResult>(Func<RedisClient, TResult> func, IRedisNode? node)
    {
        // 每次重试都需要重新从池里借出连接
        var pool = node != null ? GetPool(node) : Pool;
        var client = pool.Get();
        try
        {
            client.Reset();
            return func(client);
        }
        catch (Exception ex)
        {
            if (ex is SocketException or IOException)
            {
                // 连接已不可复用。先销毁再归还：ObjectPool 见到 Disposed 只释放槽位，不会放回空闲集合
                client.TryDispose();
            }

            throw;
        }
        finally
        {
            pool.Return(client);
        }
    }

    /// <summary>重载执行，支持集群</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <param name="func"></param>
    /// <param name="write">是否写入操作</param>
    /// <returns></returns>
    public override async Task<T> ExecuteAsync<T>(String key, Func<RedisClient, String, Task<T>> func, Boolean write = false)
    {
        InitCluster();

        key = GetKey(key);

        // 如果不支持集群，直接返回
        if (Cluster == null) return await base.ExecuteAsync<T>(key, func, write).ConfigureAwait(false);

        var node = Cluster.SelectNode(key, write);
        //?? throw new XException($"集群[{Name}]没有可用节点");
        if (node == null) return await base.ExecuteAsync<T>(key, func, write).ConfigureAwait(false);

        // 统计性能
        var sw = Counter?.StartCount();

        var i = 0;
        var delay = 500;
        do
        {
            var pool = GetPool(node);

            // 每次重试都需要重新从池里借出连接
            var client = pool.Get();
            try
            {
                client.Reset();
                var rs = await func(client, key).ConfigureAwait(false);

                return rs;
            }
            //catch (RedisException) { throw; }
            catch (Exception ex)
            {
                // 先销毁，再判断是否已到重试上限。顺序反过来时，最后一次失败会在销毁前抛出，finally 把坏连接归还进空闲池。
                // 销毁后仍要 Return：ObjectPool 见到 Disposed 只释放槽位，不会放回空闲集合。
                client.TryDispose();

                if (++i >= Retry) throw;

                // 使用新的节点
                var node2 = Cluster.ReselectNode(key, write, node, ex);
                if (node2 != null)
                    node = node2;
                else
                    // 异步方法内使用Task.Delay，避免阻塞线程池线程
                    await Task.Delay(delay *= 2).ConfigureAwait(false);
            }
            finally
            {
                pool.Return(client);

                Counter?.StopCount(sw);
            }
        } while (true);
    }
    #endregion

    #region 子库
    /// <summary>创建同类型实例</summary>
    /// <returns></returns>
    protected override Redis CreateInstance() => new FullRedis();

    /// <summary>为同一服务器创建不同Db的子级库</summary>
    /// <param name="db"></param>
    /// <returns></returns>
    public override Redis CreateSub(Int32 db)
    {
        var rds = (base.CreateSub(db) as FullRedis)!;
        rds.AutoDetect = AutoDetect;
        rds.Prefix = Prefix;

        return rds;
    }
    #endregion

    #region 基础操作
    /// <summary>批量移除缓存项</summary>
    /// <param name="keys">键集合</param>
    protected override Int32 OnRemove(params String[] keys)
    {
        if (keys == null || keys.Length == 0) return 0;

        if (keys.Length == 1) return base.OnRemove(keys);

        InitCluster();
        if (Cluster != null) return Execute(keys, (rds, ks) => rds.Execute<Int32>("DEL", ks), true).Sum();

        // 不修改调用方传入的数组，复制后加前缀
        var ks = new String[keys.Length];
        for (var i = 0; i < keys.Length; i++)
        {
            ks[i] = GetKey(keys[i]);
        }
        return Execute(ks[0], (rds, k) => rds.Execute<Int32>("DEL", ks), true);
    }
    #endregion

    #region 集合操作
    /// <summary>批量获取缓存项</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="keys"></param>
    /// <returns></returns>
    public override IDictionary<String, T> GetAll<T>(IEnumerable<String> keys)
    {
        if (keys == null || !keys.Any()) return new Dictionary<String, T?>();

        // 不修改调用方传入的数组，复制后加前缀
        var arr = keys as String[] ?? keys.ToArray();
        var keys2 = new String[arr.Length];
        for (var i = 0; i < arr.Length; i++)
        {
            keys2[i] = GetKey(arr[i]);
        }
        if (keys2.Length == 1) return new Dictionary<String, T> { [keys2[0]] = Get<T>(keys2[0])! };

        InitCluster();

        if (Cluster == null) return base.GetAll<T>(keys2);

        var rs = Execute(keys2, (rds, ks) => rds.GetAll<T>(ks), false);

        var dic = new Dictionary<String, T?>();
        foreach (var item in rs)
        {
            if (item != null && item.Count > 0)
            {
                foreach (var kv in item)
                {
                    dic[kv.Key] = kv.Value;
                }
            }
        }

        return dic;
    }

    /// <summary>批量设置缓存项</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="values"></param>
    /// <param name="expire">过期时间，秒。小于0时采用默认缓存时间<seealso cref="Cache.Expire"/></param>
    public override void SetAll<T>(IDictionary<String, T> values, Int32 expire = -1)
    {
        if (values == null || values.Count == 0) return;

        if (expire < 0) expire = Expire;

        // 优化少量读取
        if (values.Count <= 2)
        {
            foreach (var item in values)
            {
                Set(item.Key, item.Value, expire);
            }
            return;
        }

        var keys = values.Keys.ToArray();

        // 非集群模式
        InitCluster();
        if (Cluster == null)
            Execute(keys[0], (rds, ks) => rds.SetAll(values), true);
        else
            Execute(keys, (rds, ks) => rds.SetAll(ks.ToDictionary(e => e, e => values[e])), true);

        // 使用管道批量设置过期时间
        if (expire > 0)
        {
            var ts = TimeSpan.FromSeconds(expire);

            StartPipeline();
            try
            {
                foreach (var item in keys)
                {
                    SetExpire(item, ts);
                }
            }
            finally
            {
                StopPipeline(true);
            }
        }
    }

    /// <summary>获取列表</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <returns></returns>
    public override IList<T> GetList<T>(String key) => new RedisList<T>(this, key);

    /// <summary>获取哈希</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <returns></returns>
    public override IDictionary<String, T> GetDictionary<T>(String key) => new RedisHash<String, T>(this, key);

    /// <summary>
    /// 获取哈希表所有数据
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <returns></returns>
    public IDictionary<String, T> GetHashAll<T>(String key)
    {
        var hashMap = new RedisHash<String, T>(this, key);
        var nCount = hashMap!.Count();
        var sModel = new SearchModel()
        {
            Pattern = "*",
            Position = 0,
            Count = nCount
        };
        return hashMap!.Search(sModel).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
    }

    /// <summary>获取队列，快速LIST结构，无需确认</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="topic">消息队列主题</param>
    /// <returns></returns>
    public override IProducerConsumer<T> GetQueue<T>(String topic) => new RedisQueue<T>(this, topic);

    /// <summary>获取可靠队列，消息需要确认</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="topic">消息队列主题</param>
    /// <returns></returns>
    public virtual RedisReliableQueue<T> GetReliableQueue<T>(String topic) => new(this, topic);

    /// <summary>获取延迟队列</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="topic">消息队列主题</param>
    /// <returns></returns>
    public virtual RedisDelayQueue<T> GetDelayQueue<T>(String topic) => new(this, topic);

    /// <summary>获取栈</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <returns></returns>
    public override IProducerConsumer<T> GetStack<T>(String key) => new RedisStack<T>(this, key);

    /// <summary>获取Set</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <returns></returns>
    public override ICollection<T> GetSet<T>(String key) => new RedisSet<T>(this, key);

    /// <summary>获取消息流</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="topic">消息队列主题</param>
    /// <returns></returns>
    public virtual RedisStream<T> GetStream<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicProperties)] T>(String topic) => new(this, topic);

    /// <summary>获取有序集合</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <returns></returns>
    public virtual RedisSortedSet<T> GetSortedSet<T>(String key) => new(this, key);

    /// <summary>创建事件总线，可发布消息或订阅消息</summary>
    /// <typeparam name="TEvent">事件类型</typeparam>
    /// <param name="topic">事件主题</param>
    /// <param name="clientId">客户标识/消息分组</param>
    /// <returns></returns>
    public override IEventBus<TEvent> CreateEventBus<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicProperties)] TEvent>(String topic, String clientId = "")
    {
        var bus = new RedisEventBus<TEvent>(this, topic, clientId)
        {
            Tracer = Tracer,
            Log = Log
        };

        return bus;
    }
    #endregion

    #region 字符串操作
    /// <summary>附加字符串</summary>
    /// <param name="key"></param>
    /// <param name="value"></param>
    /// <returns>返回字符串长度</returns>
    public virtual Int32 Append(String key, String value) => Execute(key, (r, k) => r.Execute<Int32>("APPEND", k, value), true);

    /// <summary>获取字符串区间</summary>
    /// <param name="key"></param>
    /// <param name="start"></param>
    /// <param name="end"></param>
    /// <returns></returns>
    public virtual String? GetRange(String key, Int32 start, Int32 end) => Execute(key, (r, k) => r.Execute<String>("GETRANGE", k, start, end));

    /// <summary>设置字符串区间</summary>
    /// <param name="key"></param>
    /// <param name="offset"></param>
    /// <param name="value"></param>
    /// <returns></returns>
    public virtual String? SetRange(String key, Int32 offset, String value) => Execute(key, (r, k) => r.Execute<String>("SETRANGE", k, offset, value), true);

    /// <summary>字符串长度</summary>
    /// <param name="key"></param>
    /// <returns></returns>
    public virtual Int32 StrLen(String key) => Execute(key, (r, k) => r.Execute<Int32>("STRLEN", k));

    /// <summary>设置键值并返回旧值（Redis 6.2+ SET ... GET）</summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="key">键</param>
    /// <param name="value">新值</param>
    /// <param name="expire">过期时间（秒），0表示不过期</param>
    /// <returns>旧值，键不存在返回默认值</returns>
    public virtual T? SetGet<T>(String key, T value, Int32 expire = 0)
    {
        if (expire > 0)
            return Execute(key, (rc, k) => rc.Execute<T>("SET", k, value, "EX", expire, "GET"), true);
        else
            return Execute(key, (rc, k) => rc.Execute<T>("SET", k, value, "GET"), true);
    }

    /// <summary>获取并删除键（Redis 6.2+ GETDEL）</summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="key">键</param>
    /// <returns>被删除的值；键不存在返回默认值</returns>
    public virtual T? GetDel<T>(String key) => Execute(key, (rc, k) => rc.Execute<T>("GETDEL", k), true);

    /// <summary>设置键值并指定毫秒级过期时间（PSETEX）</summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="key">键</param>
    /// <param name="value">值</param>
    /// <param name="milliseconds">过期毫秒数</param>
    /// <returns>设置成功返回true</returns>
    public virtual Boolean PSetEx<T>(String key, T value, Int64 milliseconds) => Execute(key, (rc, k) => rc.Execute<String>("PSETEX", k, milliseconds, value), true) == "OK";

    /// <summary>批量设置键值，仅当所有键都不存在时执行（MSETNX）</summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="values">键值对集合</param>
    /// <returns>全部设置成功返回true；任一键已存在则全部不设置并返回false</returns>
    public virtual Boolean MSetNx<T>(IDictionary<String, T> values)
    {
        if (values == null || values.Count == 0) return false;

        String? first = null;
        var ps = new List<Object>();
        foreach (var item in values)
        {
            first ??= item.Key;
            ps.Add(GetKey(item.Key));
            ps.Add(item.Value);
        }

        return Execute(first!, (rc, k) => rc.Execute<Int32>("MSETNX", ps.ToArray()), true) > 0;
    }

    /// <summary>获取字符串区间（SUBSTR），等价于 GETRANGE 的旧版命令</summary>
    /// <param name="key">键</param>
    /// <param name="start">起始位置，支持负数表示从末尾计数</param>
    /// <param name="end">结束位置，支持负数表示从末尾计数</param>
    /// <returns>区间字符串</returns>
    public virtual String? SubStr(String key, Int32 start, Int32 end) => Execute(key, (rc, k) => rc.Execute<String>("SUBSTR", k, start, end));

    /// <summary>条件删除字符串键（Redis 8.4+ DELEX）</summary>
    /// <param name="key">键</param>
    /// <param name="option">条件类型：IFEQ/IFNE/IFDEQ/IFDNE</param>
    /// <param name="value">比较值或哈希摘要</param>
    /// <returns>删除返回true；键不存在或条件不满足返回false</returns>
    public virtual Boolean DelEx(String key, String option, String value)
    {
        RequireVersion("8.4", "DELEX");

        return Execute(key, (rc, k) => rc.Execute<Int32>("DELEX", k, option, value), true) > 0;
    }

    /// <summary>获取字符串值的哈希摘要（Redis 8.4+ DIGEST）</summary>
    /// <param name="key">键</param>
    /// <returns>XXH3 摘要的十六进制字符串；键不存在返回 null</returns>
    public virtual String? Digest(String key)
    {
        RequireVersion("8.4", "DIGEST");

        return Execute(key, (rc, k) => rc.Execute<String>("DIGEST", k));
    }

    /// <summary>原子批量设置字符串键并统一过期时间（Redis 8.4+ MSETEX）</summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="values">键值对集合</param>
    /// <param name="condition">条件：NX/XX，空表示无条件</param>
    /// <param name="expire">过期秒数，0表示不设置</param>
    /// <param name="keepTtl">是否保留原有 TTL</param>
    /// <returns>全部设置成功返回true；条件不满足返回false</returns>
    public virtual Boolean MSetEx<T>(IDictionary<String, T> values, String? condition = null, Int32 expire = 0, Boolean keepTtl = false)
    {
        RequireVersion("8.4", "MSETEX");

        if (values == null || values.Count == 0) return false;

        String? first = null;
        var args = new List<Object> { values.Count };
        foreach (var item in values)
        {
            first ??= item.Key;
            args.Add(GetKey(item.Key));
            args.Add(item.Value);
        }
        if (!condition.IsNullOrEmpty()) args.Add(condition);
        if (keepTtl)
            args.Add("KEEPTTL");
        else if (expire > 0)
        {
            args.Add("EX");
            args.Add(expire);
        }

        return Execute(first!, (rc, k) => rc.Execute<Int32>("MSETEX", args.ToArray()), true) > 0;
    }

    /// <summary>条件设置字符串值（Redis 8.4+ SET IFEQ/IFNE/IFDEQ/IFDNE）</summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="key">键</param>
    /// <param name="value">新值</param>
    /// <param name="option">条件类型：IFEQ/IFNE/IFDEQ/IFDNE</param>
    /// <param name="operand">比较值或哈希摘要</param>
    /// <param name="expire">过期秒数，0表示不设置</param>
    /// <returns>条件满足并设置成功返回 true</returns>
    public virtual Boolean SetIf<T>(String key, T value, String option, String operand, Int32 expire = 0)
    {
        RequireVersion("8.4", "SET IFEQ");

        var args = new List<Object> { GetKey(key), value, option, operand };
        if (expire > 0)
        {
            args.Add("EX");
            args.Add(expire);
        }

        return Execute(key, (rc, k) => rc.Execute<String>("SET", args.ToArray()), true) == "OK";
    }
    #endregion

    #region 位图操作
    /// <summary>设置键的位值（SETBIT）</summary>
    /// <param name="key">键</param>
    /// <param name="offset">位偏移（0-based）</param>
    /// <param name="value">位值（0或1）</param>
    /// <returns>该位原来的值</returns>
    public virtual Int32 SetBit(String key, Int64 offset, Int32 value) => Execute(key, (rc, k) => rc.Execute<Int32>("SETBIT", k, offset, value), true);

    /// <summary>获取键的位值（GETBIT）</summary>
    /// <param name="key">键</param>
    /// <param name="offset">位偏移（0-based）</param>
    /// <returns>该位的值（0或1）</returns>
    public virtual Int32 GetBit(String key, Int64 offset) => Execute(key, (rc, k) => rc.Execute<Int32>("GETBIT", k, offset));

    /// <summary>统计键中设置为1的位数（BITCOUNT）</summary>
    /// <param name="key">键</param>
    /// <param name="start">起始字节偏移</param>
    /// <param name="end">结束字节偏移</param>
    /// <returns>1的位数</returns>
    public virtual Int64 BitCount(String key, Int64 start = 0, Int64 end = -1) => Execute(key, (rc, k) => rc.Execute<Int64>("BITCOUNT", k, start, end));

    /// <summary>查找第一个设置为指定位值的位位置（BITPOS）</summary>
    /// <param name="key">键</param>
    /// <param name="bit">要查找的位值（0或1）</param>
    /// <param name="start">起始字节偏移</param>
    /// <param name="end">结束字节偏移</param>
    /// <returns>位位置，未找到返回-1</returns>
    public virtual Int64 BitPos(String key, Int32 bit, Int64 start = 0, Int64 end = -1) => Execute(key, (rc, k) => rc.Execute<Int64>("BITPOS", k, bit, start, end));

    /// <summary>对多个键执行位运算（BITOP）</summary>
    /// <remarks>Redis 8.2+ 额外支持 DIFF、DIFF1、ANDOR、ONE 运算符</remarks>
    /// <param name="operation">操作类型：AND/OR/XOR/NOT；Redis 8.2+ 支持 DIFF/DIFF1/ANDOR/ONE</param>
    /// <param name="destKey">目标键</param>
    /// <param name="keys">源键列表</param>
    /// <returns>存储到目标键的字符串长度</returns>
    public virtual Int64 BitOp(String operation, String destKey, params String[] keys)
    {
        var args = new List<Object> { operation, GetKey(destKey) };
        foreach (var key in keys)
        {
            args.Add(GetKey(key));
        }
        return Execute(destKey, (rc, k) => rc.Execute<Int64>("BITOP", args.ToArray()), true);
    }

    /// <summary>执行位域操作（BITFIELD）</summary>
    /// <param name="key">键</param>
    /// <param name="args">位域命令参数，如 "INCRBY", "i5", "0", "1", "GET", "u4", "0"</param>
    /// <returns>操作结果数组</returns>
    public virtual Int64[]? BitField(String key, params String[] args)
    {
        var ps = new List<Object> { GetKey(key) };
        ps.AddRange(args.Cast<Object>());
        return Execute(key, (rc, k) => rc.Execute<Int64[]>("BITFIELD", ps.ToArray()), true);
    }
    #endregion

    #region 高级操作
    /// <summary>重命名指定键</summary>
    /// <param name="key"></param>
    /// <param name="newKey"></param>
    /// <param name="overwrite"></param>
    /// <returns></returns>
    public virtual Boolean Rename(String key, String newKey, Boolean overwrite = true)
    {
        var cmd = overwrite ? "RENAME" : "RENAMENX";
        newKey = GetKey(newKey);

        var rs = Execute(key, (r, k) => r.Execute<String>(cmd, k, newKey), true);
        if (rs.IsNullOrEmpty()) return false;

        return rs == "OK" || rs.ToInt() > 0;
    }

    /// <summary>异步删除键（Redis 4.0+），与DEL不同，UNLINK在另一个线程中回收内存，不会阻塞</summary>
    /// <param name="keys">键集合</param>
    /// <returns>实际删除的键数量</returns>
    public virtual Int32 Unlink(params String[] keys)
    {
        if (keys == null || keys.Length == 0) return 0;

        var ks = new List<String>();
        foreach (var key in keys)
        {
            ks.Add(GetKey(key));
        }

        return Execute(ks[0], (rc, k) => rc.Execute<Int32>("UNLINK", ks.ToArray()), true);
    }

    /// <summary>更新键的最后访问时间（Redis 3.2.1+）</summary>
    /// <param name="keys">键集合</param>
    /// <returns>成功更新的键数量</returns>
    public virtual Int32 Touch(params String[] keys)
    {
        if (keys == null || keys.Length == 0) return 0;

        var ks = new List<String>();
        foreach (var key in keys)
        {
            ks.Add(GetKey(key));
        }

        return Execute(ks[0], (rc, k) => rc.Execute<Int32>("TOUCH", ks.ToArray()), true);
    }

    /// <summary>复制键（Redis 6.2+）</summary>
    /// <param name="source">源键</param>
    /// <param name="destination">目标键</param>
    /// <param name="destinationDb">目标数据库，不指定则同库</param>
    /// <param name="replace">是否替换目标键（相当于COPY ... REPLACE）</param>
    /// <returns>成功返回true，源键不存在返回false</returns>
    public virtual Boolean Copy(String source, String destination, Int32? destinationDb = null, Boolean replace = false)
    {
        source = GetKey(source);
        destination = GetKey(destination);

        if (destinationDb != null)
        {
            if (replace)
                return Execute(source, (rc, k) => rc.Execute<Int32>("COPY", k, destination, "DB", destinationDb.Value, "REPLACE"), true) > 0;
            else
                return Execute(source, (rc, k) => rc.Execute<Int32>("COPY", k, destination, "DB", destinationDb.Value), true) > 0;
        }
        else
        {
            if (replace)
                return Execute(source, (rc, k) => rc.Execute<Int32>("COPY", k, destination, "REPLACE"), true) > 0;
            else
                return Execute(source, (rc, k) => rc.Execute<Int32>("COPY", k, destination), true) > 0;
        }
    }

    /// <summary>获取键值并设置过期时间（Redis 6.2+）</summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="key">键</param>
    /// <param name="expire">过期时间（秒），正数为EX，负数为PX（毫秒）</param>
    /// <returns>键的值，如果键不存在返回默认值</returns>
    /// <remarks>
    /// expire>0: EX seconds（秒级过期）
    /// expire&lt;0: PX milliseconds（毫秒级过期，取绝对值）
    /// expire=0: PERSIST（移除过期时间）
    /// </remarks>
    public virtual T? GetEx<T>(String key, Int32 expire)
    {
        if (expire > 0)
            return Execute(key, (rc, k) => rc.Execute<T>("GETEX", k, "EX", expire), true);
        else if (expire < 0)
            return Execute(key, (rc, k) => rc.Execute<T>("GETEX", k, "PX", -expire), true);
        else
            return Execute(key, (rc, k) => rc.Execute<T>("GETEX", k, "PERSIST"), true);
    }

    /// <summary>获取键的过期时间戳（Redis 7.0+）</summary>
    /// <param name="key">键</param>
    /// <returns>Unix时间戳（秒），-1表示永不过期，-2表示键不存在</returns>
    public virtual Int64 ExpireTime(String key)
    {
        RequireVersion("7.0", "EXPIRETIME");
        return Execute(key, (rc, k) => rc.Execute<Int64>("EXPIRETIME", k));
    }

    /// <summary>获取键的过期时间戳（毫秒级，Redis 7.0+）</summary>
    /// <param name="key">键</param>
    /// <returns>Unix时间戳（毫秒），-1表示永不过期，-2表示键不存在</returns>
    public virtual Int64 PExpireTime(String key)
    {
        RequireVersion("7.0", "PEXPIRETIME");
        return Execute(key, (rc, k) => rc.Execute<Int64>("PEXPIRETIME", k));
    }

    /// <summary>估算键的内存占用（Redis 4.0+）</summary>
    /// <param name="key">键</param>
    /// <param name="samples">采样数量，0=默认（5），更大的值更精确但更慢</param>
    /// <returns>内存占用字节数，键不存在返回0</returns>
    public virtual Int64 MemoryUsage(String key, Int32 samples = 0)
    {
        if (samples > 0)
            return Execute(key, (rc, k) => rc.Execute<Int64>("MEMORY", "USAGE", k, "SAMPLES", samples));
        else
            return Execute(key, (rc, k) => rc.Execute<Int64>("MEMORY", "USAGE", k));
    }

    /// <summary>获取键的内部编码类型（OBJECT ENCODING）</summary>
    /// <param name="key">键</param>
    /// <returns>编码类型，如raw/embstr/int/ziplist/listpack/skiplist等</returns>
    public virtual String? ObjectEncoding(String key) => Execute(key, (rc, k) => rc.Execute<String>("OBJECT", "ENCODING", k));

    /// <summary>获取键的空闲时间（OBJECT IDLETIME），即自上次读写以来的秒数</summary>
    /// <param name="key">键</param>
    /// <returns>空闲秒数，键不存在返回null</returns>
    public virtual Int64? ObjectIdleTime(String key) => Execute(key, (rc, k) => rc.Execute<Int64>("OBJECT", "IDLETIME", k));

    /// <summary>获取键的访问频率计数器（OBJECT FREQ），需要maxmemory-policy为LFU</summary>
    /// <param name="key">键</param>
    /// <returns>访问频率计数，键不存在返回null</returns>
    public virtual Int64? ObjectFreq(String key) => Execute(key, (rc, k) => rc.Execute<Int64>("OBJECT", "FREQ", k));

    /// <summary>将当前数据库的键移动到指定数据库（MOVE）</summary>
    /// <param name="key">键</param>
    /// <param name="db">目标数据库</param>
    /// <returns>移动成功返回true；键不存在或目标已存在时返回false</returns>
    public virtual Boolean Move(String key, Int32 db) => Execute(key, (rc, k) => rc.Execute<Int32>("MOVE", k, db), true) > 0;

    /// <summary>获取键的剩余有效期（PTTL），毫秒</summary>
    /// <param name="key">键</param>
    /// <returns>毫秒数；-1表示永不过期，-2表示键不存在</returns>
    public virtual Int64 PTtl(String key) => Execute(key, (rc, k) => rc.Execute<Int64>("PTTL", k));

    /// <summary>设置键在指定时间点过期（EXPIREAT），秒级Unix时间戳</summary>
    /// <param name="key">键</param>
    /// <param name="timestamp">过期时间点，Unix时间戳（秒）</param>
    /// <returns>设置成功返回true；键不存在返回false</returns>
    public virtual Boolean ExpireAt(String key, Int64 timestamp) => Execute(key, (rc, k) => rc.Execute<Int32>("EXPIREAT", k, timestamp), true) > 0;

    /// <summary>设置键的过期时间（PEXPIRE），毫秒</summary>
    /// <param name="key">键</param>
    /// <param name="milliseconds">过期毫秒数</param>
    /// <returns>设置成功返回true；键不存在返回false</returns>
    public virtual Boolean PExpire(String key, Int64 milliseconds) => Execute(key, (rc, k) => rc.Execute<Int32>("PEXPIRE", k, milliseconds), true) > 0;

    /// <summary>设置键在指定时间点过期（PEXPIREAT），毫秒级Unix时间戳</summary>
    /// <param name="key">键</param>
    /// <param name="timestamp">过期时间点，Unix时间戳（毫秒）</param>
    /// <returns>设置成功返回true；键不存在返回false</returns>
    public virtual Boolean PExpireAt(String key, Int64 timestamp) => Execute(key, (rc, k) => rc.Execute<Int32>("PEXPIREAT", k, timestamp), true) > 0;

    /// <summary>随机返回当前数据库中的一个键（RANDOMKEY）</summary>
    /// <returns>键名；数据库为空时返回null</returns>
    public virtual String? RandomKey() => Execute(rds => rds.Execute<String>("RANDOMKEY"));

    /// <summary>对列表、集合或有序集合排序（SORT）</summary>
    /// <param name="key">键</param>
    /// <param name="descending">是否降序</param>
    /// <param name="alpha">是否按字典序排序（默认按数值）</param>
    /// <param name="by">外部权重键模式（BY），如 weight_*；null表示不指定</param>
    /// <param name="get">外部取值键模式（GET），可多个；null表示不指定</param>
    /// <param name="offset">LIMIT偏移</param>
    /// <param name="count">LIMIT数量，负数表示不限制</param>
    /// <returns>排序后的元素列表</returns>
    public virtual String[]? Sort(String key, Boolean descending = false, Boolean alpha = false, String? by = null, String[]? get = null, Int64 offset = 0, Int64 count = -1) => Execute(key, (rc, k) =>
    {
        var args = new List<Object> { k };
        if (!by.IsNullOrEmpty())
        {
            args.Add("BY");
            args.Add(GetKey(by));
        }
        if (count >= 0)
        {
            args.Add("LIMIT");
            args.Add(offset);
            args.Add(count);
        }
        if (get != null)
        {
            foreach (var item in get)
            {
                args.Add("GET");
                args.Add(GetKey(item));
            }
        }
        if (descending) args.Add("DESC");
        if (alpha) args.Add("ALPHA");

        return rc.Execute<String[]>("SORT", args.ToArray());
    });

    ///// <summary>模糊搜索，支持?和*</summary>
    ///// <param name="pattern"></param>
    ///// <returns></returns>
    //public virtual String[] Search(String pattern) => Execute(null, r => r.Execute<String[]>("KEYS", pattern));

    /// <summary>模糊搜索，支持?和*</summary>
    /// <param name="model">搜索模型</param>
    /// <returns></returns>
    public virtual IEnumerable<String> Search(SearchModel model)
    {
        InitCluster();

        if (Cluster != null)
            return Cluster.Nodes.SelectMany(x => Scan(x));
        else
            return Scan();

        IEnumerable<String> Scan(IRedisNode? node = null)
        {
            // count<=0 表示全部。SCAN游标是节点级的，集群模式每个节点独立从0开始扫描，不能共享model.Position
            var all = model.Count <= 0;
            var count = model.Count;
            var position = node == null ? model.Position : 0;
            while (all || count > 0)
            {
                // SCAN的COUNT参数必须为正数，全部扫描时按1000一批
                var cnt = all ? 1000 : count;
                var rs = Execute(r => r.Execute<Object[]>("SCAN", position, "MATCH", GetKey(model.Pattern + ""), "COUNT", cnt), node);
                if (rs == null || rs.Length != 2) break;

                var pos = (rs[0] as IPacket)?.ToStr().ToInt();
                if (pos != null) position = pos.Value;

                if (rs[1] is Object[] ps)
                {
                    foreach (var item in ps)
                    {
                        if (!all && count <= 0) break;

                        if (item == null && (all || count-- > 0)) yield return String.Empty;
                        if (item is String str && (all || count-- > 0)) yield return str;
                        if (item is IPacket pk && (all || count-- > 0)) yield return pk.ToStr();
                    }
                }

                if (pos == null || pos == 0) break;
            }

            // 单节点（非集群）时回写游标，供调用方分页使用；集群模式游标无全局意义，不回写
            if (node == null) model.Position = position;
        }
    }

    /// <summary>模糊搜索，支持?和*</summary>
    /// <param name="pattern">匹配表达式</param>
    /// <param name="count">返回个数</param>
    /// <returns></returns>
    [Obsolete("=>Search(String pattern, Int32 offset = 0, Int32 count = -1)")]
    public virtual IEnumerable<String> Search(String pattern, Int32 count) => Search(new SearchModel { Pattern = pattern, Count = count });

    /// <summary>模糊搜索，支持?和*</summary>
    /// <param name="pattern">匹配字符串。一般支持*，Redis还支持?；在远端实现上请优先分页扫描</param>
    /// <param name="offset">开始行。默认从0开始，Redis对海量key搜索时需要分批</param>
    /// <param name="count">搜索个数。默认-1表示全部，Redis对海量key搜索时需要分批</param>
    /// <returns>匹配的键集合</returns>
    /// <remarks>
    /// 对海量键空间，建议调用方分页遍历（结合 <paramref name="offset"/> 与 <paramref name="count"/>）。
    /// </remarks>
    public override IEnumerable<String> Search(String pattern, Int32 offset = 0, Int32 count = -1) => Search(new SearchModel { Pattern = pattern, Position = offset, Count = count });
    #endregion

    #region 事务

    /// <summary>申请分布式锁</summary>
    /// <param name="key">要锁定的key</param>
    /// <param name="msTimeout">锁等待时间，单位毫秒</param>
    /// <returns></returns>
    public override IDisposable? AcquireLock(String key, Int32 msTimeout)
    {
        key = GetKey(key);
        return base.AcquireLock(key, msTimeout);
    }

    /// <summary>申请分布式锁</summary>
    /// <param name="key">要锁定的key</param>
    /// <param name="msTimeout">锁等待时间，申请加锁时如果遇到冲突则等待的最大时间，单位毫秒</param>
    /// <param name="msExpire">锁过期时间，超过该时间如果没有主动释放则自动释放锁，必须整数秒，单位毫秒</param>
    /// <param name="throwOnFailure">失败时是否抛出异常，如果不抛出异常，可通过返回null得知申请锁失败</param>
    /// <returns></returns>
    public override IDisposable? AcquireLock(String key, Int32 msTimeout, Int32 msExpire, Boolean throwOnFailure)
    {
        key = GetKey(key);
        return base.AcquireLock(key, msTimeout, msExpire, throwOnFailure);
    }

    /// <summary>申请RedLock多实例分布式锁</summary>
    /// <remarks>
    /// Redlock算法：在多数独立Redis实例上成功加锁才算获得锁。
    /// 需要提供至少3个独立的Redis实例（建议奇数个），适用于跨机房高可用场景。
    /// </remarks>
    /// <param name="otherInstances">其他独立Redis实例</param>
    /// <param name="key">锁键名</param>
    /// <param name="msTimeout">获取锁超时时间（毫秒）</param>
    /// <param name="msExpire">锁过期时间（毫秒）</param>
    /// <returns>锁对象，获取失败返回null</returns>
    public virtual IDisposable? AcquireRedLock(Redis[] otherInstances, String key, Int32 msTimeout, Int32 msExpire)
    {
        key = GetKey(key);

        var instances = new List<Redis> { this };
        if (otherInstances != null) instances.AddRange(otherInstances);

        // 统一委托RedisRedLock实现，避免两套RedLock逻辑漂移
        return RedisRedLock.Acquire(instances.ToArray(), key, msTimeout, msExpire);
    }
    #endregion

    #region 常用原生命令
    /// <summary>获取指定键的数据结构类型，如stream</summary>
    /// <param name="key"></param>
    /// <returns></returns>
    public virtual String? TYPE(String key) => Execute(key, (rc, k) => rc.Execute<String>("TYPE", k), false);

    /// <summary>向列表末尾插入</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <param name="values"></param>
    /// <returns></returns>
    public virtual Int32 RPUSH<T>(String key, params T[] values)
    {
        // 这里提前打包参数，需要处理key前缀。其它普通情况由Execute处理
        key = GetKey(key);
        return Execute(key, (rc, k) => rc.ExecuteByKey<T, Int32>("RPUSH", key, values), true);
    }

    /// <summary>向列表头部插入</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <param name="values"></param>
    /// <returns></returns>
    public virtual Int32 LPUSH<T>(String key, params T[] values)
    {
        // 这里提前打包参数，需要处理key前缀。其它普通情况由Execute处理
        key = GetKey(key);
        return Execute(key, (rc, k) => rc.ExecuteByKey<T, Int32>("LPUSH", key, values), true);
    }

    /// <summary>向已存在的列表头部插入，列表不存在时不执行（LPUSHX）</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key">键</param>
    /// <param name="values">元素集合</param>
    /// <returns>列表元素总数；列表不存在返回0</returns>
    public virtual Int32 LPUSHX<T>(String key, params T[] values)
    {
        // 这里提前打包参数，需要处理key前缀。其它普通情况由Execute处理
        key = GetKey(key);
        return Execute(key, (rc, k) => rc.ExecuteByKey<T, Int32>("LPUSHX", key, values), true);
    }

    /// <summary>向已存在的列表末尾插入，列表不存在时不执行（RPUSHX）</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key">键</param>
    /// <param name="values">元素集合</param>
    /// <returns>列表元素总数；列表不存在返回0</returns>
    public virtual Int32 RPUSHX<T>(String key, params T[] values)
    {
        // 这里提前打包参数，需要处理key前缀。其它普通情况由Execute处理
        key = GetKey(key);
        return Execute(key, (rc, k) => rc.ExecuteByKey<T, Int32>("RPUSHX", key, values), true);
    }

    /// <summary>从列表末尾弹出一个元素</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <returns></returns>
    public virtual T? RPOP<T>(String key) => Execute(key, (rc, k) => rc.Execute<T>("RPOP", k), true);

    /// <summary>从列表末尾弹出一个元素并插入到另一个列表头部</summary>
    /// <remarks>适用于做安全队列</remarks>
    /// <typeparam name="T"></typeparam>
    /// <param name="source">源列表名称</param>
    /// <param name="destination">元素后写入的新列表名称</param>
    /// <returns></returns>
    public virtual T? RPOPLPUSH<T>(String source, String destination) => Execute(source, (rc, k) => rc.Execute<T>("RPOPLPUSH", k, GetKey(destination)), true);

    /// <summary>弹出并插入另一个列表</summary>
    /// <remarks>
    /// 从列表中弹出一个值，将弹出的元素插入到另外一个列表中并返回它； 如果列表没有元素会阻塞列表直到等待超时或发现可弹出元素为止。
    /// 适用于做安全队列(通过secTimeout决定阻塞时长)
    /// </remarks>
    /// <typeparam name="T"></typeparam>
    /// <param name="source">源列表名称</param>
    /// <param name="destination">元素后写入的新列表名称</param>
    /// <param name="secTimeout">设置的阻塞时长，单位为秒。设置前请确认该值不能超过FullRedis.Timeout 否则会出现异常</param>
    /// <returns></returns>
    public virtual T? BRPOPLPUSH<T>(String source, String destination, Int32 secTimeout) => Execute(source, (rc, k) => rc.Execute<T>("BRPOPLPUSH", k, GetKey(destination), secTimeout), true);

    /// <summary>原子移动列表元素（Redis 6.2+）</summary>
    /// <remarks>
    /// 从source列表弹出元素并推入destination列表，可指定左右方向。
    /// whereFrom: LEFT=头部弹出, RIGHT=尾部弹出
    /// whereTo: LEFT=头部推入, RIGHT=尾部推入
    /// </remarks>
    /// <typeparam name="T">元素类型</typeparam>
    /// <param name="source">源列表</param>
    /// <param name="destination">目标列表</param>
    /// <param name="whereFrom">弹出方向（LEFT/RIGHT）</param>
    /// <param name="whereTo">推入方向（LEFT/RIGHT）</param>
    /// <returns>弹出的元素</returns>
    public virtual T? LMove<T>(String source, String destination, String whereFrom, String whereTo)
    {
        source = GetKey(source);
        destination = GetKey(destination);
        return Execute(source, (rc, k) => rc.Execute<T>("LMOVE", k, destination, whereFrom, whereTo), true);
    }

    /// <summary>批量移动列表元素（Redis 8.10+ LMOVEM）</summary>
    /// <remarks>
    /// 从 source 指定端弹出 count 个元素并推入 destination 指定端。
    /// exactly 为 true 时要求源列表元素充足，否则不移动并返回 null；
    /// oneByOne 为 true 时逐元素移动（OBO），否则整批移动（BULK）。
    /// </remarks>
    /// <typeparam name="T">元素类型</typeparam>
    /// <param name="source">源列表</param>
    /// <param name="destination">目标列表</param>
    /// <param name="whereFrom">弹出方向（LEFT/RIGHT）</param>
    /// <param name="whereTo">推入方向（LEFT/RIGHT）</param>
    /// <param name="count">移动数量</param>
    /// <param name="exactly">是否精确移动 count 个元素</param>
    /// <param name="oneByOne">是否逐元素移动</param>
    /// <returns>被移动的元素列表，源列表不存在或精确移动不足时返回 null</returns>
    public virtual T[]? LMoveM<T>(String source, String destination, String whereFrom, String whereTo, Int32 count = 1, Boolean exactly = false, Boolean oneByOne = false)
    {
        RequireVersion("8.10", "LMOVEM");

        source = GetKey(source);
        destination = GetKey(destination);
        var args = new Object[] { source, destination, whereFrom, whereTo, exactly ? "EXACTLY" : "COUNT", count, oneByOne ? "OBO" : "BULK" };
        return Execute(source, (rc, k) => rc.Execute<T[]>("LMOVEM", args), true);
    }

    /// <summary>阻塞式原子移动列表元素（Redis 6.2+）</summary>
    /// <remarks>
    /// LMOVE的阻塞版本，如果source列表为空则阻塞等待。
    /// whereFrom: LEFT=头部弹出, RIGHT=尾部弹出
    /// whereTo: LEFT=头部推入, RIGHT=尾部推入
    /// </remarks>
    /// <typeparam name="T">元素类型</typeparam>
    /// <param name="source">源列表</param>
    /// <param name="destination">目标列表</param>
    /// <param name="whereFrom">弹出方向（LEFT/RIGHT）</param>
    /// <param name="whereTo">推入方向（LEFT/RIGHT）</param>
    /// <param name="secTimeout">阻塞超时，单位秒。设置前请确认该值不能超过FullRedis.Timeout</param>
    /// <returns>弹出的元素，超时返回默认值</returns>
    public virtual T? BLMove<T>(String source, String destination, String whereFrom, String whereTo, Int32 secTimeout)
    {
        source = GetKey(source);
        destination = GetKey(destination);
        return Execute(source, (rc, k) => rc.Execute<T>("BLMOVE", k, destination, whereFrom, whereTo, secTimeout), true);
    }

    /// <summary>从列表头部弹出一个元素</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <returns></returns>
    public virtual T? LPOP<T>(String key) => Execute(key, (rc, k) => rc.Execute<T>("LPOP", k), true);

    /// <summary>从多个列表中弹出元素（Redis 7.0+）</summary>
    /// <typeparam name="T">元素类型</typeparam>
    /// <param name="keys">列表键列表</param>
    /// <param name="fromLeft">true=从左弹出(LMPOP LEFT), false=从右弹出(LMPOP RIGHT)</param>
    /// <param name="count">弹出数量，默认1</param>
    /// <returns>(键名, 元素数组) 或 null（所有列表为空）</returns>
    public virtual Tuple<String, T[]?>? LMPop<T>(String[] keys, Boolean fromLeft = true, Int32 count = 1)
    {
        RequireVersion("7.0", "LMPOP");

        var args = new List<Object> { keys.Length };
        foreach (var key in keys)
        {
            args.Add(GetKey(key));
        }
        args.Add(fromLeft ? "LEFT" : "RIGHT");
        if (count > 1)
        {
            args.Add("COUNT");
            args.Add(count);
        }

        var rs = Execute(keys[0], (rc, k) => rc.Execute<Object[]>("LMPOP", args.ToArray()), true);
        if (rs == null || rs.Length < 2) return null;

        var keyName = (rs[0] as IPacket)?.ToStr() ?? rs[0]?.ToString() ?? "";
        var items = rs[1] is Object[] arr ? arr.Select(e =>
        {
            if (e is IPacket pk) return (T?)Encoder.Decode(pk, typeof(T));
            if (e is String str) return (T?)RedisClient.ChangeType(str, typeof(T));
            return default;
        }).ToArray() : null;

        return new Tuple<String, T[]?>(keyName, items);
    }

    /// <summary>从列表末尾弹出一个元素，阻塞</summary>
    /// <remarks>
    /// RPOP 的阻塞版本，因为这个命令会在给定list无法弹出任何元素的时候阻塞连接。
    /// 该命令会按照给出的 key 顺序查看 list，并在找到的第一个非空 list 的尾部弹出一个元素。
    /// </remarks>
    /// <typeparam name="T"></typeparam>
    /// <param name="keys"></param>
    /// <param name="secTimeout"></param>
    /// <returns></returns>
    public virtual Tuple<String, T?>? BRPOP<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicProperties)] T>(String[] keys, Int32 secTimeout = 0)
    {
        var sb = new StringBuilder();
        foreach (var item in keys)
        {
            var key = GetKey(item);
            if (sb.Length <= 0)
                sb.Append($"{key}");
            else
                sb.Append($" {key}");
        }
        var rs = Execute(keys[0], (rc, k) => rc.Execute<String[]>("BRPOP", sb.ToString(), secTimeout), true);
        if (rs == null || rs.Length != 2) return null;

        if (typeof(T) == typeof(String)) return new Tuple<String, T?>(rs[0], (T)(Object)rs[1]);

        return new Tuple<String, T?>(rs[0], (T?)JsonHost.Read(rs[1], typeof(T), null));
    }

    /// <summary>从列表末尾弹出一个元素，阻塞</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <param name="secTimeout"></param>
    /// <returns></returns>
    public virtual T? BRPOP<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicProperties)] T>(String key, Int32 secTimeout = 0)
    {
        var rs = BRPOP<T>([key], secTimeout);
        return rs == null ? default : rs.Item2;
    }

    /// <summary>从列表头部弹出一个元素，阻塞</summary>
    /// <remarks>
    /// 命令 LPOP 的阻塞版本，这是因为当给定列表内没有任何元素可供弹出的时候，连接将被 BLPOP 命令阻塞。
    /// 当给定多个 key 参数时，按参数 key 的先后顺序依次检查各个列表，弹出第一个非空列表的头元素。
    /// </remarks>
    /// <typeparam name="T"></typeparam>
    /// <param name="keys"></param>
    /// <param name="secTimeout"></param>
    /// <returns></returns>
    public virtual Tuple<String, T?>? BLPOP<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicProperties)] T>(String[] keys, Int32 secTimeout = 0)
    {
        var sb = new StringBuilder();
        foreach (var item in keys)
        {
            var key = GetKey(item);
            if (sb.Length <= 0)
                sb.Append($"{key}");
            else
                sb.Append($" {key}");
        }
        var rs = Execute(keys[0], (rc, k) => rc.Execute<String[]>("BLPOP", sb.ToString(), secTimeout), true);
        if (rs == null || rs.Length != 2) return null;

        if (typeof(T) == typeof(String)) return new Tuple<String, T?>(rs[0], (T)(Object)rs[1]);

        return new Tuple<String, T?>(rs[0], (T?)JsonHost.Read(rs[1], typeof(T), null));
    }

    /// <summary>从列表头部弹出一个元素，阻塞</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <param name="secTimeout"></param>
    /// <returns></returns>
    public virtual T? BLPOP<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicProperties)] T>(String key, Int32 secTimeout = 0)
    {
        var rs = BLPOP<T>([key], secTimeout);
        return rs == null ? default : rs.Item2;
    }

    /// <summary>查找列表中元素的位置（Redis 6.0.6+）</summary>
    /// <param name="key">列表键</param>
    /// <param name="element">要查找的元素</param>
    /// <param name="rank">指定返回第几个匹配项（1=第一个，-1=最后一个，0=全部）</param>
    /// <param name="count">最多返回多少个匹配项</param>
    /// <param name="maxLen">最大比较长度，0表示不限制</param>
    /// <returns>匹配位置列表，找不到返回空数组</returns>
    public virtual Int32[]? LPos(String key, String element, Int32 rank = 0, Int32 count = 0, Int32 maxLen = 0)
    {
        var args = new List<Object> { GetKey(key), element };
        if (rank != 0) { args.Add("RANK"); args.Add(rank); }
        if (count > 0) { args.Add("COUNT"); args.Add(count); }
        if (maxLen > 0) { args.Add("MAXLEN"); args.Add(maxLen); }

        // LPOS 在不指定 COUNT 时返回单个整数，指定 COUNT 时返回数组
        if (count > 0)
        {
            var rs = Execute(key, (rc, k) => rc.Execute<Object[]>("LPOS", args.ToArray()));
            if (rs == null || rs.Length == 0) return [];
            return rs.Select(e => (e as IPacket)?.ToStr().ToInt() ?? (e is String s ? s.ToInt() : 0)).ToArray();
        }
        else
        {
            var obj = Execute(key, (rc, k) => rc.Execute<Object>("LPOS", args.ToArray()));
            if (obj == null) return [];

            var pos = (obj is IPacket pk) ? pk.ToStr().ToInt() : obj.ToInt();
            return [pos];
        }
    }

    /// <summary>批量判断成员是否属于集合（Redis 6.2+）</summary>
    /// <param name="key">集合键</param>
    /// <param name="members">成员列表</param>
    /// <returns>每个成员的判断结果（1=存在，0=不存在）</returns>
    public virtual Int32[]? SMIsMember(String key, params String[] members)
    {
        var args = new List<Object> { GetKey(key) };
        args.AddRange(members.Cast<Object>());
        return Execute(key, (rc, k) => rc.Execute<Int32[]>("SMISMEMBER", args.ToArray()));
    }

    /// <summary>批量获取有序集合成员的分数（Redis 6.2+）</summary>
    /// <param name="key">有序集合键</param>
    /// <param name="members">成员列表</param>
    /// <returns>每个成员对应的分数</returns>
    public virtual Double[]? ZMScore(String key, params String[] members)
    {
        var args = new List<Object> { GetKey(key) };
        args.AddRange(members.Cast<Object>());
        var rs = Execute(key, (rc, k) => rc.Execute<Object[]>("ZMSCORE", args.ToArray()));
        if (rs == null || rs.Length == 0) return [];
        return rs.Select(e => (e as IPacket)?.ToStr().ToDouble() ?? 0).ToArray();
    }

    /// <summary>随机获取有序集合中的成员（Redis 6.2+）</summary>
    /// <typeparam name="T">成员类型</typeparam>
    /// <param name="key">有序集合键</param>
    /// <param name="count">获取数量，正数=不重复，负数=可重复</param>
    /// <param name="withScores">是否同时返回分数</param>
    /// <returns>成员列表（如果withScores则交替返回成员和分数）</returns>
    public virtual T[]? ZRandMember<T>(String key, Int32 count = 1, Boolean withScores = false)
    {
        if (withScores)
            return Execute(key, (rc, k) => rc.Execute<T[]>("ZRANDMEMBER", k, count, "WITHSCORES"));
        else
            return Execute(key, (rc, k) => rc.Execute<T[]>("ZRANDMEMBER", k, count));
    }

    /// <summary>从有序集合中弹出最小分数的成员（阻塞版）</summary>
    /// <typeparam name="T">成员类型</typeparam>
    /// <param name="keys">有序集合键列表</param>
    /// <param name="secTimeout">阻塞超时（秒）</param>
    /// <returns>(键名, 成员, 分数) 或 null</returns>
    public virtual Tuple<String, T?, Double>? BZPopMin<T>(String[] keys, Int32 secTimeout = 0)
    {
        var args = new List<Object>();
        foreach (var key in keys)
        {
            args.Add(GetKey(key));
        }
        args.Add(secTimeout);

        var rs = Execute(keys[0], (rc, k) => rc.Execute<Object[]>("BZPOPMIN", args.ToArray()), true);
        if (rs == null || rs.Length < 3) return null;

        var keyName = (rs[0] as IPacket)?.ToStr() ?? "";
        var member = rs[1] is IPacket pk ? (T)Encoder.Decode(pk, typeof(T))! : default!;
        var score = (rs[2] as IPacket)?.ToStr().ToDouble() ?? 0;

        return new Tuple<String, T?, Double>(keyName, member, score);
    }

    /// <summary>从有序集合中弹出最小分数的成员（阻塞版）</summary>
    /// <typeparam name="T">成员类型</typeparam>
    /// <param name="key">有序集合键</param>
    /// <param name="secTimeout">阻塞超时（秒）</param>
    /// <returns>(成员, 分数) 或 null</returns>
    public virtual Tuple<T?, Double>? BZPopMin<T>(String key, Int32 secTimeout = 0)
    {
        var rs = BZPopMin<T>([key], secTimeout);
        return rs == null ? null : new Tuple<T?, Double>(rs.Item2, rs.Item3);
    }

    /// <summary>从有序集合中弹出最大分数的成员（阻塞版）</summary>
    /// <typeparam name="T">成员类型</typeparam>
    /// <param name="keys">有序集合键列表</param>
    /// <param name="secTimeout">阻塞超时（秒）</param>
    /// <returns>(键名, 成员, 分数) 或 null</returns>
    public virtual Tuple<String, T?, Double>? BZPopMax<T>(String[] keys, Int32 secTimeout = 0)
    {
        var args = new List<Object>();
        foreach (var key in keys)
        {
            args.Add(GetKey(key));
        }
        args.Add(secTimeout);

        var rs = Execute(keys[0], (rc, k) => rc.Execute<Object[]>("BZPOPMAX", args.ToArray()), true);
        if (rs == null || rs.Length < 3) return null;

        var keyName = (rs[0] as IPacket)?.ToStr() ?? "";
        var member = rs[1] is IPacket pk ? (T)Encoder.Decode(pk, typeof(T))! : default!;
        var score = (rs[2] as IPacket)?.ToStr().ToDouble() ?? 0;

        return new Tuple<String, T?, Double>(keyName, member, score);
    }

    /// <summary>从有序集合中弹出最大分数的成员（阻塞版）</summary>
    /// <typeparam name="T">成员类型</typeparam>
    /// <param name="key">有序集合键</param>
    /// <param name="secTimeout">阻塞超时（秒）</param>
    /// <returns>(成员, 分数) 或 null</returns>
    public virtual Tuple<T?, Double>? BZPopMax<T>(String key, Int32 secTimeout = 0)
    {
        var rs = BZPopMax<T>([key], secTimeout);
        return rs == null ? null : new Tuple<T?, Double>(rs.Item2, rs.Item3);
    }

    /// <summary>从多个有序集合中弹出元素（Redis 7.0+）</summary>
    /// <typeparam name="T">成员类型</typeparam>
    /// <param name="keys">有序集合键列表</param>
    /// <param name="min">true=弹出最小分数(MIN), false=弹出最大分数(MAX)</param>
    /// <param name="count">弹出数量，默认1</param>
    /// <returns>(键名, 成员分数对列表) 或 null（所有集合为空）</returns>
    public virtual Tuple<String, IDictionary<T, Double>?>? ZMPop<T>(String[] keys, Boolean min = true, Int32 count = 1)
    {
        RequireVersion("7.0", "ZMPOP");
        var args = new List<Object> { keys.Length };
        foreach (var key in keys)
        {
            args.Add(GetKey(key));
        }
        args.Add(min ? "MIN" : "MAX");
        if (count > 1)
        {
            args.Add("COUNT");
            args.Add(count);
        }

        var rs = Execute(keys[0], (rc, k) => rc.Execute<Object[]>("ZMPOP", args.ToArray()), true);
        if (rs == null || rs.Length < 2) return null;

        var keyName = (rs[0] as IPacket)?.ToStr() ?? rs[0]?.ToString() ?? "";
        var dic = new Dictionary<T, Double>();
        if (rs[1] is Object[] arr)
        {
            for (var i = 0; i < arr.Length - 1; i += 2)
            {
                T? member;
                if (arr[i] is IPacket pkM)
                    member = (T?)Encoder.Decode(pkM, typeof(T));
                else if (arr[i] is String strM)
                    member = (T?)RedisClient.ChangeType(strM, typeof(T));
                else
                {
                    WriteLog("ZMPop[{0}] unknown member type: {1}", i, arr[i]?.GetType().Name);
                    continue;
                }

                Double score;
                if (arr[i + 1] is IPacket pkS)
                    score = pkS.ToStr().ToDouble();
                else if (arr[i + 1] is String strS)
                    score = strS.ToDouble();
                else
                {
                    WriteLog("ZMPop[{0}] unknown score type: {1}", i + 1, arr[i + 1]?.GetType().Name);
                    score = 0;
                }

                if (member != null) dic[member] = score;
            }
        }
        else if (rs[1] != null)
        {
            WriteLog("ZMPop rs[1] is not an array: {0}", rs[1].GetType().Name);
        }

        return new Tuple<String, IDictionary<T, Double>?>(keyName, dic);
    }

    /// <summary>向集合添加多个元素</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <param name="members"></param>
    /// <returns></returns>
    public virtual Int32 SADD<T>(String key, params T[] members)
    {
        key = GetKey(key);
        return Execute(key, (rc, k) => rc.ExecuteByKey<T, Int32>("SADD", key, members), true);
    }

    /// <summary>向集合删除多个元素</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <param name="members"></param>
    /// <returns></returns>
    public virtual Int32 SREM<T>(String key, params T[] members)
    {
        key = GetKey(key);
        return Execute(key, (rc, k) => rc.ExecuteByKey<T, Int32>("SREM", key, members), true);
    }

    /// <summary>获取所有元素</summary>
    /// <param name="key"></param>
    /// <returns></returns>
    public virtual T[]? SMEMBERS<T>(String key) => Execute(key, (r, k) => r.Execute<T[]>("SMEMBERS", k));

    /// <summary>返回集合元素个数</summary>
    /// <param name="key"></param>
    /// <returns></returns>
    public virtual Int32 SCARD(String key) => Execute(key, (rc, k) => rc.Execute<Int32>("SCARD", k));

    /// <summary>成员 member 是否是存储的集合 key的成员</summary>
    /// <param name="key"></param>
    /// <param name="member"></param>
    /// <returns></returns>
    public virtual Int32 SISMEMBER<T>(String key, T member) => Execute(key, (rc, k) => rc.Execute<Int32>("SISMEMBER", k, member));

    /// <summary>将member从source集合移动到destination集合中</summary>
    /// <param name="key"></param>
    /// <param name="dest"></param>
    /// <param name="member"></param>
    /// <returns></returns>
    public virtual T[]? SMOVE<T>(String key, String dest, T member) => Execute(key, (r, k) => r.Execute<T[]>("SMOVE", k, dest, member), true);

    /// <summary>随机获取多个</summary>
    /// <param name="key"></param>
    /// <param name="count"></param>
    /// <returns></returns>
    public virtual T[]? SRANDMEMBER<T>(String key, Int32 count) => Execute(key, (r, k) => r.Execute<T[]>("SRANDMEMBER", k, count));

    /// <summary>随机获取并弹出</summary>
    /// <param name="key"></param>
    /// <param name="count"></param>
    /// <returns></returns>
    public virtual T[]? SPOP<T>(String key, Int32 count) => Execute(key, (r, k) => r.Execute<T[]>("SPOP", k, count), true);

    /// <summary>获取多个集合交集基数（Redis 7.0+）</summary>
    /// <remarks>仅返回交集元素数量，不返回具体元素，比SINTER更省内存</remarks>
    /// <param name="keys">集合键列表</param>
    /// <param name="limit">最大返回数量，0表示不限制</param>
    /// <returns>交集元素数量</returns>
    public virtual Int32 SInterCard(String[] keys, Int32 limit = 0)
    {
        RequireVersion("7.0", "SINTERCARD");

        var args = new List<Object> { keys.Length };
        foreach (var key in keys)
        {
            args.Add(GetKey(key));
        }
        if (limit > 0)
        {
            args.Add("LIMIT");
            args.Add(limit);
        }
        return Execute(keys[0], (rc, k) => rc.Execute<Int32>("SINTERCARD", args.ToArray()));
    }

    /// <summary>获取多个集合并集基数（Redis 8.10+ SUNIONCARD）</summary>
    /// <param name="keys">集合键列表</param>
    /// <returns>并集元素数量</returns>
    public virtual Int64 SUnionCard(params String[] keys)
    {
        RequireVersion("8.10", "SUNIONCARD");

        if (keys == null || keys.Length == 0) return 0;

        var args = new List<Object> { keys.Length };
        foreach (var key in keys)
        {
            args.Add(GetKey(key));
        }
        return Execute(keys[0], (rc, k) => rc.Execute<Int64>("SUNIONCARD", args.ToArray()));
    }

    /// <summary>获取多个集合差集基数（Redis 8.10+ SDIFFCARD）</summary>
    /// <param name="keys">集合键列表，首个为基准集合</param>
    /// <returns>差集元素数量</returns>
    public virtual Int64 SDiffCard(params String[] keys)
    {
        RequireVersion("8.10", "SDIFFCARD");

        if (keys == null || keys.Length == 0) return 0;

        var args = new List<Object> { keys.Length };
        foreach (var key in keys)
        {
            args.Add(GetKey(key));
        }
        return Execute(keys[0], (rc, k) => rc.Execute<Int64>("SDIFFCARD", args.ToArray()));
    }

    /// <summary>交换两个数据库的所有键（Redis 4.0+）</summary>
    /// <remarks>交换后客户端连接不会自动切换数据库</remarks>
    /// <param name="db1">第一个数据库编号</param>
    /// <param name="db2">第二个数据库编号</param>
    /// <returns>成功返回OK</returns>
    public virtual String SwapDB(Int32 db1, Int32 db2) => Execute(rds => rds.Execute<String>("SWAPDB", db1, db2));

    /// <summary>获取慢查询日志</summary>
    /// <param name="count">获取条数，默认10</param>
    /// <returns>慢查询日志条目列表</returns>
    public virtual Object[]? SlowLogGet(Int32 count = 10) => Execute(rds => rds.Execute<Object[]>("SLOWLOG", "GET", count));

    /// <summary>获取慢查询日志当前条数</summary>
    /// <returns>慢查询日志数量</returns>
    public virtual Int32 SlowLogLen() => Execute(rds => rds.Execute<Int32>("SLOWLOG", "LEN"));

    /// <summary>清空慢查询日志</summary>
    /// <returns>成功返回OK</returns>
    public virtual String SlowLogReset() => Execute(rds => rds.Execute<String>("SLOWLOG", "RESET"));

    /// <summary>等待副本写入确认（Redis 3.0+）</summary>
    /// <remarks>阻塞当前客户端直到指定数量的副本确认写入，或超时</remarks>
    /// <param name="numSlaves">需要确认的副本数量</param>
    /// <param name="timeout">超时时间（毫秒），0表示一直阻塞</param>
    /// <returns>确认的副本数量</returns>
    public virtual Int32 Wait(Int32 numSlaves, Int32 timeout) => Execute(rds => rds.Execute<Int32>("WAIT", numSlaves, timeout));

    /// <summary>获取延迟分析报告（Redis 2.8.13+）</summary>
    /// <param name="eventName">事件名称，不指定返回所有</param>
    /// <returns>延迟分析数据</returns>
    public virtual Object[]? LatencyDoctor(String? eventName = null)
    {
        if (eventName != null)
            return Execute(rds => rds.Execute<Object[]>("LATENCY", "DOCTOR", eventName));
        else
            return Execute(rds => rds.Execute<Object[]>("LATENCY", "DOCTOR"));
    }

    /// <summary>获取延迟历史记录</summary>
    /// <param name="eventName">事件名称</param>
    /// <returns>延迟事件历史</returns>
    public virtual Object[]? LatencyHistory(String eventName) => Execute(rds => rds.Execute<Object[]>("LATENCY", "HISTORY", eventName));

    /// <summary>获取最新延迟事件</summary>
    /// <param name="eventName">事件名称，不指定返回所有</param>
    /// <returns>最新延迟事件</returns>
    public virtual Object[]? LatencyLatest(String? eventName = null)
    {
        if (eventName != null)
            return Execute(rds => rds.Execute<Object[]>("LATENCY", "LATEST", eventName));
        else
            return Execute(rds => rds.Execute<Object[]>("LATENCY", "LATEST"));
    }

    /// <summary>重置延迟事件统计</summary>
    /// <param name="eventName">事件名称，不指定重置所有</param>
    /// <returns>重置的事件数量</returns>
    public virtual Int32 LatencyReset(String? eventName = null)
    {
        if (eventName != null)
            return Execute(rds => rds.Execute<Int32>("LATENCY", "RESET", eventName));
        else
            return Execute(rds => rds.Execute<Int32>("LATENCY", "RESET"));
    }

    /// <summary>同步保存数据库到磁盘（SAVE）。阻塞服务器直至完成，生产环境慎用</summary>
    /// <returns>成功返回OK</returns>
    public virtual String? Save() => Execute(rds => rds.Execute<String>("SAVE"));

    /// <summary>后台异步保存数据库到磁盘（BGSAVE）</summary>
    /// <returns>状态信息，如“Background saving started”</returns>
    public virtual String? BgSave() => Execute(rds => rds.Execute<String>("BGSAVE"));

    /// <summary>后台异步重写AOF文件（BGREWRITEAOF）</summary>
    /// <returns>状态信息</returns>
    public virtual String? BgRewriteAof() => Execute(rds => rds.Execute<String>("BGREWRITEAOF"));

    /// <summary>最近一次成功保存到磁盘的时间点（LASTSAVE），Unix时间戳（秒）</summary>
    /// <returns>Unix时间戳（秒）</returns>
    public virtual Int64 LastSave() => Execute(rds => rds.Execute<Int64>("LASTSAVE"));

    /// <summary>获取配置参数（CONFIG GET）</summary>
    /// <param name="pattern">参数名或通配模式，如 maxmemory、*max-entries*</param>
    /// <returns>键值平铺数组 [名称, 值, ...]，与命令行返回一致</returns>
    public virtual String[]? ConfigGet(String pattern) => Execute(rds => rds.Execute<String[]>("CONFIG", "GET", pattern));

    /// <summary>设置配置参数（CONFIG SET），运行期生效</summary>
    /// <param name="parameter">参数名</param>
    /// <param name="value">参数值</param>
    /// <returns>成功返回true</returns>
    public virtual Boolean ConfigSet(String parameter, String value) => Execute(rds => rds.Execute<String>("CONFIG", "SET", parameter, value) == "OK");

    /// <summary>将内存中的配置重写到配置文件（CONFIG REWRITE）</summary>
    /// <returns>成功返回true</returns>
    public virtual Boolean ConfigRewrite() => Execute(rds => rds.Execute<String>("CONFIG", "REWRITE") == "OK");

    /// <summary>重置服务器运行统计信息（CONFIG RESETSTAT）</summary>
    /// <returns>成功返回true</returns>
    public virtual Boolean ConfigResetStat() => Execute(rds => rds.Execute<String>("CONFIG", "RESETSTAT") == "OK");

    /// <summary>将脚本加载到脚本缓存（SCRIPT LOAD）</summary>
    /// <remarks>服务端仅缓存脚本文本，不执行；返回的SHA1可用于EVALSHA</remarks>
    /// <param name="script">Lua脚本内容</param>
    /// <returns>脚本SHA1摘要</returns>
    public virtual String? ScriptLoad(String script) => Execute(rds => rds.Execute<String>("SCRIPT", "LOAD", script));

    /// <summary>判断脚本是否存在于脚本缓存（SCRIPT EXISTS）</summary>
    /// <param name="sha1s">脚本SHA1摘要列表</param>
    /// <returns>与输入等长的存在性数组（1/0）</returns>
    public virtual Int32[]? ScriptExists(params String[] sha1s)
    {
        var ps = new List<Object> { "EXISTS" };
        ps.AddRange(sha1s.Cast<Object>());

        return Execute(rds => rds.Execute<Int32[]>("SCRIPT", ps.ToArray()));
    }

    /// <summary>清空脚本缓存（SCRIPT FLUSH）</summary>
    /// <returns>成功返回true</returns>
    public virtual Boolean ScriptFlush() => Execute(rds => rds.Execute<String>("SCRIPT", "FLUSH") == "OK");

    /// <summary>获取当前连接的用户名（ACL WHOAMI，Redis 6.0+）</summary>
    /// <returns>用户名</returns>
    public virtual String? AclWhoAmI()
    {
        RequireVersion("6.0", "ACL WHOAMI");
        return Execute(rds => rds.Execute<String>("ACL", "WHOAMI"));
    }

    /// <summary>获取所有用户及其规则（ACL LIST，Redis 6.0+）</summary>
    /// <returns>用户规则描述列表</returns>
    public virtual String[]? AclList()
    {
        RequireVersion("6.0", "ACL LIST");
        return Execute(rds => rds.Execute<String[]>("ACL", "LIST"));
    }

    /// <summary>获取指定用户的规则（ACL GETUSER，Redis 6.0+）</summary>
    /// <param name="username">用户名</param>
    /// <returns>用户信息原始回复</returns>
    public virtual Object[]? AclGetUser(String username)
    {
        RequireVersion("6.0", "ACL GETUSER");
        return Execute(rds => rds.Execute<Object[]>("ACL", "GETUSER", username));
    }

    /// <summary>设置用户规则（ACL SETUSER，Redis 6.0+）</summary>
    /// <param name="username">用户名</param>
    /// <param name="rules">规则列表，如 on、&gt;password、~key:*、+get</param>
    /// <returns>成功返回true</returns>
    public virtual Boolean AclSetUser(String username, params String[] rules)
    {
        RequireVersion("6.0", "ACL SETUSER");

        var ps = new List<Object> { "SETUSER", username };
        ps.AddRange(rules.Cast<Object>());

        return Execute(rds => rds.Execute<String>("ACL", ps.ToArray()) == "OK");
    }

    /// <summary>删除用户（ACL DELUSER，Redis 6.0+）</summary>
    /// <param name="usernames">用户名列表</param>
    /// <returns>删除的用户数量</returns>
    public virtual Int32 AclDelUser(params String[] usernames)
    {
        RequireVersion("6.0", "ACL DELUSER");

        var ps = new List<Object> { "DELUSER" };
        ps.AddRange(usernames.Cast<Object>());

        return Execute(rds => rds.Execute<Int32>("ACL", ps.ToArray()));
    }

    /// <summary>获取命令分类，或分类下的命令列表（ACL CAT，Redis 6.0+）</summary>
    /// <param name="category">分类名，null或空表示获取所有分类</param>
    /// <returns>命令或分类列表</returns>
    public virtual String[]? AclCat(String? category = null)
    {
        RequireVersion("6.0", "ACL CAT");

        if (category.IsNullOrEmpty())
            return Execute(rds => rds.Execute<String[]>("ACL", "CAT"));
        else
            return Execute(rds => rds.Execute<String[]>("ACL", "CAT", category));
    }

    /// <summary>配置主从复制（SLAVEOF/REPLICAOF）</summary>
    /// <param name="host">主节点地址，null或空字符串表示取消复制</param>
    /// <param name="port">主节点端口</param>
    /// <returns>成功返回OK</returns>
    public virtual String ReplicaOf(String? host, Int32 port = 6379)
    {
        if (host.IsNullOrEmpty())
            return Execute(rds => rds.Execute<String>("REPLICAOF", "NO", "ONE"));
        else
            return Execute(rds => rds.Execute<String>("REPLICAOF", host, port));
    }

    /// <summary>执行lua脚本</summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="script"></param>
    /// <param name="keys"></param>
    /// <param name="args"></param>
    /// <returns></returns>
    public virtual T? Eval<T>(String script, String[] keys, Object[] args)
    {
        // EVAL script numkeys [key [key ...]] [arg [arg ...]]
        keys ??= [];
        args ??= [];
        var ps = new List<Object>(2 + keys.Length + args.Length)
        {
            script,
            keys.Length
        };
        foreach (var key in keys)
        {
            ps.Add(GetKey(key));
        }
        foreach (var arg in args)
        {
            ps.Add(arg);
        }

        // 必须展开为数组，否则 List 会被整体序列化为单个参数，导致参数数量错误
        return Execute(keys.Length > 0 ? keys[0] : "", (rc, k) => rc.Execute<T>("EVAL", ps.ToArray()), true);
    }

    /// <summary>执行脚本缓存中的脚本（EVALSHA）</summary>
    /// <typeparam name="T">返回值类型</typeparam>
    /// <param name="sha1">脚本SHA1摘要，由SCRIPT LOAD或首次EVAL产生</param>
    /// <param name="keys">键列表</param>
    /// <param name="args">参数列表</param>
    /// <returns>脚本执行结果</returns>
    public virtual T? EvalSha<T>(String sha1, String[]? keys = null, Object[]? args = null)
    {
        // EVALSHA sha1 numkeys [key [key ...]] [arg [arg ...]]
        keys ??= [];
        args ??= [];
        var ps = new List<Object>(2 + keys.Length + args.Length)
        {
            sha1,
            keys.Length
        };
        foreach (var key in keys)
        {
            ps.Add(GetKey(key));
        }
        foreach (var arg in args)
        {
            ps.Add(arg);
        }

        // 必须展开为数组，否则 List 会被整体序列化为单个参数，导致参数数量错误
        return Execute(keys.Length > 0 ? keys[0] : "", (rc, k) => rc.Execute<T>("EVALSHA", ps.ToArray()), true);
    }

    /// <summary>调用已加载的Redis函数（Redis 7.0+）</summary>
    /// <typeparam name="T">返回类型</typeparam>
    /// <param name="function">函数名</param>
    /// <param name="keys">键列表</param>
    /// <param name="args">参数列表</param>
    /// <returns>函数返回值</returns>
    public virtual T? FCall<T>(String function, String[] keys, Object[] args)
    {
        keys ??= [];
        args ??= [];
        var ps = new List<Object>(2 + keys.Length + args.Length) { function, keys.Length };
        foreach (var k in keys)
        {
            ps.Add(GetKey(k));
        }
        foreach (var a in args)
        {
            ps.Add(a);
        }
        // 必须展开为数组，否则 List 会被整体序列化为单个参数，导致参数数量错误
        return Execute(keys.Length > 0 ? keys[0] : "", (rc, k) => rc.Execute<T>("FCALL", ps.ToArray()), true);
    }

    /// <summary>以只读模式调用Redis函数（Redis 7.0+）</summary>
    /// <typeparam name="T">返回类型</typeparam>
    /// <param name="function">函数名</param>
    /// <param name="keys">键列表</param>
    /// <param name="args">参数列表</param>
    /// <returns>函数返回值</returns>
    public virtual T? FCallRO<T>(String function, String[] keys, Object[] args)
    {
        keys ??= [];
        args ??= [];
        var ps = new List<Object>(2 + keys.Length + args.Length) { function, keys.Length };
        foreach (var k in keys)
        {
            ps.Add(GetKey(k));
        }
        foreach (var a in args)
        {
            ps.Add(a);
        }
        // 必须展开为数组，否则 List 会被整体序列化为单个参数，导致参数数量错误
        return Execute(keys.Length > 0 ? keys[0] : "", (rc, k) => rc.Execute<T>("FCALL_RO", ps.ToArray()));
    }

    /// <summary>加载函数库到Redis（Redis 7.0+ FUNCTION LOAD）</summary>
    /// <param name="libraryCode">Lua函数库代码</param>
    /// <param name="replace">是否替换已有函数库</param>
    /// <returns>函数库名称</returns>
    public virtual String? FunctionLoad(String libraryCode, Boolean replace = false)
    {
        RequireVersion("7.0", "FUNCTION LOAD");

        if (replace)
            return Execute(rds => rds.Execute<String>("FUNCTION", "LOAD", "REPLACE", libraryCode));
        else
            return Execute(rds => rds.Execute<String>("FUNCTION", "LOAD", libraryCode));
    }

    /// <summary>列出已加载的函数库（Redis 7.0+ FUNCTION LIST）</summary>
    /// <param name="libraryName">函数库名称，不指定返回所有</param>
    /// <returns>函数库信息</returns>
    public virtual Object[]? FunctionList(String? libraryName = null)
    {
        RequireVersion("7.0", "FUNCTION LIST");

        if (libraryName != null)
            return Execute(rds => rds.Execute<Object[]>("FUNCTION", "LIST", "LIBRARYNAME", libraryName));
        else
            return Execute(rds => rds.Execute<Object[]>("FUNCTION", "LIST"));
    }

    /// <summary>删除函数库（Redis 7.0+ FUNCTION DELETE）</summary>
    /// <param name="libraryName">函数库名称</param>
    /// <returns>成功返回OK</returns>
    public virtual String FunctionDelete(String libraryName)
    {
        RequireVersion("7.0", "FUNCTION DELETE");
        return Execute(rds => rds.Execute<String>("FUNCTION", "DELETE", libraryName));
    }

    /// <summary>导出Prometheus格式的Redis指标</summary>
    /// <remarks>
    /// 基于INFO命令导出的指标转换为Prometheus文本格式。
    /// 包含连接数、内存、命令统计、CPU、键空间等核心指标。
    /// </remarks>
    /// <returns>Prometheus格式指标文本</returns>
    public virtual String GetPrometheusMetrics()
    {
        var inf = Info;
        if (inf == null || inf.Count == 0) return "";

        var sb = new StringBuilder();
        var prefix = "newlife_redis";

        // 连接数
        if (inf.TryGetValue("connected_clients", out var v))
            sb.AppendLine($"{prefix}_connected_clients {v}");
        if (inf.TryGetValue("blocked_clients", out v))
            sb.AppendLine($"{prefix}_blocked_clients {v}");

        // 内存
        if (inf.TryGetValue("used_memory", out v))
            sb.AppendLine($"{prefix}_used_memory_bytes {v}");
        if (inf.TryGetValue("used_memory_rss", out v))
            sb.AppendLine($"{prefix}_used_memory_rss_bytes {v}");
        if (inf.TryGetValue("mem_fragmentation_ratio", out v))
            sb.AppendLine($"{prefix}_mem_fragmentation_ratio {v}");

        // 命令统计
        if (inf.TryGetValue("total_commands_processed", out v))
            sb.AppendLine($"{prefix}_commands_processed_total {v}");
        if (inf.TryGetValue("instantaneous_ops_per_sec", out v))
            sb.AppendLine($"{prefix}_instantaneous_ops_per_sec {v}");

        // CPU
        if (inf.TryGetValue("used_cpu_sys", out v))
            sb.AppendLine($"{prefix}_used_cpu_sys_seconds {v}");
        if (inf.TryGetValue("used_cpu_user", out v))
            sb.AppendLine($"{prefix}_used_cpu_user_seconds {v}");

        // 键空间
        if (inf.TryGetValue("db0", out v) && v != null)
        {
            var parts = v.Split(',');
            foreach (var part in parts)
            {
                var kv = part.Split('=');
                if (kv.Length == 2)
                    sb.AppendLine($"{prefix}_db0_{kv[0]} {kv[1]}");
            }
        }

        // 复制
        if (inf.TryGetValue("connected_slaves", out v))
            sb.AppendLine($"{prefix}_connected_slaves {v}");

        return sb.ToString();
    }
    #endregion

    #region Tair扩展（阿里云）
    /// <summary>TairString：带版本号的设置（阿里云 Tair 扩展）</summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="key">键</param>
    /// <param name="value">值</param>
    /// <param name="version">版本号，用于CAS操作</param>
    /// <param name="expire">过期时间（秒），0表示不过期</param>
    /// <returns>成功返回OK</returns>
    public virtual String? ExSet<T>(String key, T value, Int64 version = 0, Int32 expire = 0)
    {
        if (expire > 0)
            return Execute(key, (rc, k) => rc.Execute<String>("EXSET", k, value, "EX", expire, "VER", version), true);
        else
            return Execute(key, (rc, k) => rc.Execute<String>("EXSET", k, value, "VER", version), true);
    }

    /// <summary>TairString：获取值及版本号（阿里云 Tair 扩展）</summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="key">键</param>
    /// <returns>(值, 版本号)，键不存在返回null</returns>
    public virtual Tuple<T?, Int64>? ExGet<T>(String key) where T : class
    {
        var rs = Execute(key, (rc, k) => rc.Execute<Object[]>("EXGET", k));
        if (rs == null || rs.Length < 2) return null;

        var val = rs[0] is IPacket pk ? (T)Encoder.Decode(pk, typeof(T))! : default!;
        var ver = (rs[1] as IPacket)?.ToStr().ToLong() ?? 0;
        return new Tuple<T?, Int64>(val, ver);
    }

    /// <summary>TairString：带版本号的递增（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="increment">增量</param>
    /// <param name="version">版本号，0表示不校验</param>
    /// <param name="expire">过期时间（秒），0表示不过期</param>
    /// <returns>(新值, 新版本号)</returns>
    public virtual Tuple<Int64, Int64>? ExIncrBy(String key, Int64 increment, Int64 version = 0, Int32 expire = 0)
    {
        var rs = expire > 0
            ? Execute(key, (rc, k) => rc.Execute<Object[]>("EXINCRBY", k, increment, "EX", expire, "VER", version), true)
            : Execute(key, (rc, k) => rc.Execute<Object[]>("EXINCRBY", k, increment, "VER", version), true);
        if (rs == null || rs.Length < 2) return null;

        var val = (rs[0] as IPacket)?.ToStr().ToLong() ?? 0;
        var ver = (rs[1] as IPacket)?.ToStr().ToLong() ?? 0;
        return new Tuple<Int64, Int64>(val, ver);
    }

    /// <summary>TairHash：设置哈希字段（支持字段级过期，阿里云 Tair 扩展）</summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="key">键</param>
    /// <param name="field">字段名</param>
    /// <param name="value">值</param>
    /// <param name="expire">字段过期时间（秒），0表示不过期</param>
    /// <param name="nx">仅当字段不存在时设置</param>
    /// <param name="ver">版本号，用于CAS</param>
    /// <returns>成功返回1</returns>
    public virtual Int32 ExHSet<T>(String key, String field, T value, Int32 expire = 0, Boolean nx = false, Int64 ver = 0)
    {
        var args = new List<Object> { GetKey(key), field, value };
        if (expire > 0) { args.Add("EX"); args.Add(expire); }
        if (nx) args.Add("NX");
        if (ver > 0) { args.Add("VER"); args.Add(ver); }
        return Execute(key, (rc, k) => rc.Execute<Int32>("EXHSET", args.ToArray()), true);
    }

    /// <summary>TairHash：获取哈希字段值（阿里云 Tair 扩展）</summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="key">键</param>
    /// <param name="field">字段名</param>
    /// <returns>字段值，不存在返回默认值</returns>
    public virtual T? ExHGet<T>(String key, String field) => Execute(key, (rc, k) => rc.Execute<T>("EXHGET", k, field));

    /// <summary>TairHash：批量获取哈希字段（阿里云 Tair 扩展）</summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="key">键</param>
    /// <param name="fields">字段名列表</param>
    /// <returns>字段值列表</returns>
    public virtual T[]? ExHMGet<T>(String key, params String[] fields) => Execute(key, (rc, k) => rc.ExecuteByKey<String, T[]>("EXHMGET", k, fields));

    /// <summary>TairHash：获取字段值及版本号（阿里云 Tair 扩展）</summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="key">键</param>
    /// <param name="field">字段名</param>
    /// <returns>(值, 版本号)</returns>
    public virtual Tuple<T?, Int64>? ExHGetWithVer<T>(String key, String field)
    {
        var rs = Execute(key, (rc, k) => rc.Execute<Object[]>("EXHGETWITHVER", k, field));
        if (rs == null || rs.Length < 2) return null;

        var val = rs[0] is IPacket pk ? (T)Encoder.Decode(pk, typeof(T))! : default!;
        var ver = (rs[1] as IPacket)?.ToStr().ToLong() ?? 0;
        return new Tuple<T?, Int64>(val, ver);
    }

    /// <summary>TairHash：字段值递增（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="field">字段名</param>
    /// <param name="increment">增量</param>
    /// <param name="expire">字段过期时间（秒），0表示不过期</param>
    /// <returns>递增后的值</returns>
    public virtual Int64 ExHIncrBy(String key, String field, Int64 increment, Int32 expire = 0)
    {
        if (expire > 0)
            return Execute(key, (rc, k) => rc.Execute<Int64>("EXHINCRBY", k, field, increment, "EX", expire), true);
        else
            return Execute(key, (rc, k) => rc.Execute<Int64>("EXHINCRBY", k, field, increment), true);
    }

    /// <summary>TairHash：获取字段剩余过期时间（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="field">字段名</param>
    /// <returns>剩余秒数，-1永不过期，-2不存在</returns>
    public virtual Int64 ExHPExpire(String key, String field) => Execute(key, (rc, k) => rc.Execute<Int64>("EXHPTTL", k, field));

    /// <summary>TairHash：获取所有字段名（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <returns>字段名列表</returns>
    public virtual String[]? ExHKeys(String key) => Execute(key, (rc, k) => rc.Execute<String[]>("EXHKEYS", k));

    /// <summary>TairHash：获取所有字段值（阿里云 Tair 扩展）</summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="key">键</param>
    /// <returns>字段值列表</returns>
    public virtual T[]? ExHVals<T>(String key) => Execute(key, (rc, k) => rc.Execute<T[]>("EXHVALS", k));

    /// <summary>TairHash：获取字段数量（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <returns>字段数量</returns>
    public virtual Int32 ExHLen(String key) => Execute(key, (rc, k) => rc.Execute<Int32>("EXHLEN", k));

    /// <summary>TairHash：删除字段（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="fields">字段名列表</param>
    /// <returns>成功删除的数量</returns>
    public virtual Int32 ExHDel(String key, params String[] fields)
    {
        var args = new List<Object> { GetKey(key) };
        args.AddRange(fields.Cast<Object>());
        return Execute(key, (rc, k) => rc.Execute<Int32>("EXHDEL", args.ToArray()), true);
    }

    /// <summary>TairZSet：添加成员及分数（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="score">分数。TairZSet 支持多维分数，如 "10#20"</param>
    /// <param name="member">成员</param>
    /// <returns>新增成员数量</returns>
    public virtual Int32 ExZAdd(String key, String score, String member) => Execute(key, (rc, k) => rc.Execute<Int32>("EXZADD", k, score, member), true);

    /// <summary>TairZSet：批量添加成员及分数（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="members">成员与分数映射，键为成员、值为分数</param>
    /// <returns>新增成员数量</returns>
    public virtual Int32 ExZAdd(String key, IDictionary<String, String> members)
    {
        if (members == null || members.Count == 0) return 0;

        var args = new List<Object> { GetKey(key) };
        foreach (var item in members)
        {
            args.Add(item.Value);
            args.Add(item.Key);
        }
        return Execute(key, (rc, k) => rc.Execute<Int32>("EXZADD", args.ToArray()), true);
    }

    /// <summary>TairZSet：成员分数递增（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="score">增量，支持多维分数</param>
    /// <param name="member">成员</param>
    /// <returns>递增后的分数</returns>
    public virtual String? ExZIncrBy(String key, String score, String member) => Execute(key, (rc, k) => rc.Execute<String>("EXZINCRBY", k, score, member), true);

    /// <summary>TairZSet：获取成员分数（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="member">成员</param>
    /// <returns>分数，成员不存在返回 null</returns>
    public virtual String? ExZScore(String key, String member) => Execute(key, (rc, k) => rc.Execute<String>("EXZSCORE", k, member));

    /// <summary>TairZSet：成员数量（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <returns>成员数量</returns>
    public virtual Int32 ExZCard(String key) => Execute(key, (rc, k) => rc.Execute<Int32>("EXZCARD", k));

    /// <summary>TairZSet：成员排名（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="member">成员</param>
    /// <returns>从 0 开始的升序排名，不存在返回 null</returns>
    public virtual Int32? ExZRank(String key, String member) => Execute(key, (rc, k) => rc.Execute<Int32?>("EXZRANK", k, member));

    /// <summary>TairZSet：成员逆序排名（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="member">成员</param>
    /// <returns>从 0 开始的降序排名，不存在返回 null</returns>
    public virtual Int32? ExZRevRank(String key, String member) => Execute(key, (rc, k) => rc.Execute<Int32?>("EXZREVRANK", k, member));

    /// <summary>TairZSet：按分数统计成员数量（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="min">最小分数</param>
    /// <param name="max">最大分数</param>
    /// <returns>成员数量</returns>
    public virtual Int32 ExZCount(String key, String min, String max) => Execute(key, (rc, k) => rc.Execute<Int32>("EXZCOUNT", k, min, max));

    /// <summary>TairZSet：按字典区间统计成员数量（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="min">最小成员</param>
    /// <param name="max">最大成员</param>
    /// <returns>成员数量</returns>
    public virtual Int32 ExZLexCount(String key, String min, String max) => Execute(key, (rc, k) => rc.Execute<Int32>("EXZLEXCOUNT", k, min, max));

    /// <summary>TairZSet：按排名区间获取成员（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="start">起始排名</param>
    /// <param name="stop">结束排名</param>
    /// <param name="withScores">是否同时返回分数</param>
    /// <returns>成员列表，withScores 为 true 时成员与分数交替返回</returns>
    public virtual String[]? ExZRange(String key, Int32 start, Int32 stop, Boolean withScores = false)
        => withScores
            ? Execute(key, (rc, k) => rc.Execute<String[]>("EXZRANGE", k, start, stop, "WITHSCORES"))
            : Execute(key, (rc, k) => rc.Execute<String[]>("EXZRANGE", k, start, stop));

    /// <summary>TairZSet：按排名区间逆序获取成员（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="start">起始排名</param>
    /// <param name="stop">结束排名</param>
    /// <param name="withScores">是否同时返回分数</param>
    /// <returns>成员列表，withScores 为 true 时成员与分数交替返回</returns>
    public virtual String[]? ExZRevRange(String key, Int32 start, Int32 stop, Boolean withScores = false)
        => withScores
            ? Execute(key, (rc, k) => rc.Execute<String[]>("EXZREVRANGE", k, start, stop, "WITHSCORES"))
            : Execute(key, (rc, k) => rc.Execute<String[]>("EXZREVRANGE", k, start, stop));

    /// <summary>TairZSet：按分数区间获取成员（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="min">最小分数</param>
    /// <param name="max">最大分数</param>
    /// <param name="withScores">是否同时返回分数</param>
    /// <param name="offset">跳过数量</param>
    /// <param name="count">返回数量，-1 表示不限制</param>
    /// <returns>成员列表，withScores 为 true 时成员与分数交替返回</returns>
    public virtual String[]? ExZRangeByScore(String key, String min, String max, Boolean withScores = false, Int32 offset = 0, Int32 count = -1)
    {
        var args = new List<Object> { GetKey(key), min, max };
        if (withScores) args.Add("WITHSCORES");
        if (offset > 0 || count >= 0)
        {
            args.Add("LIMIT");
            args.Add(offset);
            args.Add(count);
        }
        return Execute(key, (rc, k) => rc.Execute<String[]>("EXZRANGEBYSCORE", args.ToArray()));
    }

    /// <summary>TairZSet：按分数区间逆序获取成员（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="min">最小分数</param>
    /// <param name="max">最大分数</param>
    /// <param name="withScores">是否同时返回分数</param>
    /// <param name="offset">跳过数量</param>
    /// <param name="count">返回数量，-1 表示不限制</param>
    /// <returns>成员列表，withScores 为 true 时成员与分数交替返回</returns>
    public virtual String[]? ExZRevRangeByScore(String key, String min, String max, Boolean withScores = false, Int32 offset = 0, Int32 count = -1)
    {
        var args = new List<Object> { GetKey(key), min, max };
        if (withScores) args.Add("WITHSCORES");
        if (offset > 0 || count >= 0)
        {
            args.Add("LIMIT");
            args.Add(offset);
            args.Add(count);
        }
        return Execute(key, (rc, k) => rc.Execute<String[]>("EXZREVRANGEBYSCORE", args.ToArray()));
    }

    /// <summary>TairZSet：按字典区间获取成员（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="min">最小成员</param>
    /// <param name="max">最大成员</param>
    /// <param name="offset">跳过数量</param>
    /// <param name="count">返回数量，-1 表示不限制</param>
    /// <returns>成员列表</returns>
    public virtual String[]? ExZRangeByLex(String key, String min, String max, Int32 offset = 0, Int32 count = -1)
    {
        var args = new List<Object> { GetKey(key), min, max };
        if (offset > 0 || count >= 0)
        {
            args.Add("LIMIT");
            args.Add(offset);
            args.Add(count);
        }
        return Execute(key, (rc, k) => rc.Execute<String[]>("EXZRANGEBYLEX", args.ToArray()));
    }

    /// <summary>TairZSet：按字典区间逆序获取成员（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="min">最小成员</param>
    /// <param name="max">最大成员</param>
    /// <param name="offset">跳过数量</param>
    /// <param name="count">返回数量，-1 表示不限制</param>
    /// <returns>成员列表</returns>
    public virtual String[]? ExZRevRangeByLex(String key, String min, String max, Int32 offset = 0, Int32 count = -1)
    {
        var args = new List<Object> { GetKey(key), min, max };
        if (offset > 0 || count >= 0)
        {
            args.Add("LIMIT");
            args.Add(offset);
            args.Add(count);
        }
        return Execute(key, (rc, k) => rc.Execute<String[]>("EXZREVRANGEBYLEX", args.ToArray()));
    }

    /// <summary>TairZSet：删除成员（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="members">成员列表</param>
    /// <returns>删除数量</returns>
    public virtual Int32 ExZRem(String key, params String[] members)
    {
        var args = new List<Object> { GetKey(key) };
        args.AddRange(members.Cast<Object>());
        return Execute(key, (rc, k) => rc.Execute<Int32>("EXZREM", args.ToArray()), true);
    }

    /// <summary>TairZSet：按分数区间删除成员（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="min">最小分数</param>
    /// <param name="max">最大分数</param>
    /// <returns>删除数量</returns>
    public virtual Int32 ExZRemRangeByScore(String key, String min, String max) => Execute(key, (rc, k) => rc.Execute<Int32>("EXZREMRANGEBYSCORE", k, min, max), true);

    /// <summary>TairZSet：按排名区间删除成员（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="start">起始排名</param>
    /// <param name="stop">结束排名</param>
    /// <returns>删除数量</returns>
    public virtual Int32 ExZRemRangeByRank(String key, Int32 start, Int32 stop) => Execute(key, (rc, k) => rc.Execute<Int32>("EXZREMRANGEBYRANK", k, start, stop), true);

    /// <summary>TairZSet：按字典区间删除成员（阿里云 Tair 扩展）</summary>
    /// <param name="key">键</param>
    /// <param name="min">最小成员</param>
    /// <param name="max">最大成员</param>
    /// <returns>删除数量</returns>
    public virtual Int32 ExZRemRangeByLex(String key, String min, String max) => Execute(key, (rc, k) => rc.Execute<Int32>("EXZREMRANGEBYLEX", k, min, max), true);
    #endregion
}
