# NewLife.Redis 变更日志

## v7.0.2026.1201 (2026-12-01)

### 新特性
- **新增 net11.0 目标框架**：`NewLife.Redis.Extensions` 增加 net11.0 资产；测试工程、AOT 分析器门禁、CI 测试矩阵与包资产校验同步支持 net11.0（含 `-windows` 变体）

### Bug 修复
- **[fix]** 修复连接异常销毁后跳过 `Pool.Return`，槽位泄漏并最终抛出 `PoolFullException`（如 AllPool 已有 100,000 达到最大值）
- 去掉 `disposed`。原先销毁后把它设为 true，`finally` 里 `if (!disposed)` 就不再 `Return`。槽位只在 `Return` 时释放，这个开关等于把槽位漏掉。`ObjectPool.Return` 见到 `Disposed` 只释放槽位，不放回空闲集合，因此不需要这个标志，`finally` 始终 `Return`
- `TryDispose` 移到「`++i >= Retry` 则抛出」之前。顺序反过来时，最后一次失败来不及销毁，`finally` 会把坏连接归还进空闲池。`RedisException`、以及非网络异常仍归还活连接
- `Redis.Execute` / `ExecuteAsync`、`FullRedis` 节点执行与 `ExecuteAsync`、PubSub 退订失败、事务 `DISCARD` 失败都是这一处：先销毁不可复用的连接，再 `Return`
- **测试**：`PoolFullExceptionReproTests` 使用名为 All 的池，连续失败次数超过 `PoolMax`。修复前抛出池满异常，修复后繁忙数仍为 0

### 测试与质量
- **AOT 分析器门禁**：修复 Core 为 `Cache.CreateEventBus` 增加保留注解后重写产生的 IL2095，移除原 IL2091 抑制，分析器与 ILC 维持 0 告警
- **AotSmoke 场景 24**：关闭 `InvariantGlobalization` 的 NativeAOT 发布逐一校验 31 种语言词表与英文回退；`aot.yml` 的 linux-x64 以 `AOT_CHECK_LOCALES=1` 实跑，防止属性丢失后静默退化
- **词表规模校正**：主库 76 条、扩展组件 4 条，补充废弃包词表收口记录

### 依赖升级（仅正式版）
- `NewLife.Core` 升级至 `12.1.2026.1201` 正式版，发包工程不再引用 beta 版本
- `Microsoft.Extensions` 系列按目标框架主版本升级到最新补丁：net8.0 `DataProtection` `8.0.34`、net9.0 `9.0.23`、net10.0 `10.0.15`、net5.0 `System.Security.Cryptography.Xml` `6.0.2`
- `Microsoft.SourceLink.GitHub` `11.0.100`；测试组件 `Microsoft.NET.Test.Sdk` `18.12.0`、`NewLife.UnitTest` `1.2.2026.1201`；示例 `Swashbuckle.AspNetCore` `11.0.1`（RedisSwitch 受 `Microsoft.OpenApi` 2.x 约束保持 `10.3.1`）

### CI 与工程
- NuGet 发布迁移到 Trusted Publishing（OIDC），包版本与 tag 严格一致，tag 与 `VersionPrefix` 不一致时发版直接失败
- GitHub Actions 升级到最新主版本：checkout v7、setup-dotnet v6、upload-artifact v7、setup-qemu-action v4

### 文档
- README 徽章排列统一，生态版图同步至 8 层 44 项；目标框架覆盖更新为 netcoreapp3.1 → net11

---

## v7.0.2026.1024 (2026-10-24)

### 破坏性变更（升级须知）
- **依赖升级到 NewLife.Core 12.0.2026.1024**：本版首次跨越 Core 主版本，全面承接 v12 数据包所有权模型（`OwnerPacket` 引用计数、`Slice` 语义）与多语言、NativeAOT 能力；基于 Core v11 编译的调用方需随大版本重新编译，与仍锁定 Core 11 的组件混用会出现依赖冲突
- **`Message.GetBody<T>()` 签名变更**：改为 `GetBody<T>(String? primitiveKey = null)`，源码兼容但二进制不兼容，未重新编译的调用方运行时会找不到方法
- **程序集版本提升**：`AssemblyVersion` 由 `6.x.yyyy.MMdd` 变为 `7.0.yyyy.MMdd`，强名称绑定与声明式授权需按新版本调整
- **目标框架解析变化**：新增 `net8.0` 资产，net8.0 及以上宿主由原 `netstandard2.1` 改为加载 `net8.0` 资产（含 AOT 支持）；Core 12 已移除 netcoreapp3.1/net5.0/net7.0 资产，`net5.0` 与 `netcoreapp3.1` 宿主回退 `netstandard2.1`，`net7.0` 宿主回退 `net6.0`

### 新特性
- **Redis 事务**：新增 `RedisTransaction`，支持 `MULTI`/`EXEC`/`DISCARD`/`WATCH`/`UNWATCH`，事务命令独占连接执行
- **命令覆盖补齐**：新增持久化 `SAVE`/`BGSAVE`/`BGREWRITEAOF`/`LASTSAVE`、Stream `XAUTOCLAIM`、有序集合逆序与字典区间族、`LPUSHX`/`RPUSHX`、`GETDEL`/`PSETEX`/`MSETNX`/`SUBSTR`、`MOVE`/`RANDOMKEY`/`SORT`/`PTTL`/`EXPIREAT` 族
- **运维与脚本命令**：补齐 `ECHO`/`RESET`/`CLIENT`/`CONFIG`/`SCRIPT`/`EVALSHA`/`ACL` 系列，满足日常运维与灰度脚本需求
- **可观测性**：内置 OpenTelemetry `ActivitySource`，命令执行可接入 OTel 链路追踪
- **云与兼容实现**：新增 Valkey 服务器类型检测、阿里云 TairZSet（`EXZ*`），补齐 Redis 8.x 核心命令（`MSETEX`/`DELEX`/`DIGEST`/`XDELEX`/`XACKDEL`/`SUNIONCARD`/`SDIFFCARD`）
- **AOT 与 net8.0**：新增 `net8.0` 目标并完成 NativeAOT/裁剪适配，`IsAotCompatible` 常驻启用分析器门禁
- **运行时多语言**：运行时异常与日志消息词表扩展至 31 种语言，日志前缀不参与翻译；扩展组件接入独立词表

### Bug 修复
- **[fix]** 修复 `HGETEX`/`HGETDEL` 参数组装与数组响应解码
- **[fix]** 修复延迟队列转移循环重复启动导致的乱序消费
- **[fix]** 修复集群 MOVED 重定向端点解析错误与哨兵主节点切换失效
- **[fix]** 修复 PubSub 取消后未退订导致的连接池污染
- **[fix]** 修复 `RedisStream` 元数据未统一尾部注入导致基本类型带附加字段解码失败
- **[fix]** 修复异常追踪未记录命令参数

### 架构与优化
- **解决方案迁移 `.slnx`**：采用新格式解决方案文件
- **删除 AOT 注解垫片**：移除与 NewLife.Core 公开存根重复的本地垫片，避免类型冲突
- **集群日志带实例前缀**：槽操作错误日志可定位到具体节点
- **包元数据英文化**：程序集标题与描述统一英文，包描述保留双语

### 测试与质量
- 单元测试并行化并隔离整库操作，统计类用例清理共享 Redis 遗留状态
- 新增 AotSmoke 23 场景（含集群与哨兵拓扑），CI 增补 Android/iOS、riscv64/s390x 与龙芯 LA64 冒烟
- 新增运行时消息英文化门禁与词表校验，拦截硬编码中文异常与孤儿词表键

### 文档与本地化
- **README 重构**：11 种语言全覆盖，生态版图与团队介绍与 NewLife.Core 逐字对齐
- 新增需求文档、功能清单、架构文档、竞品分析与 AOT 兼容性分析，形成可追踪的研发基线

### 依赖升级
- `NewLife.Core` 升级至 `12.0.2026.1024`，`NewLife.UnitTest`/`NewLife.Stardust`/`BenchmarkDotNet` 同步升级

---
## v6.6.2026.0901 (2026-09-01)

### Bug 修复
- **[fix]** 修复 `FullRedis` `Eval`/`FCall`/`FCallRO` 参数组装为数组，避免参数数量错误，提升分布式主 key 路由准确性；补充只读函数、Lua 脚本参数展开、空参数等边界场景单元测试

### 安全与依赖
- **依赖包升级**：`Microsoft.Extensions` 系列按各目标框架主版本升级至最新补丁，`net10.0` DataProtection 由 10.0.9 升至 10.0.11，消除 `System.Security.Cryptography.Xml` 高危漏洞；`NewLife.Core`/SourceLink/测试组件等同步升级

---

## v6.6.2026.0802 (2026-08-02)

### 新特性
- **连接池配置与健康检查**：新增 `RedisPoolConfig` 配置类，支持最小空闲数/最大容量/空闲清理时间/最大生命周期/借出等待超时等参数；借出连接时对空闲超时的连接主动 PING 验证存活，提升长连接可靠性
- **命令组包预编码优化**：`GetCommandSize` 对复杂对象预编码并缓存复用，批量命令整体预编码，避免重复序列化，提升命令发送性能

### Bug 修复
- **[fix]** 修复 `Search` 系列 `count=-1`（默认全部）返回空的问题，通配符删除 `Remove("key*")` 恢复可用
- **[fix]** 修复 RedLock 毫秒级锁永不过期：`msExpire < 1000` 时整数除法为 0 导致无过期时间，改用 `SET PX NX`
- **[fix]** 修复 `GetCommandSize` 值类型参数估算不足导致缓冲区溢出（DateTime/大Decimal 参数序列化超过固定 20 字节估算）
- **[fix]** 修复集群 `Execute(String[])` 原地修改调用方数组、结果乱序、`List.Contains` O(n²) 去重问题
- **[fix]** 修复集群 `Search` 跨节点共享 SCAN 游标导致重复/漏键
- **[fix]** 修复扩展包 Async 假异步：`Task.Run` 包装同步实现改为真异步 `ExecuteAsync`，支持取消且不占线程池
- **[fix]** 修复 `ExecuteAsync` 重试使用 `Thread.Sleep` 阻塞线程池线程，改为 `Task.Delay`
- **[fix]** 修复队列阻塞消费运行时修改全局 `Redis.Timeout` 的线程安全问题，改为客户端级超时/链接令牌
- **[fix]** 修复 `ReadLine` 超长响应行静默截断（256 字符），超长降级 StringBuilder
- **[fix]** 修复 `ExecuteCommand` 内存池 buffer 异常时未归还、PubSub 连接异常时未归还连接池
- **[fix]** 修复连接池 catch 中销毁 client 后仍归还已销毁对象的问题

### 架构优化
- **RedLock 合并单实现**：`FullRedis.AcquireRedLock` 委托 `RedisRedLock`，消除双实现逻辑漂移
- **删除 PrefixedRedis 废弃类**：功能已被 `FullRedis.Prefix` 取代，破坏性变更
- **移除 `IncrementWithTtl`/`DecrementWithTtl` 方法**：删除累加/递减并获取 TTL 的 API，与基类保持一致（破坏性变更）
- **标记 `AddPrefixedRedis` 过时**：`[Obsolete]` 标注，改用支持 Prefix 的 `AddRedis` 注册

### 优化改进
- **RedisHash/RedisSet 全量遍历**：支持 `count<=0` 全量扫描，批量拉取数提升至 1000，提升大数据量遍历效率

### 测试与质量
- 新增 Search/通配符删除/批量入参不修改/RedLock 毫秒锁/值类型参数估算等回归测试
- 修复 `RedisCacheTests`/`DependencyInjectionTest` 硬编码 `127.0.0.1` 导致无法使用配置 Redis 的问题

---

## v6.5.2026.0702 (2026-07-02)

### 新特性
- **NuGet 安全审计**：启用 NuGet 审计，自动扫描依赖包已知漏洞，提升供应链安全
- **Redis 6.2~7.4+ 命令补全**：补全更多 Redis 命令与 API，提升命令覆盖率
- **阿里云 Tair 扩展**：支持 TairString/TairHash 等阿里云 Tair 企业版专属数据结构

### 测试与质量
- **RedisFact 智能测试特性**：引入 RedisFact 特性，自动跳过不可用 Redis 集成测试，提升 CI 测试稳定性
- **Redis 版本与 ACL 兼容**：增强对不同 Redis 版本和 ACL 认证场景的兼容性，优化测试健壮性
- **StreamInfo 解析增强**：增强 StreamInfo 等返回信息解析的健壮性，补充单元测试覆盖

### 优化改进
- **Stream/EventBus 埋点增强**：优化 RedisStream 消费埋点与链路追踪，增强 EventBus 消费循环启动与销毁逻辑
- **扩展包文档独立**：为各扩展包添加独立 Readme，标记旧包 `NewLife.Extensions.Caching.Redis` 为废弃
- **分布式锁完善**：支持 Redis 7.0+ 新特性与多云兼容场景下的分布式锁

---

## v6.5.2026.0601 (2026-06-01)

### 发布维护
- **稳定性维护发布**：6 月例行维护发版，无新增公共 API，保持与 6.5 系列完全兼容
- **持续交付**：延续上版对 RedisStream `XINFO` 异常恢复与 `ConsumeAsync` 健壮性增强成果

---

## v6.5.2026.0501 (2026-05-01)

### Bug 修复
- **[fix]** 修复 RedisStream 在 `XINFO` 返回 `ERR no such key` 时的错误处理，增强 `ConsumeAsync` 自动恢复能力

---

## v6.5.2026.0302 (2026-02-02 ~ 2026-03-02)

### 新特性
- 支持RESP3协议并优化核心性能分配
- 增强Garnet兼容性识别与文档说明
- 新增RedisSwitch示例项目（消息队列收发）

### 问题修复
- 修复代码评审中发现的问题（UTC时间、重试逻辑、冗余检查、未使用属性）

### 优化改进
- 重构基准测试，优化文档与启动流程
- 重构文档体系，提升可维护性

---

## v6.4.2026.0201 (2026-02-01)

### 新特性
- RedisStream队列增加信息展示功能
- 支持自动删除空闲消费组

### 问题修复
- 修正FullRedis.CreateEventBus方法
- 修复ShowInfo显示问题

### 优化改进
- 删除空闲消费组时，要求消费者为空，增强安全性

---

## v6.4.2026.0102 (2026-01-02)

### 优化改进
- 优化事件总线支持
