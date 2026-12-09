using System.Globalization;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using NewLife;
using NewLife.Caching;
using NewLife.Caching.Clusters;
using NewLife.Caching.Queues;
using NewLife.Caching.Services;
using NewLife.Messaging;
using NewLife.Serialization;
using QueueMessage = NewLife.Caching.Queues.Message;

var fail = 0;

void Check(String name, Action action)
{
    try
    {
        action();
        Console.WriteLine($"[PASS] {name}");
    }
    catch (Exception ex)
    {
        fail++;
        Console.WriteLine($"[FAIL] {name}: {ex.GetType().Name} - {ex.Message}");
    }
}

async Task CheckAsync(String name, Func<Task> action)
{
    try
    {
        await action();
        Console.WriteLine($"[PASS] {name}");
    }
    catch (Exception ex)
    {
        fail++;
        Console.WriteLine($"[FAIL] {name}: {ex.GetType().Name} - {ex.Message}");
    }
}

void CheckTopo(String name, String endpoint, Action action)
{
    var ss = endpoint.Split(':');
    var host = ss[0];
    var port = ss.Length > 1 ? ss[1].ToInt() : 0;
    var ok = false;
    try
    {
        using var client = new TcpClient();
        ok = client.ConnectAsync(host, port).Wait(1000) && client.Connected;
    }
    catch { }

    if (!ok)
    {
        // CI 已搭建拓扑时要求实跑，探测失败按场景失败处理，防止静默 SKIP 丢失防回归
        if (Environment.GetEnvironmentVariable("AOT_REQUIRE_TOPO") == "1")
        {
            fail++;
            Console.WriteLine($"[FAIL] {name}：拓扑 {endpoint} 不可达（AOT_REQUIRE_TOPO=1）");
            return;
        }

        Console.WriteLine($"[SKIP] {name}（拓扑 {endpoint} 未提供）");
        return;
    }

    Check(name, action);
}

Console.WriteLine("== NewLife.Redis NativeAOT 冒烟 ==");
Console.WriteLine($"IsDynamicCodeSupported = {RuntimeFeature.IsDynamicCodeSupported}");
Console.WriteLine($"JSON 主机 = {new RedisJsonEncoder().JsonHost?.GetType().FullName}");

// InvariantGlobalization 下命名区域不可用，词表源生成器跳过注册，仅保留英文回退
var cultureAvailable = true;
try { _ = new CultureInfo("zh-Hans"); } catch (CultureNotFoundException) { cultureAvailable = false; }
Console.WriteLine($"InvariantGlobalization = {!cultureAvailable}");

var redis = new FullRedis("127.0.0.1:6379", null!, 14) { Timeout = 3000 };

Check("运行时词表 本地化", () =>
{
    var text = Localization.Translate("Using Redis server: {0}", "127.0.0.1:6379");
    if (!cultureAvailable)
    {
        // CI 用非 invariant 发布实跑译文，这里防止设置丢失后静默退化为只验英文
        if (Environment.GetEnvironmentVariable("AOT_CHECK_LOCALES") == "1")
            throw new InvalidOperationException("AOT_CHECK_LOCALES=1 需要关闭 InvariantGlobalization");

        if (text != "Using Redis server: 127.0.0.1:6379") throw new InvalidOperationException($"英文回退不符：{text}");
        return;
    }

    Localization.Culture = new CultureInfo("zh-Hans");
    try
    {
        text = Localization.Translate("Using Redis server: {0}", "127.0.0.1:6379");
        if (!text.Contains("使用 Redis 服务器")) throw new InvalidOperationException($"译文不符：{text}");
    }
    finally
    {
        Localization.Culture = null;
    }

    // 逐一校验 31 种语言词表在原生编译下均已注册，任意一种未命中即失败
    String[] cultures =
    [
        "ar", "bn", "cs", "da", "de", "el", "es", "fa", "fi", "fr", "he", "hi", "hu", "id", "it", "ja",
        "ko", "ms", "nb", "nl", "pl", "pt", "ro", "ru", "sv", "th", "tr", "uk", "vi", "zh-Hans", "zh-Hant",
    ];
    foreach (var culture in cultures)
    {
        Localization.Culture = new CultureInfo(culture);
        try
        {
            text = Localization.Translate("Using Redis server: {0}", "127.0.0.1:6379");
            if (text == "Using Redis server: 127.0.0.1:6379") throw new InvalidOperationException($"{culture} 未命中译文");
        }
        finally
        {
            Localization.Culture = null;
        }
    }
});

Check("连接与服务器信息", () =>
{
    var ver = redis.Version;
    if (ver == null || ver.Major == 0) throw new InvalidOperationException("未取到服务器版本");
    Console.WriteLine($"       服务器版本：{ver}");
});

Check("子库 CreateSub（CreateInstance 覆写，无反射）", () =>
{
    using var sub = redis.CreateSub(14);
    if (sub.GetType() != typeof(FullRedis)) throw new InvalidOperationException($"子库类型不符：{sub.GetType().Name}");
    if (sub.Db != 14) throw new InvalidOperationException($"子库 Db 不符：{sub.Db}");

    sub.Set("aot:create-sub", "ok");
    if (sub.Get<String>("aot:create-sub") != "ok") throw new InvalidOperationException("子库读写失败");
    sub.Remove("aot:create-sub");
});

Check("RESP3 协议（HELLO 3 协商）", () =>
{
    using var r3 = new FullRedis("127.0.0.1:6379", null!, 14) { ProtocolVersion = 3, Timeout = 3000 };
    r3.Set("aot:resp3", "hello3");
    var v = r3.Get<String>("aot:resp3");
    if (v != "hello3") throw new InvalidOperationException($"读回：{v}");
    r3.Remove("aot:resp3");
});

Check("字符串 Set/Get", () =>
{
    redis.Set("aot:str", "hello-aot");
    var v = redis.Get<String>("aot:str");
    if (v != "hello-aot") throw new InvalidOperationException($"读回值不符：{v}");
});

Check("整数 INCR", () =>
{
    redis.Remove("aot:num");
    var n = redis.Increment("aot:num", 2);
    if (n != 2) throw new InvalidOperationException($"自增结果不符：{n}");
});

Check("Hash 字典", () =>
{
    redis.Remove("aot:hash");
    var hash = redis.GetDictionary<String>("aot:hash");
    hash["k1"] = "v1";
    hash["k2"] = "v2";
    if (hash["k1"] != "v1") throw new InvalidOperationException("HGET 读回失败");
});

Check("List 列表", () =>
{
    redis.Remove("aot:list");
    var list = redis.GetList<String>("aot:list");
    list.Add("a");
    list.Add("b");
    if (list.Count != 2) throw new InvalidOperationException($"LLEN={list.Count}");
});

Check("队列 生产/消费", () =>
{
    redis.Remove("aot:queue");
    var queue = redis.GetQueue<String>("aot:queue");
    queue.Add("job-1");
    var item = queue.TakeOne(2);
    if (item != "job-1") throw new InvalidOperationException($"取出：{item ?? "<null>"}");
});

Check("可靠队列 生产/消费", () =>
{
    redis.Remove("aot:rq*");
    var queue = redis.GetReliableQueue<String>("aot:rq");
    queue.Add("job-r1");
    var item = queue.TakeOne(2);
    if (item != "job-r1") throw new InvalidOperationException($"取出：{item ?? "<null>"}");
});

Check("泛型弹列 BLPOP/BRPOP（JSON 解码）", () =>
{
    redis.Remove("aot:blpop");
    var list1 = redis.GetList<Order>("aot:blpop");
    list1.Add(new Order { Id = 71, Name = "头" });
    var v1 = redis.BLPOP<Order>("aot:blpop", 2);
    if (v1?.Id != 71) throw new InvalidOperationException($"BLPOP：{v1?.Id}");

    redis.Remove("aot:brpop");
    var list2 = redis.GetList<Order>("aot:brpop");
    list2.Add(new Order { Id = 72, Name = "尾" });
    var v2 = redis.BRPOP<Order>("aot:brpop", 2);
    if (v2?.Id != 72) throw new InvalidOperationException($"BRPOP：{v2?.Id}");
});

Check("延迟队列 延迟投递", () =>
{
    redis.Remove("aot:dq*");
    var queue = redis.GetDelayQueue<Order>("aot:dq");
    queue.Add(new Order { Id = 51, Name = "延迟" }, 1);
    var item = queue.TakeOne(8);
    if (item?.Id != 51) throw new InvalidOperationException($"取出：{item?.Id}");
});

Check("JsonHelper 泛型往返", () =>
{
    var order = new Order { Id = 7, Name = "序列化", Time = new DateTime(2026, 10, 9) };
    var json = JsonHelper.ToJson(order);
    var order2 = JsonHelper.ToJsonEntity<Order>(json);
    if (order2?.Id != 7 || order2?.Name != "序列化") throw new InvalidOperationException($"往返失败：{json}");
});

Check("自定义对象 Redis 存取（编码器链路）", () =>
{
    var order = new Order { Id = 9, Name = "对象", Time = new DateTime(2026, 10, 9) };
    redis.Set("aot:order", order);
    var order2 = redis.Get<Order>("aot:order");
    if (order2?.Id != 9) throw new InvalidOperationException($"读回 Id={order2?.Id}");
});

Check("复杂类型 字典 JSON 存取", () =>
{
    var dic = new Dictionary<String, Int32> { ["a"] = 1, ["b"] = 2 };
    redis.Set("aot:dic", dic);
    var dic2 = redis.Get<Dictionary<String, Int32>>("aot:dic");
    if (dic2 == null || dic2.Count != 2 || dic2["b"] != 2) throw new InvalidOperationException("字典读回失败");
});

Check("Object 值字典 JSON 存取", () =>
{
    var dic = new Dictionary<String, Object> { ["n"] = 1, ["s"] = "x", ["b"] = true };
    redis.Set("aot:objdic", dic);
    var dic2 = redis.Get<Dictionary<String, Object>>("aot:objdic");
    if (dic2 == null || dic2.Count != 3) throw new InvalidOperationException("Object 字典读回失败");
});

Check("Stream 追加/读取", () =>
{
    redis.Remove("aot:stream");
    var stream = redis.GetStream<Order>("aot:stream");
    var id = stream.Add(new Order { Id = 11, Name = "流" });
    if (id.IsNullOrEmpty()) throw new InvalidOperationException("未返回消息 ID");
    var items = stream.Take(1).ToList();
    if (items.Count != 1 || items[0].Id != 11) throw new InvalidOperationException($"读取：{items.Count} 条");
});

Check("列表范围读取（LRANGE→T[]）", () =>
{
    redis.Remove("aot:list2");
    var list = (RedisList<Order>)redis.GetList<Order>("aot:list2");
    list.Add(new Order { Id = 21, Name = "数组" });
    list.Add(new Order { Id = 22, Name = "数组2" });
    var arr = list.GetAll();
    if (arr.Length != 2 || arr[1].Id != 22) throw new InvalidOperationException($"读取：{arr.Length}");
});

Check("JSON 数组 存取", () =>
{
    var orders = new[] { new Order { Id = 31 }, new Order { Id = 32 } };
    redis.Set("aot:arr", orders);
    var arr2 = redis.Get<Order[]>("aot:arr");
    if (arr2 == null || arr2.Length != 2 || arr2[1].Id != 32) throw new InvalidOperationException($"读回：{arr2?.Length}");
});

Check("Message 字段解码（GetBody 反射路径）", () =>
{
    var detail = new Detail { Sku = 9 };
    // 泛型入口保根：AOT 下反射解码嵌套类型要求其成员元数据被保留（等价于静态引用/上下文声明）
    _ = JsonHelper.ToJsonEntity<Detail>(JsonHelper.ToJson(detail));
    var msg = new QueueMessage { Body = ["Id", "42", "Name", "字段", "Detail", JsonHelper.ToJson(detail)] };
    var order = msg.GetBody<OrderDetail>();
    if (order?.Id != 42 || order?.Name != "字段" || order?.Detail?.Sku != 9) throw new InvalidOperationException("字段解码失败");
});

await CheckAsync("事件总线 发布/订阅", async () =>
{
    var topic = "aot:bus:" + Guid.NewGuid().ToString("N")[..8];
    using var bus = new RedisEventBus<Order>(redis, topic, "aot-group");

    var source = new TaskCompletionSource<Order>(TaskCreationOptions.RunContinuationsAsynchronously);
    bus.Subscribe((evt, ctx, ct) =>
    {
        source.TrySetResult(evt);
        return Task.CompletedTask;
    });

    // 稍等消费循环就绪后发布，规避“从最后位置消费”的时序竞态
    await Task.Delay(1_500);
    await bus.PublishAsync(new Order { Id = 61, Name = "事件" });

    var completed = await Task.WhenAny(source.Task, Task.Delay(15_000));
    if (completed != source.Task) throw new InvalidOperationException("事件未在 15 秒内送达");
    var evt = await source.Task;
    if (evt?.Id != 61) throw new InvalidOperationException($"事件内容不符：{evt?.Id}");

    redis.Remove(topic);
});

await CheckAsync("多消费组队列 发布/订阅", async () =>
{
    redis.Remove("aot:mcq*");
    // 多消费组队列的 Dispose 会释放传入的 Redis 实例，使用独立连接
    using var mcqRedis = new FullRedis("127.0.0.1:6379", null!, 14) { Timeout = 3000 };
    using var mcq = new MultipleConsumerGroupsQueue<Order>();
    mcq.Connect(mcqRedis, "aot:mcq");

    var source = new TaskCompletionSource<Order>(TaskCreationOptions.RunContinuationsAsynchronously);
    mcq.Received += (msgId, data) => source.TrySetResult(data);

    mcq.Subscribe("aot-app");
    // 稍等消费组与消费循环就绪后发布
    await Task.Delay(1_500);
    mcq.Publish(new Order { Id = 81, Name = "多组" });

    var completed = await Task.WhenAny(source.Task, Task.Delay(15_000));
    if (completed != source.Task) throw new InvalidOperationException("消息未在 15 秒内送达");
    var evt = await source.Task;
    if (evt?.Id != 81) throw new InvalidOperationException($"消息内容不符：{evt?.Id}");

    mcq.UnSubscribe();
});

await CheckAsync("PubSub 发布/订阅", async () =>
{
    using var cts = new CancellationTokenSource(5_000);
    var pb = new PubSub(redis, "aot:pb");

    var source = new TaskCompletionSource<String>(TaskCreationOptions.RunContinuationsAsynchronously);
    _ = Task.Run(() => pb.SubscribeAsync((t, s) => source.TrySetResult(s), cts.Token));

    // 稍等订阅就绪后发布
    await Task.Delay(500);
    pb.Publish("pubsub-hello");

    var completed = await Task.WhenAny(source.Task, Task.Delay(10_000));
    if (completed != source.Task) throw new InvalidOperationException("消息未在 10 秒内送达");
    var msg = await source.Task;
    if (msg != "pubsub-hello") throw new InvalidOperationException($"消息内容不符：{msg}");
});

var clusterEndpoint = Environment.GetEnvironmentVariable("AOT_CLUSTER") ?? "127.0.0.1:7000";
var sentinelEndpoint = Environment.GetEnvironmentVariable("AOT_SENTINEL") ?? "127.0.0.1:26379";

CheckTopo("集群模式 路由存取", clusterEndpoint, () =>
{
    using var cluster = new FullRedis(clusterEndpoint, null!, 0) { Timeout = 3000, AutoDetect = true };
    cluster.InitCluster();
    if (!"cluster".EqualIgnoreCase(cluster.Mode)) throw new InvalidOperationException($"未识别为集群模式：{cluster.Mode}");

    var keys = new[] { "aot:c1", "{tag}a", "{tag}b", "aot:c2" };
    foreach (var k in keys) cluster.Set(k, "v-" + k);
    foreach (var k in keys)
    {
        var v = cluster.Get<String>(k);
        if (v != "v-" + k) throw new InvalidOperationException($"{k} 读回：{v}");
    }

    // 跨节点批量获取。MGET 要求同槽，这里使用同槽键验证分组后批量执行
    var dic = cluster.GetAll<String>(["{tag}a", "{tag}b"]);
    if (dic == null || dic.Count != 2) throw new InvalidOperationException($"批量读取：{dic?.Count}");

    foreach (var k in keys) cluster.Remove(k);
});

CheckTopo("哨兵 节点发现与主从寻址", sentinelEndpoint, () =>
{
    using var sentinel = new RedisSentinel(new FullRedis(sentinelEndpoint, null!, 0) { Timeout = 3000 });
    var nodes = sentinel.GetNodes();
    if (nodes == null || nodes.Count == 0) throw new InvalidOperationException("未发现任何节点");
    var masters = sentinel.Replication?.Masters;
    if (masters == null || masters.Length == 0) throw new InvalidOperationException("未解析到主节点");
    Console.WriteLine($"       发现节点 {nodes.Count} 个，主节点 {masters.Length} 个");

    // 经哨兵寻址后数据存取
    using var sr = new FullRedis(sentinelEndpoint, null!, 0) { Timeout = 3000, AutoDetect = true };
    sr.InitCluster();
    sr.Set("aot:sentinel", "v-s");
    var v = sr.Get<String>("aot:sentinel");
    if (v != "v-s") throw new InvalidOperationException($"读回：{v}");
    sr.Remove("aot:sentinel");
});

redis.Remove("aot:str");
redis.Remove("aot:num");
redis.Remove("aot:hash");
redis.Remove("aot:list");
redis.Remove("aot:queue");
redis.Remove("aot:rq*");
redis.Remove("aot:blpop");
redis.Remove("aot:brpop");
redis.Remove("aot:dq*");
redis.Remove("aot:mcq*");
redis.Remove("aot:order");
redis.Remove("aot:dic");
redis.Remove("aot:objdic");
redis.Remove("aot:stream");
redis.Remove("aot:list2");
redis.Remove("aot:arr");

Console.WriteLine($"== 结果：{(fail == 0 ? "全部通过" : $"{fail} 项失败")} ==");
return fail == 0 ? 0 : 1;

public class Order
{
    public Int32 Id { get; set; }
    public String? Name { get; set; }
    public DateTime Time { get; set; }
}

public class OrderDetail
{
    public Int32 Id { get; set; }
    public String? Name { get; set; }
    public Detail? Detail { get; set; }
}

public class Detail
{
    public Int32 Sku { get; set; }
}
