# NewLife.Redis — Thành phần client Redis hiệu năng cao

![GitHub top language](https://img.shields.io/github/languages/top/newlifex/newlife.redis?logo=github)
![GitHub License](https://img.shields.io/github/license/NewLifeX/NewLife.Redis?logo=github)
![NuGet Downloads](https://img.shields.io/nuget/dt/NewLife.Redis?logo=nuget)
![NuGet](https://img.shields.io/nuget/v/NewLife.Redis?logo=nuget)
![NuGet prerelease](https://img.shields.io/nuget/vpre/NewLife.Redis?label=dev%20nuget&logo=nuget)
[![test](https://github.com/NewLifeX/NewLife.Redis/actions/workflows/test.yml/badge.svg?branch=master)](https://github.com/NewLifeX/NewLife.Redis/actions/workflows/test.yml)
[![locales](https://img.shields.io/badge/locales-31-2ea44f?logo=dotnet)](Doc/多语言本地化.md)
![platform](https://img.shields.io/badge/platform-Windows%20%7C%20Linux%20%7C%20macOS%20%7C%20Android%20%7C%20iOS-blue)
![arch](https://img.shields.io/badge/arch-x64%20%7C%20arm64%20%7C%20loongarch64%20%7C%20riscv64%20%7C%20s390x-orange)
[![contributors](https://img.shields.io/github/contributors/NewLifeX/NewLife.Redis?logo=github)](https://github.com/NewLifeX/NewLife.Redis/graphs/contributors)

<!-- lang:start -->
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

> ⚠️ Bản dịch này có thể đã lỗi thời, kể cả về cấu trúc; [README tiếng Anh](README.md) là bản chuẩn.

`NewLife.Redis` là thành phần client Redis cho .NET **hiệu năng cao / thông lượng lớn / dễ tích hợp**, do nhóm NewLife xây dựng. Từ năm 2017, nó đã chạy ổn định trên nhiều nền tảng sản xuất với hàng tỷ bản ghi và độ đồng thời cao, xử lý **hơn 80 tỷ** lượt gọi lệnh mỗi ngày.

> 📖 Tài liệu đầy đủ: [Yêu cầu (中文)](Doc/需求文档.md) | [Kiến trúc (中文)](Doc/架构文档.md) | [Danh sách tính năng (中文)](Doc/功能清单.md) | [Phân tích đối thủ (中文)](Doc/竞品分析.md) | [Tương thích Garnet (中文)](Doc/Garnet兼容性.md) | [Tương thích AOT (中文)](Doc/AOT兼容性分析.md)

**Mục lục**: [Bắt đầu nhanh](#bắt-đầu-nhanh) · [Tính năng chính](#tính-năng-chính) · [Bản đồ hệ sinh thái](#bản-đồ-hệ-sinh-thái) · [Tài liệu](#tài-liệu) · [Đóng góp](#đóng-góp) · [Nhóm](#nhóm) · [Giấy phép](#giấy-phép)

## Bắt đầu nhanh

### Cài đặt

```bash
# Stable release
dotnet add package NewLife.Redis
# ASP.NET Core extensions
dotnet add package NewLife.Redis.Extensions
# Development release (includes prereleases)
dotnet add package NewLife.Redis --prerelease
```

### Cách dùng cơ bản

**Khuyến nghị: dùng singleton, an toàn luồng, tái sử dụng trong toàn bộ vòng đời ứng dụng:**

```csharp
using NewLife.Caching;
using NewLife.Log;

XTrace.UseConsole();

var rds = new FullRedis("127.0.0.1:6379", "password", 0)
{
    Log = XTrace.Log,           // Optional: component-level logging
    AutoPipeline = 100,         // Optional: auto-commit pipeline when command count reaches 100
};

// Write an object (auto JSON serialization)
rds.Set("user:1", new { Name = "Alice", Age = 30 }, expire: 3600);

// Read (auto deserialization)
var name = rds.Get<String>("user:1");
Console.WriteLine(name);
```

**Chế độ chuỗi kết nối (khuyến nghị cho trung tâm cấu hình):**

```csharp
var rds = FullRedis.Create("server=127.0.0.1:6379;password=pass;db=0;timeout=3000");
```

### Hỗ trợ nền tảng

| Hạng mục | Phạm vi hỗ trợ |
| --- | --- |
| Framework đích | Một gói duy nhất: net45, net461, netstandard2.0, netstandard2.1, net8.0; gói mở rộng bổ sung netcoreapp3.1 → net11 |
| Hệ điều hành và kiến trúc | Windows, Linux, macOS, Android, iOS; x64, arm64, loongarch64, riscv64, s390x |
| NativeAOT | `net8.0` được đóng gói kèm kiểm tra `IsAotCompatible`; `AotSmoke/` cùng ma trận smoke trên CI bao phủ win-x64 / linux-x64 / linux-arm64 / linux-la64 (LA64 qua QEMU), trong khi win-arm64, macOS và các RID musl được biên dịch gốc. linux-x64 và win-x64 là cổng chặn bắt buộc, các nền tảng còn lại đang được theo dõi. Lưu ý: JIT dùng System.Text.Json còn NativeAOT dùng FastJson, nên văn bản JSON của đối tượng phức tạp có thể khác nhau — xem [Tương thích AOT](Doc/AOT兼容性分析.md) |

## Tính năng chính

<details>
<summary><b>Động cơ lõi</b> (7)</summary>

| Tính năng | Đặc điểm chính |
| --- | --- |
| Đã kiểm chứng ở quy mô lớn | Hơn 200 phiên bản Redis trong môi trường sản xuất, đỉnh điểm mỗi ngày hơn 100 triệu lượt ghi đối tượng nghiệp vụ và hơn 80 tỷ lượt gọi lệnh. |
| Độ trễ thấp | Một vòng Get/Set bao gồm cả mạng chỉ mất 200–600µs. |
| Thông lượng cao | Bể kết nối tích hợp (tới 100.000 kết nối đồng thời) với bộ phân tích RESP đồng bộ và tùy chọn gộp pipeline tự động. |
| Tự động thử lại và chuyển đổi nhiều địa chỉ | Danh sách nút phân tách bằng dấu phẩy, chuyển đổi nhanh khi lỗi mạng và cửa sổ che chắn 10 giây theo mặc định. |
| Bộ mã hóa có thể thay thế | Mặc định là JSON (`RedisJsonEncoder`), có thể mở rộng sang tuần tự hóa nhị phân qua `IPacketEncoder`. |
| Tracing APM | Tracing phân tán `ITracer` cùng bộ đếm hiệu năng `PerfCounter`. |
| Không phụ thuộc nặng | Chỉ dựa trên hệ sinh thái NewLife (ghi log, cấu hình, tuần tự hóa, bảo mật) bên cạnh BCL. |

</details>

<details>
<summary><b>Cấu trúc dữ liệu</b> (10)</summary>

| Cấu trúc | Đặc điểm chính |
| --- | --- |
| String KV + hàng loạt | MGET / MSET / INCR / APPEND / GETRANGE và các lệnh tương tự. |
| List | LPUSH / RPOP / LRANGE / LMOVE. |
| Hash | HGET / HSET / HMGET / HSCAN. |
| Set | SADD / SMEMBERS / SUNION / SDIFF. |
| Sorted Set | ZADD / ZRANGE / ZPOPMIN / ZSCAN. |
| Ngăn xếp | Lớp bao LIFO trên nền List. |
| Stream | Đầy đủ XADD / XREAD / XGROUP / XACK. |
| Geo | GEOADD / GEODIST / GEOSEARCH. |
| HyperLogLog | PFADD / PFCOUNT / PFMERGE. |
| Bitmap / Bitfield | SETBIT / BITCOUNT / BITFIELD (đã lên kế hoạch). |

</details>

<details>
<summary><b>Hàng đợi thông điệp và Pub/Sub</b> (7)</summary>

| Loại | Đặc điểm chính |
| --- | --- |
| `RedisQueue<T>` | Hàng đợi đơn giản với ngữ nghĩa giao tối đa một lần. |
| `RedisReliableQueue<T>` | Giao ít nhất một lần với RPOPLPUSH + hoàn tác Ack. |
| `RedisDelayQueue<T>` | Giao trễ dựa trên Sorted Set. |
| `RedisStream<T>` | Stream có thứ tự với nhóm người tiêu dùng và XACK. |
| `MultipleConsumerGroupsQueue<T>` | Phát quảng bá tới nhiều nhóm người tiêu dùng. |
| `PubSub` + `RedisEventBus` | Publish/subscribe thời gian thực. |
| Khóa phân tán RedLock | Thuật toán Redlock đa phiên bản (đang triển khai). |

</details>

<details>
<summary><b>Cluster và tính sẵn sàng cao</b> (7)</summary>

| Chế độ | Đặc điểm chính |
| --- | --- |
| Standalone | Kết nối trực tiếp một phiên bản, tốn ít tài nguyên nhất. |
| Sao chép Master-Replica | Tách đọc/ghi và chuyển đổi dự phòng. |
| Sentinel | Phát hiện Sentinel với tự động chuyển master. |
| Native Cluster | Định tuyến slot CRC16 với chuyển hướng MOVED / ASK. |
| kvrocks | Tự thích ứng với engine lưu trữ kvrocks. |
| Garnet | Tự phát hiện Microsoft Garnet và suy giảm mềm dẻo khi thiếu tính năng. |
| Valkey | Nhận diện từ INFO của máy chủ. |

</details>

<details>
<summary><b>Tương thích giao thức và máy chủ</b> (7)</summary>

| Khả năng | Đặc điểm chính |
| --- | --- |
| RESP2 | Simple String, Error, Integer, Bulk String và Array được triển khai đầy đủ. |
| RESP3 | Map / Set / Double / Boolean / Null / Blob Error, thương lượng qua bắt tay HELLO (Redis 6.0+). |
| Redis 2.8 – 7.x | Các lệnh chính của mọi phiên bản, bao gồm COPY / GETDEL / GETEX / GEOSEARCH từ 6.2. |
| Xác thực ACL | Xác thực bằng tên người dùng và mật khẩu từ Redis 6.0. |
| Giao dịch | MULTI / EXEC / WATCH. |
| Script Lua | EVAL / EVALSHA. |
| Redis Functions | FCALL / FUNCTION (đã lên kế hoạch). |

</details>

<details>
<summary><b>Đám mây, bảo mật và khả năng quan sát</b> (8)</summary>

| Khả năng | Đặc điểm chính |
| --- | --- |
| Alibaba Cloud KVStore / Tair | Gói Standard, ACL, SSL và hướng dẫn chế độ proxy cùng các cấu trúc Tair (TairString / TairHash / TairZSet). |
| Tencent Cloud Redis | Dùng ID phiên bản làm tên người dùng (`instanceId:password`). |
| Huawei Cloud DCS | Khác biệt giữa gói chủ/dự phòng, SSL và cluster (không hỗ trợ SELECT ở chế độ cluster). |
| TLS/SSL | Phiên bản giao thức cấu hình được và TLS hai chiều với chứng chỉ máy khách. |
| Ghi log có cấu trúc | Log thành phần (`Log`) và log mức giao thức (`ClientLog`). |
| Bộ đếm hiệu năng | `PerfCounter` báo cáo ops/s, độ trễ và tỷ lệ lỗi. |
| Tracing APM | Span `ITracer` ở mọi nơi cùng `ActivitySource` (net8.0+) cho OpenTelemetry. |
| Bảo vệ chuỗi kết nối | `ProtectedKey` giải mã mật khẩu nhúng trong chuỗi kết nối. |

</details>

<details>
<summary><b>Nền tảng và tích hợp</b> (5)</summary>

| Khả năng | Đặc điểm chính |
| --- | --- |
| Đa framework đích | net45 / net461 / netstandard2.0 / netstandard2.1 / net8.0; gói mở rộng bao phủ netcoreapp3.1 → net11. |
| Đặt tên mạnh | Ký bằng `newlife.snk` để có thể biên dịch lại và thay thế assembly. |
| NativeAOT | Kiểm tra tĩnh `IsAotCompatible`, dự án `AotSmoke/` và ma trận CI đa RID. |
| Gói ASP.NET Core | `NewLife.Redis.Extensions` đăng ký `IDistributedCache` và `FullRedis` qua `AddRedisCaching`. |
| DataProtection | `PersistKeysToRedis` lưu khóa bảo vệ dữ liệu trong Redis. |

</details>

## Bản đồ hệ sinh thái

NewLife là một hệ sinh thái phân tầng gồm các dự án mã nguồn mở được đánh phiên bản độc lập. Bản đồ dưới đây được dùng nguyên văn ở mọi kho NewLife; mỗi dự án liên kết tới kho của nó và gói NuGet chính.

| Dự án | Chức năng | Lượt tải |
| --- | --- | --- |
| **Nền tảng** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Ghi log, cấu hình, cache, mạng, tuần tự hóa, lập lịch và tracing APM. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Middleware dữ liệu: bảng đơn ở quy mô hàng chục tỷ dòng, tự động phân mảnh, tách đọc-ghi, hơn 10 cơ sở dữ liệu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Thư viện mạng hiệu năng cao: 1,77 triệu pps / 14,5 Gbps trên một máy (TCP 1KB, 2026-10), 4 triệu kết nối TCP dài hạn. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Giao tiếp giao thức và khung RPC cho ứng dụng client/server và thiết bị IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Cài đặt ứng dụng .NET như daemon của hệ điều hành: dịch vụ Windows và systemd trên Linux. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Mẫu dự án `dotnet new` cho console, web, API, dịch vụ, dữ liệu và IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Dữ liệu & nhắn tin** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Client Redis với độ trễ micro giây, hàng triệu thao tác/giây và hàng đợi thông điệp tích hợp. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Client RocketMQ thuần managed cho Apache RocketMQ và Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Client và máy chủ MQTT, bao gồm kết nối Alibaba Cloud IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Cơ sở dữ liệu lai viết bằng C#: nhúng hoặc qua mạng, quan hệ, chuỗi thời gian, hàng đợi thông điệp và KV trong một. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Trình điều khiển MySql và lớp trợ giúp xây trên ngăn xếp dữ liệu NewLife. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Trình điều khiển TDengine ADO.NET thuần managed với truyền tải REST, WebSocket và RPC gốc, không phụ thuộc native. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Trình điều khiển Presto/Trino ADO.NET thuần C# không phụ thuộc bên thứ ba, tích hợp ORM XCode. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web & phân tán** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Khung nền tảng quản trị nhanh: phân quyền, SSO, máy chủ OAuth và khung CRUD. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Mẫu front-end tách rời cho Cube: backend WebAPI kèm Swagger cùng client React, Vue và Blazor. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Nền tảng dịch vụ phân tán: quản lý nút, APM, trung tâm cấu hình, đăng ký và trung tâm phát hành. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Nền tảng lập lịch tác vụ phân tán và dữ liệu thời gian thực với phân mảnh, thử lại và backfill. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI & thị giác** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Client thống nhất cho 46 nhà cung cấp LLM cùng ChatAI, ứng dụng chat web sẵn sàng chạy. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Nền tảng xử lý ảnh thuần managed: mô hình pixel, khế ước codec, vẽ và siêu dữ liệu không phụ thuộc native. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Thuật toán thị giác: OCR, mã vạch, phát hiện đối tượng và nhận diện khuôn mặt trên nền NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Học máy dạng bảng cho .NET: biến bảng cơ sở dữ liệu và trang tính Excel thành mô hình dự đoán và phân loại có thể triển khai. | — |
| **Công nghiệp & IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Thư viện chuẩn IoT định nghĩa khế ước giao thức và trừu tượng thiết bị. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Triển khai Modbus TCP/RTU/ASCII trên nền NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Giao thức PLC Siemens trên nền NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Giao thức PLC Omron trên nền NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Giao thức PLC Mitsubishi Melsec trên nền NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Trình điều khiển giao tiếp PLC Schneider xây trên Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Client OPC cho truy cập dữ liệu công nghiệp. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Ngăn xếp giao thức tự động hóa tòa nhà BACnet. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Giao thức diện rộng công suất thấp LoRaWAN cho kết nối IoT tầm xa. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Nền tảng IoT mã nguồn mở nhẹ với quản lý gateway và thiết bị. | — |
| **Telematics xe cộ** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Giao thức định vị xe JT/T 808: hơn 70 thân thông điệp, 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Giao thức nền tảng-nền tảng JT/T 809 cho cơ quan quản lý giao thông. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Video trên xe JT/T 1078: phân tích RTP, remux FLV/fMP4 và phát trực tiếp. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Thành phần miền** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Một gói cho Excel, Word, PPT, PDF và hơn 15 định dạng tài liệu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Âm thanh đa nền tảng: codec, I/O thiết bị, DSP, container và streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Codec video, định dạng container, xử lý khung hình và streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Giao diện thống nhất trên Baidu, AMap, Tencent và Tianditu với mã hóa địa lý và chuyển đổi tọa độ. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Định vị địa lý IPv4 với cơ sở dữ liệu ánh xạ bộ nhớ ngoại tuyến và API trực tuyến dự phòng. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Thư viện nhận diện ngày lễ và ngày làm bù của Trung Quốc với dữ liệu theo năm tích hợp và hỗ trợ lễ âm lịch, hoàn toàn ngoại tuyến. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Công cụ & sản phẩm** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Hộp công cụ nhà phát triển: mạng, cổng nối tiếp, mã hóa, regex, Modbus và MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Tiện ích mở rộng kiểm thử đơn vị: lớp cơ sở test, test hướng dữ liệu và trợ giúp tiêm phụ thuộc. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Hệ thống quản lý mã nguồn Git tự lưu trữ. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Tự động cài đặt .NET runtime phù hợp khi được khởi chạy từ host cũ hơn. | — |

> Huy hiệu hiển thị gói chính của mỗi dự án; các gói theme, tiện ích mở rộng và vệ tinh được liệt kê trên trang NuGet tương ứng. Hơn 30 gói không có trong danh sách này (FTP, tiện ích Office, trình điều khiển giao thức, v.v.) có tại [tổ chức NewLifeX](https://github.com/NewLifeX) và trên [newlifex.com](https://newlifex.com).

## Tài liệu

**NewLife.Redis** mang đến cho nhà phát triển .NET khả năng truy cập Redis trong toàn bộ vòng đời:

- **Giao thức đầy đủ**: Triển khai RESP2, bao phủ toàn bộ lệnh chính từ Redis 2.8 đến 7.x, hỗ trợ mọi cấu trúc dữ liệu: String / List / Hash / Set / Sorted Set / Stream / Geo / HyperLogLog.
- **Hàng đợi thông điệp**: Tích hợp sẵn hàng đợi đơn giản, **hàng đợi tin cậy (RPOPLPUSH + ngữ nghĩa Ack)**, hàng đợi trễ và hàng đợi Stream đa nhóm người tiêu dùng — dùng ngay, không cần tự xây lại.
- **Cluster & HA**: Hỗ trợ Standalone / Master-Replica / Sentinel / Native Cluster với chuyển đổi dự phòng tự động.
- **Bộ chuyển đổi nhà cung cấp đám mây**: Cấu hình và thích ứng chuyên biệt cho **Alibaba Cloud KVStore / Tencent Cloud Redis / Huawei Cloud DCS**, bao gồm chế độ proxy, xác thực ACL, mã hóa SSL, định dạng xác thực đặc biệt và các khác biệt khác.
- **Triển khai tương thích**: Tự phát hiện Microsoft Garnet, kvrocks và các máy chủ tương thích Redis khác, suy giảm mềm dẻo với phương án thay thế rõ ràng khi tính năng không được hỗ trợ.
- **Hỗ trợ framework rộng**: Một gói duy nhất bao phủ **.NET Framework 4.5 đến .NET 11+**, phù hợp với điều khiển công nghiệp, cơ quan nhà nước, IoT và các kịch bản hệ thống cũ khác.

### Hướng dẫn

- [Yêu cầu (中文)](Doc/需求文档.md): tầm nhìn, mục tiêu và yêu cầu chức năng
- [Kiến trúc (中文)](Doc/架构文档.md): phân tầng, thành phần và các quyết định thiết kế chính
- [Danh sách tính năng (中文)](Doc/功能清单.md): trạng thái triển khai, kiểm thử và chú thích của từng tính năng
- [Phân tích đối thủ (中文)](Doc/竞品分析.md): so sánh với các client Redis phổ biến
- [Tương thích Garnet (中文)](Doc/Garnet兼容性.md): phạm vi hỗ trợ và suy giảm mềm dẻo
- [Tương thích AOT (中文)](Doc/AOT兼容性分析.md): phạm vi NativeAOT và kết luận đã đo
- [Bản địa hóa (中文)](Doc/多语言本地化.md): mô hình thông điệp cho ngoại lệ và log
- [Tích hợp RedisSwitch (中文)](Doc/RedisSwitch项目说明.md): công cụ chuyển đổi Redis không gián đoạn
- [Phân tích phân bổ GC (中文)](Doc/dotMemory分析Redis的GC分配.md): đo lường bằng dotMemory
- [Trang web chính thức](https://newlifex.com/core/redis): trang thành phần và tài liệu trực tuyến

### Hỗ trợ giao thức và phiên bản

#### Hỗ trợ giao thức RESP

| Giao thức | Trạng thái | Mô tả |
|----------|--------|-------------|
| RESP2 | ✅ Hỗ trợ đầy đủ | Simple String / Error / Integer / Bulk String / Array |
| RESP3 | ✅ Hỗ trợ đầy đủ | Các kiểu Map / Set / Double / Boolean / Null / Blob Error, thương lượng qua bắt tay HELLO (Redis 6.0+) |

#### Hỗ trợ tính năng theo phiên bản Redis

| Phiên bản Redis | Tính năng chính | Trạng thái |
|---------------|--------------|--------|
| 2.8 | Lệnh cơ bản, SCAN, HyperLogLog, Pub/Sub | ✅ Hỗ trợ đầy đủ |
| 3.0 | Native Cluster, định tuyến phân mảnh CRC16 | ✅ Hỗ trợ đầy đủ |
| 3.2 | Dữ liệu không gian GEO | ✅ Hỗ trợ đầy đủ |
| 4.0 | UNLINK xóa bất đồng bộ, MODULE | 🔄 Hỗ trợ một phần |
| 5.0 | Cấu trúc dữ liệu Stream (đầy đủ XADD/XREAD/XGROUP/XACK) | ✅ Hỗ trợ đầy đủ |
| 6.0 | Kiểm soát truy cập ACL, TLS/SSL, LMOVE, RESET | ✅ Hỗ trợ đầy đủ |
| 6.2 | COPY, GETDEL, GETEX, GEOSEARCH | ✅ Hỗ trợ các lệnh chính |
| 7.0 | Functions (FCALL), LMPOP/ZMPOP, Pub/Sub phân mảnh | 🔄 Đã lên kế hoạch |
| 7.2 | SSUBSCRIBE / SPUBLISH | 🔄 Đã lên kế hoạch |

### Kiến trúc

```
┌─────────────────────────────────────────────────────────────────┐
│                     Application Layer                            │
│  ASP.NET Core / Console / WinForms / IoT / Worker Service        │
└──────────────────────────────┬──────────────────────────────────┘
                               │
┌──────────────────────────────▼──────────────────────────────────┐
│          Extension Integration (NewLife.Redis.Extensions)        │
│  IDistributedCache · IDataProtection · AddRedisCaching DI        │
└──────────────────────────────┬──────────────────────────────────┘
                               │
┌──────────────────────────────▼──────────────────────────────────┐
│                 Advanced Features (FullRedis)                    │
│  RedisList<T> · RedisHash<T> · RedisSet<T> · RedisSortedSet<T>  │
│  RedisStack<T> · RedisGeo · HyperLogLog · RedisRedLock         │
│  RedisQueue<T> · RedisReliableQueue<T> · RedisDelayQueue<T>      │
│  RedisStream<T> · PubSub · RedisEventBus                         │
│  RedisCluster · RedisSentinel · RedisReplication                 │
└──────────────────────────────┬──────────────────────────────────┘
                               │
┌──────────────────────────────▼──────────────────────────────────┐
│                  Core Client Layer (Redis)                       │
│  Connection Pool ObjectPool<RedisClient> (Min=10, Max=100,000)   │
│  Multi-Node Failover · Pipeline Mgmt · Encoder · Config Parsing  │
└──────────────────────────────┬──────────────────────────────────┘
                               │
┌──────────────────────────────▼──────────────────────────────────┐
│                  Protocol Layer (RedisClient)                    │
│  TCP/TLS Connection · RESP2 Codec · ArrayPool<byte> Buffers      │
└──────────────────────────────┬──────────────────────────────────┘
                               │ TCP/TLS
┌──────────────────────────────▼──────────────────────────────────┐
│  Redis Server / Garnet / kvrocks / Alibaba / Tencent / Huawei   │
└─────────────────────────────────────────────────────────────────┘
```

Mô tả các lớp chính:

| Lớp | Vai trò |
|-------|------|
| `Redis` | Client lõi: bể kết nối, chuyển đổi nhiều nút, pipeline, quản lý cấu hình |
| `FullRedis` | Client tăng cường: định tuyến cluster, tiền tố khóa, phương thức factory cho cấu trúc dữ liệu |
| `RedisClient` | Đơn vị giao thức RESP: kết nối TCP, mã hóa/giải mã lệnh (nội bộ, do bể quản lý) |
| `RedisList<T>` v.v. | Lớp bao cấu trúc dữ liệu generic với chiến lược mã hóa thống nhất |
| `RedisReliableQueue<T>` | Hàng đợi thông điệp tin cậy (RPOPLPUSH + xác nhận Ack) |
| `RedisStream<T>` | Hàng đợi Stream (Redis 5.0+, chế độ nhóm người tiêu dùng) |
| `IPacketEncoder` | Chiến lược mã hóa/giải mã có thể thay thế |

### Ví dụ sử dụng

Mọi ví dụ dưới đây chạy trên một phiên bản `FullRedis` đang hoạt động được tạo ở [Bắt đầu nhanh](#bắt-đầu-nhanh).

<details>
<summary><b>Thao tác cơ bản</b></summary>

```csharp
// Write / Read
rds.Set("k1", 123, expire: 600);
var v = rds.Get<Int32>("k1");

// Set only if key does not exist
var ok = rds.Add("k2", "init");

// Replace and return old value
var old = rds.Replace("k2", "new");

// Counters
rds.Increment("counter", 1);
rds.Decrement("counter", 2);

// Expiry management
rds.SetExpire("k1", TimeSpan.FromMinutes(10));
var ttl = rds.GetExpire("k1");

// Batch read/write
rds.SetAll(new Dictionary<String, Object> { ["a"] = 1, ["b"] = 2 }, expire: 300);
var dict = rds.GetAll<Int32>(["a", "b"]);

// Key prefix (FullRedis.Prefix)
var scoped = rds.GetPrefixed("myapp:");
scoped.Set("user", "Alice");  // Actual key is myapp:user
```

</details>

<details>
<summary><b>Cấu trúc dữ liệu</b></summary>

#### List

```csharp
var list = rds.GetList<String>("queue:demo");
list.Add("job1");
list.Add("job2");
var first = list[0];
var popped = list.RightPop();
```

#### Hash

```csharp
var hash = rds.GetDictionary<String>("user:1001");
hash["Name"] = "Alice";
hash["Email"] = "alice@example.com";
var name = hash["Name"];
var all = hash.GetAll();
```

#### Set / Sorted Set

```csharp
var set = rds.GetSet<String>("tags");
set.Add("redis");
set.Add("cache");
var contains = set.Contains("redis");

var zset = rds.GetSortedSet<String>("leaderboard");
zset.Add("Player1", 100.0);
zset.Add("Player2", 95.5);
var top3 = zset.GetByRank(0, 2);
```

#### Stack

```csharp
var stack = rds.GetStack<String>("undo:ops");
stack.Push("op1");
stack.Push("op2");
var last = stack.Pop();   // "op2"
```

#### Geo

```csharp
var geo = rds.GetGeo("locations");
geo.Add("Beijing",  116.4074, 39.9042);
geo.Add("Shanghai", 121.4737, 31.2304);
var dist = geo.GetDistance("Beijing", "Shanghai", "km");
var nearby = geo.Search("Beijing", 500, "km");
```

#### HyperLogLog

```csharp
var hll = rds.GetHyperLogLog("uv:today");
hll.Add("user1", "user2", "user3");
var count = hll.Count;  // Approximate cardinality
hll.Merge("uv:yesterday");
```

> Lưu ý: Phiên bản `Redis` cơ sở chỉ hỗ trợ thao tác KV. Hãy dùng `FullRedis` cho các collection nâng cao.

</details>

<details>
<summary><b>Pipeline và gộp tự động</b></summary>

Pipeline giúp giảm đáng kể số vòng mạng (RTT) và nâng cao thông lượng thao tác hàng loạt:

```csharp
// Explicit pipeline
rds.StartPipeline();
for (var i = 0; i < 1000; i++) rds.Set($"p:{i}", i);
var results = rds.StopPipeline(true);
```

**Chế độ tự động** (khuyến nghị cho môi trường sản xuất):

```csharp
rds.AutoPipeline = 100;    // Auto-commit when 100 write operations accumulate
rds.FullPipeline = true;   // Both reads and writes enter the pipeline (throughput-first scenarios)
```

</details>

<details>
<summary><b>Hàng đợi thông điệp</b></summary>

#### Hàng đợi đơn giản

```csharp
var queue = rds.GetQueue<OrderMsg>("orders");

// Producer
queue.Add(new OrderMsg { OrderId = "12345", Amount = 99.9m });

// Consumer (blocking wait; timeout=0 means block indefinitely)
var msg = queue.TakeOne(timeout: 30);
```

#### Hàng đợi tin cậy (ngữ nghĩa at-least-once)

```csharp
var queue = rds.GetReliableQueue<OrderMsg>("orders");

// Produce
queue.Add(new OrderMsg { OrderId = "12345" });

// Consume + Acknowledge
var msg = queue.TakeOne(timeout: 30);
if (msg != null)
{
    // Process the message...
    queue.Acknowledge(msg);   // Acknowledge consumption; removed from Ack queue
}
// If the process crashes without acknowledging, the message is automatically rolled back
// to the main queue after 60 seconds
```

#### Hàng đợi trễ

```csharp
var delay = rds.GetDelayQueue<OrderMsg>("orders:delay");

// Available for consumption after 60 seconds
delay.Add(new OrderMsg { OrderId = "12345" }, delay: 60);

// Consume (auto-waits for due messages)
var msg = delay.TakeOne(timeout: 5);
```

#### Hàng đợi Stream (Redis 5.0+, đa nhóm người tiêu dùng)

```csharp
var stream = rds.GetStream<LogEntry>("logs");
stream.Group = "processor-group";

// Produce
stream.Add(new LogEntry { Level = "INFO", Message = "Application started" });

// Consume (multiple instances compete within the same group)
var entry = stream.TakeOne(timeout: 15);
if (entry != null)
{
    // Process...
    stream.Acknowledge(entry.Id);
}
```

</details>

<details>
<summary><b>Publish / Subscribe</b></summary>

```csharp
var pubsub = rds.GetPubSub("events:user");

// Publish
pubsub.Publish("login:Alice");

// Subscribe (async loop)
var cts = new CancellationTokenSource();
await pubsub.SubscribeAsync((channel, message) =>
{
    Console.WriteLine($"[{channel}] {message}");
}, cts.Token);
```

</details>

<details>
<summary><b>Cluster và tính sẵn sàng cao</b></summary>

#### Tự động chuyển đổi nhiều địa chỉ

```csharp
// Comma-separated addresses; auto-failover on network errors;
// switches back to the primary node after 60 seconds
var rds = new FullRedis("10.0.0.1:6379,10.0.0.2:6379,10.0.0.3:6379", "pass", 0)
{
    ShieldingTime = 10,   // Shield unavailable nodes for 10 seconds (default)
    Retry = 3,            // Retry count (default)
};
```

#### Tự phát hiện chế độ Cluster

```csharp
// When AutoDetect=true, automatically detect the working mode via INFO
// ⚠️ For public cloud proxy mode, keep the default false to avoid obtaining internal node addresses
var rds = new FullRedis("sentinel-host:26379", "pass", 0)
{
    AutoDetect = true,    // Auto-detect Cluster / Sentinel / Replication
};
```

</details>

<details>
<summary><b>Bộ chuyển đổi nhà cung cấp đám mây</b></summary>

#### Alibaba Cloud KVStore / Tair

```csharp
// Standard edition (Redis 2.8/4.0/5.0/6.0/7.0)
var rds = new FullRedis("xxxxxx.redis.rds.aliyuncs.com:6379", "YourPassword", 0);

// Redis 6.0 ACL user authentication
var rds = new FullRedis("xxxxxx.redis.rds.aliyuncs.com:6379", "YourUser", "YourPassword", 0);

// SSL encrypted connection
var rds = new FullRedis("xxxxxx.redis.rds.aliyuncs.com:6380", "YourPassword", 0)
{
    SslProtocol = SslProtocols.Tls12,
};

// ⚠️ Public cloud proxy mode: Keep AutoDetect at its default false
// ⚠️ Cluster edition: Proxy handles shard routing; clients don't need to know the internal topology
```

#### Tencent Cloud Redis

```csharp
// Tencent Cloud standard/cluster edition: use instance ID as UserName (AUTH instanceId:password format)
var rds = new FullRedis("xxxxxx.redis.tencentcds.com:6379", "instanceId", "YourPassword", 0);

// Or via connection string
var rds = FullRedis.Create("server=xxxxxx.redis.tencentcds.com:6379;username=instanceId;password=YourPassword;db=0");
```

#### Huawei Cloud DCS

```csharp
// Master/Standby edition (standard AUTH)
var rds = new FullRedis("xxxxxx.dcs.myhuaweicloud.com:6379", "YourPassword", 0);

// SSL edition (use after downloading the PEM certificate)
var rds = new FullRedis("xxxxxx.dcs.myhuaweicloud.com:6380", "YourPassword", 0)
{
    SslProtocol = SslProtocols.Tls12,
    Certificate = new X509Certificate2("huawei-dcs.pem"),
};

// ⚠️ Cluster edition does not support SELECT; Db must be 0
// ⚠️ AutoDetect = false (default) to avoid internal node address issues
```

**Lưu ý chung cho nhà cung cấp đám mây:**
- Chế độ proxy trên đám mây công cộng: giữ `AutoDetect = false` (mặc định) để tránh tự phát hiện các nút nội bộ
- Hạn mức kết nối: mỗi nhà cung cấp và kích thước phiên bản đều có giới hạn kết nối; đặt tham số `Max` của bể cho phù hợp
- TCP keepalive: Huawei Cloud mặc định timeout nhàn rỗi TCP 300 giây; đặt `Timeout` thấp hơn giá trị đó và định kỳ gửi PING

</details>

<details>
<summary><b>Tuần tự hóa và bộ mã hóa</b></summary>

Bộ mã hóa mặc định: `RedisJsonEncoder` (JSON host tích hợp), dùng ngay không cần cấu hình.

```csharp
// Inspect current JSON configuration
var jsonHost = RedisJsonEncoder.GetJsonHost();

// Switch to a custom encoder (e.g., MessagePack)
rds.Encoder = new MyMessagePackEncoder();
```

Các kiểu nguyên thủy (`String` / `Int32` / `Int64` / `Double` / `Boolean`) được tuần tự hóa trực tiếp, không qua JSON để đạt hiệu năng tối đa.

</details>

<details>
<summary><b>Bảo mật và xác thực</b></summary>

```csharp
// Redis 6.0+ ACL authentication
var rds = new FullRedis("host:6379", "username", "password", 0);

// TLS encryption (specify protocol version)
rds.SslProtocol = SslProtocols.Tls12;

// Certificate verification (mutual mTLS)
rds.Certificate = new X509Certificate2("client.pem", "certPassword");

// Connection string password encryption (ProtectedKey mechanism)
// Configure ProtectedKey.Instance.Secret; passwords in connection strings are auto-decrypted
```

</details>

<details>
<summary><b>Khả năng quan sát</b></summary>

```csharp
// Structured logging
rds.Log       = XTrace.Log;      // Component-level logs (connection changes, cluster changes, retries)
rds.ClientLog = XTrace.Log;      // Protocol-level logs (every command; enable only when debugging)

// Performance counters
rds.Counter = new PerfCounter();
var stats = rds.Counter.GetAll();   // Get ops/s, latency, error rate

// APM distributed tracing (compatible with NewLife.Stardust / OpenTelemetry)
rds.Tracer = DefaultTracer.Instance;
// All Execute / queue produce-consume operations are automatically instrumented, with key as tag

// OpenTelemetry native tracing (net8.0+): subscribe to the built-in ActivitySource
// builder.Services.AddOpenTelemetry().WithTracing(t => t.AddSource(Redis.ActivitySourceName));
```

</details>

<details>
<summary><b>Gói mở rộng</b></summary>

`NewLife.Redis.Extensions` cung cấp tích hợp sâu với ASP.NET Core:

```bash
dotnet add package NewLife.Redis.Extensions
```

```csharp
// Program.cs
builder.Services.AddRedisCaching(options =>
{
    options.Server   = "127.0.0.1:6379";
    options.Password = "pass";
    options.Db       = 0;
    options.Prefix   = "myapp:";
});

// Automatically registers IDistributedCache + FullRedis as singletons

// Persist data protection keys to Redis
builder.Services.AddDataProtection()
    .PersistKeysToRedis(redis, "DataProtection-Keys");
```

</details>

<details>
<summary><b>Tương thích Garnet</b></summary>

NewLife.Redis hỗ trợ đầy đủ máy chủ tương thích Redis hiệu năng cao [Garnet](https://github.com/microsoft/garnet) của Microsoft, với tự động phát hiện và suy giảm mềm dẻo.

```csharp
var redis = new FullRedis("127.0.0.1:7000", null, 0);

// Auto-detect server type
if (redis.IsGarnet)
    Console.WriteLine("Connected to Garnet server");

Console.WriteLine($"Server type: {redis.ServerType}");  // Redis / Garnet / Unknown
Console.WriteLine($"Server version: {redis.Version}");
```

| Tính năng | Trạng thái hỗ trợ Garnet |
|---------|----------------------|
| String / List / Hash / Set / Sorted Set | ✅ Hỗ trợ đầy đủ |
| HyperLogLog / Geo | ✅ Hỗ trợ đầy đủ |
| Pub/Sub / Giao dịch / Script Lua | ✅ Hỗ trợ đầy đủ |
| Pipeline | ✅ Hỗ trợ đầy đủ |
| `RedisQueue<T>` / `RedisDelayQueue<T>` | ✅ Hỗ trợ đầy đủ |
| `RedisReliableQueue<T>` | ✅ Hỗ trợ đầy đủ |
| `RedisStream<T>` | ❌ Garnet chưa hỗ trợ Stream; tự động ném `NotSupportedException` kèm phương án thay thế gợi ý |

Xem: [Tài liệu tương thích Garnet (中文)](Doc/Garnet兼容性.md)

</details>

### Tham khảo

<details>
<summary><b>Trạng thái hoàn thiện tính năng</b></summary>

> Chú thích: ✅ Hoàn thành | 🔄 Đã lên kế hoạch | ❌ Không có kế hoạch

#### Cấu trúc dữ liệu

| Cấu trúc | Trạng thái | Mô tả |
|-----------|--------|-------------|
| String KV + hàng loạt | ✅ | MGET/MSET/INCR/APPEND/GETRANGE, v.v. |
| List | ✅ | LPUSH/RPOP/LRANGE/LMOVE, v.v. |
| Hash | ✅ | HGET/HSET/HMGET/HSCAN, v.v. |
| Set | ✅ | SADD/SMEMBERS/SUNION/SDIFF, v.v. |
| Sorted Set | ✅ | ZADD/ZRANGE/ZPOPMIN/ZSCAN, v.v. |
| Stream | ✅ | Đầy đủ XADD/XREAD/XGROUP/XACK |
| Geo | ✅ | GEOADD/GEODIST/GEOSEARCH, v.v. |
| HyperLogLog | ✅ | PFADD/PFCOUNT/PFMERGE |
| Bitmap / Bitfield | 🔄 | SETBIT/BITCOUNT/BITFIELD |

#### Hàng đợi thông điệp

| Loại hàng đợi | Trạng thái | Ngữ nghĩa giao |
|------------|--------|-------------------|
| `RedisQueue<T>` | ✅ | Tối đa một lần |
| `RedisReliableQueue<T>` | ✅ | Ít nhất một lần (RPOPLPUSH + Ack) |
| `RedisDelayQueue<T>` | ✅ | Giao trễ (Sorted Set) |
| `RedisStream<T>` | ✅ | Có thứ tự + nhóm người tiêu dùng + XACK |
| `MultipleConsumerGroupsQueue<T>` | ✅ | Phát tới nhiều nhóm người tiêu dùng |
| `PubSub` + `RedisEventBus` | ✅ | Đẩy thời gian thực |
| Khóa phân tán RedLock | 🔄 | Thuật toán Redlock đa phiên bản |

#### Hỗ trợ cluster

| Chế độ | Trạng thái |
|------|--------|
| Standalone | ✅ |
| Sao chép Master-Replica | ✅ |
| Sentinel | ✅ |
| Native Cluster | ✅ |
| Tự thích ứng kvrocks | ✅ |
| Tự phát hiện Garnet | ✅ |
| Tự phát hiện Valkey | ✅ |

#### Giao thức & tính năng nâng cao

| Tính năng | Trạng thái |
|---------|--------|
| Hỗ trợ đầy đủ RESP2 | ✅ |
| RESP3 | ✅ |
| SSL/TLS | ✅ |
| Xác thực ACL | ✅ |
| Giao dịch MULTI/EXEC/WATCH | ✅ |
| Script Lua EVAL/EVALSHA | ✅ |
| Redis Functions | 🔄 Đã lên kế hoạch |
| Pipeline (tường minh + tự động) | ✅ |
| Đăng ký theo mẫu PSUBSCRIBE | 🔄 |
| Xóa bất đồng bộ UNLINK | 🔄 |

</details>

<details>
<summary><b>Điểm chuẩn hiệu năng</b></summary>

Benchmark tích hợp trong mã nguồn (`Samples/Benchmark`), kết quả điển hình (40 bộ xử lý logic, Redis 7.0 cục bộ):

```
Write 400,000 items | 4 threads  | ~576,368 ops/s
Read  800,000 items | 8 threads  | ~647,249 ops/s
Delete 800,000 items | 8 threads | ~1,011,378 ops/s
Batch Write (pipeline) | 4 threads | ~1,800,000 ops/s
```

Kích hoạt benchmark thủ công:

```csharp
rds.Bench(rand: true, batch: 100);  // Random keys + batch optimization
```

> Hiệu năng thực tế phụ thuộc vào RTT mạng / kích thước giá trị / độ phức tạp tuần tự hóa. Khuyến nghị giữ từng giá trị trong khoảng 1–1,4KB.

</details>

<details>
<summary><b>Thực tiễn tốt nhất</b></summary>

- **Tái sử dụng singleton**: `FullRedis` có bể kết nối nội bộ; rất khuyến nghị dùng một phiên bản duy nhất trong toàn bộ vòng đời ứng dụng — không `new` mỗi lần
- **Thiết kế khóa**: Dùng `:` làm dấu phân cấp, ví dụ `user:1001:profile`; dùng `Prefix` để cách ly namespace trong môi trường sản xuất
- **Ưu tiên hàng loạt**: Ưu tiên `GetAll/SetAll` thay vì lặp thao tác từng khóa; dùng `AutoPipeline` để tự động gộp thao tác ghi
- **Kích thước giá trị**: Giữ giá trị trong khoảng 1–2KB; tách đối tượng lớn / nén / dùng Hash để lưu theo trường
- **Tiêu thụ tin cậy**: Dùng `RedisReliableQueue<T>` trong môi trường sản xuất thay vì List đơn giản để tránh mất thông điệp
- **Nhà cung cấp đám mây**: Giữ `AutoDetect = false` trên đám mây công cộng để tránh vấn đề địa chỉ nút nội bộ
- **Giám sát**: Bật thống kê `Counter` trong môi trường sản xuất; chỉ bật `ClientLog` khi gỡ lỗi để tránh chi phí ghi log trên đường nóng
- **SSL**: Bật truyền tải mã hóa TLS trên đám mây công cộng và môi trường sản xuất

</details>

<details>
<summary><b>FAQ</b></summary>

**Q: Có hỗ trợ phân mảnh Redis Cluster không?**
A: Có. `FullRedis` tự phát hiện chế độ Cluster với `AutoDetect=true`. Định tuyến CRC16 và chuyển hướng MOVED/ASK đều đã được triển khai. Với chế độ proxy trên đám mây công cộng, hãy giữ mặc định `AutoDetect=false`.

**Q: So với StackExchange.Redis thì thế nào?**
A: NewLife.Redis dùng mô hình bể kết nối (thay vì multiplexing của StackExchange) cho hành vi kết nối trực quan hơn. Các lớp bao hàng đợi thông điệp tích hợp (hàng đợi tin cậy / hàng đợi trễ) là điểm khác biệt chính. Nó cũng hỗ trợ .NET Framework 4.5. Xem [Phân tích đối thủ (中文)](Doc/竞品分析.md).

**Q: Làm thế nào xử lý truy vấn chậm do giá trị lớn?**
A: Tách cấu trúc dữ liệu (ví dụ Hash theo từng trường) + đọc/ghi hàng loạt + bộ mã hóa nhị phân + kiểm soát `MaxMessageSize` (giới hạn mặc định 1MB).

**Q: Nếu bể kết nối cạn thì sao?**
A: Mặc định tối đa 100.000 kết nối; khối lượng công việc bình thường sẽ không cạn. Bể cấu hình được qua `Redis.PoolConfig` (`RedisPoolConfig`): số kết nối nhàn rỗi tối thiểu / dung lượng tối đa / thời gian dọn kết nối nhàn rỗi / thời gian sống tối đa / thời gian chờ mượn kết nối. Các kết nối nhàn rỗi vượt quá `IdleTime` sẽ được kiểm tra PING chủ động khi được mượn; với kịch bản chuyển chủ-tớ hoặc cập nhật proxy luân phiên, hạ `MaxLifetime` để thu hồi kết nối nhanh hơn. Nếu thấy timeout chờ, hãy kiểm tra rò rỉ kết nối (thiếu `Dispose`) hoặc thao tác giữ kết nối quá lâu.

**Q: Vì sao kết nối thất bại trên Alibaba Cloud / Tencent Cloud?**
A: Kiểm tra: ① `AutoDetect` có được đặt `false` (mặc định đúng) không? ② Định dạng xác thực có đúng không (Tencent Cloud yêu cầu `username=instanceId`)? ③ Nhóm bảo mật mạng / danh sách trắng có cho phép IP máy khách không? ④ Gói cluster có cấm dùng SELECT để chuyển cơ sở dữ liệu không?

**Q: Garnet có hỗ trợ đầy đủ tính năng không?**
A: Thao tác cơ bản, List/Hash/Set/ZSet/HLL/Geo và hàng đợi đều được hỗ trợ. Stream chưa được hỗ trợ và sẽ tự động ném `NotSupportedException` kèm gợi ý dùng `RedisQueue<T>` thay thế.

</details>

<details>
<summary><b>Lộ trình</b></summary>

- [x] ~~Hỗ trợ giao thức RESP3~~ (Hoàn thành)
- [ ] Redis Functions (FCALL/FUNCTION, thay thế script Lua)
- [ ] LMPOP / ZMPOP (pop hàng loạt từ Redis 7.0)
- [ ] Khóa phân tán RedLock đa phiên bản
- [ ] Thao tác Bitmap / Bitfield
- [ ] Triển khai đầy đủ đăng ký theo mẫu PSUBSCRIBE
- [ ] Xóa bất đồng bộ UNLINK
- [ ] Bộ chuyển đổi xuất chỉ số Prometheus
- [x] Tiện ích mở rộng Alibaba Cloud Tair (hỗ trợ TairString / TairHash / TairZSet)
- [ ] Bộ chuyển đổi ánh xạ địa chỉ nút cho gói cluster Huawei Cloud DCS
- [x] ~~Pub/Sub~~ (Hoàn thành)
- [x] ~~RedisStream đa nhóm người tiêu dùng~~ (Hoàn thành)
- [x] ~~Phát hiện loại máy chủ Garnet~~ (Hoàn thành)

Phản hồi và yêu cầu tính năng luôn được hoan nghênh qua Issue / PR.

</details>

<details>
<summary><b>So sánh đối thủ</b></summary>

| Khả năng | NewLife.Redis | StackExchange.Redis | FreeRedis | Ghi chú |
|------------|--------------|---------------------|-----------|-------|
| .NET Framework 4.5 | ✅ | ❌ (4.6.1+) | ❌ | Quan trọng với hệ thống cũ trong công nghiệp/chính phủ |
| Mô hình kết nối | Bể kết nối | Multiplexing | Bể kết nối | Mỗi mô hình có trường hợp sử dụng riêng |
| Độ phủ lệnh | ~98% | ~95% | ~98% | Toàn bộ lệnh đã tài liệu hóa trừ những lệnh không có kế hoạch |
| Lớp bao hàng đợi thông điệp tích hợp | ✅ Đầy đủ | ❌ | 🔄 Một phần | Hàng đợi tin cậy/trễ độc đáo |
| Tuần tự hóa tích hợp | ✅ | ❌ Thủ công | ❌ Thủ công | Giảm mã lặp |
| Bộ chuyển đổi chuyên biệt cho nhà cung cấp đám mây | ✅ (Alibaba/Tencent/Huawei) | Chung chung | Chung chung | Tài liệu riêng |
| Bộ chuyển đổi Garnet tường minh | ✅ | ❌ | ❌ | Phát hiện loại + suy giảm mềm dẻo |
| Bộ chuyển đổi kvrocks | ✅ | ❌ | ❌ | Tự phát hiện |
| Tự phát hiện Valkey | ✅ | ❌ | ❌ | INFO `server=valkey` / `valkey_version` |
| Tracing APM | ITracer + ActivitySource (net8.0+) | ActivitySource | ❌ | Tích hợp OpenTelemetry gốc |
| RESP3 | ✅ | ✅ | ✅ | Đã xác minh qua bộ kiểm thử RESP3 |

Xem [Tài liệu phân tích đối thủ (中文)](Doc/竞品分析.md) để biết chi tiết.

</details>

### Ghi chú phát hành

- [ChangeLog.md](ChangeLog.md): lịch sử phiên bản (tiếng Trung)
- [ChangeLog.en.md](ChangeLog.en.md): lịch sử phiên bản (tiếng Anh)

## Đóng góp

### Biên dịch và kiểm thử

```bash
dotnet build NewLife.Redis/NewLife.Redis.csproj -c Release
dotnet test XUnitTest -c Release
```

- Kiểm thử tích hợp cần Redis đang chạy: đặt `REDIS_CONNECTION` hoặc khởi chạy một instance trên `127.0.0.1:6379`; nếu không, các bài kiểm thử được đánh dấu `[RedisFact]` / `[RedisTopologyFact]` sẽ tự động bị bỏ qua.
- Smoke NativeAOT: `AotSmoke/`, CI trong `.github/workflows/aot.yml`.
- Benchmark: `Samples/Benchmark`.

### Cấu trúc kho mã

| Thư mục | Mô tả |
| --- | --- |
| `NewLife.Redis/` | Mã nguồn client: bể kết nối, bộ mã hóa RESP, cấu trúc dữ liệu và hàng đợi |
| `NewLife.Redis.Extensions/` | Tích hợp ASP.NET Core: `IDistributedCache`, DI và bảo vệ dữ liệu |
| `NewLife.Extensions.Caching.Redis/` | Gói tương thích cho extension cache cũ |
| `XUnitTest/` | Bộ kiểm thử xUnit (net11.0) |
| `AotSmoke/` | Dự án smoke NativeAOT |
| `Samples/` | Mẫu Benchmark, WebDemo, QueueDemo, RedisSwitch và smoke di động |
| `Doc/` | Yêu cầu, kiến trúc, danh sách tính năng và tài liệu chuyên đề |

### Phát hành

Đẩy một tag có tiền tố `v` (ví dụ `v7.0.2026.1024`) để kích hoạt `.github/workflows/publish.yml`. Quy trình sẽ đóng gói `NewLife.Redis` và `NewLife.Redis.Extensions`, phát hành lên NuGet.org và GitHub Packages, đồng thời tạo GitHub Release với ghi chú lấy từ phần tương ứng trong `ChangeLog.md`; chạy thủ công chỉ phát hành gói.

### Phản hồi

1. Trước khi gửi, hãy chắc chắn `dotnet build` và các kiểm thử liên quan đều qua, đồng thời tuân theo phong cách mã và quy ước commit của kho
2. PR: Giữ thay đổi tối thiểu, bổ sung chú thích cần thiết và mô tả kiểm thử
3. Issue: Cung cấp phiên bản, môi trường chạy và kịch bản tái hiện tối thiểu

Cộng đồng: nhóm QQ 1600800 / 1600838; GitHub Discussions / Issues.

## Nhóm

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Thành lập năm 2002, nhóm NewLife đã dành hơn hai thập kỷ cho hệ sinh thái .NET và IoT, duy trì gần 100 dự án mã nguồn mở (44 dự án là nòng cốt của bản đồ này) và cung cấp giải pháp phần cứng, phần mềm tích hợp cho các ngành điện lực, logistics, y tế, điều khiển công nghiệp và internet. Chúng tôi theo đuổi phương châm “học vấn không phân thứ bậc — tinh thông ắt được tôn trọng”.

Các thành phần mã nguồn mở đã được tải <!--nuget-total:start-->6.48M<!--nuget-total:end--> lần từ NuGet (toàn hệ sinh thái, tính đến 2026-10).

Website: https://newlifex.com · Tổ chức mã nguồn mở: https://github.com/NewLifeX

<details>
<summary>Tài khoản WeChat chính thức: 智能大石头 (quét mã để theo dõi)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Giấy phép

Giấy phép MIT. Tự do sử dụng thương mại / chỉnh sửa / phân phối lại (không cần thêm ủy quyền). Chỉ cần giữ nguyên thông báo bản quyền.

> Nếu tài liệu này chưa bao phủ trường hợp của bạn, hãy gửi Issue — cùng nhau cải thiện tài liệu!
