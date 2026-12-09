# NewLife.Redis — คอมโพเนนต์ไคลเอนต์ Redis ประสิทธิภาพสูง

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

`NewLife.Redis` เป็นคอมโพเนนต์ไคลเอนต์ Redis สำหรับ .NET ที่ **ประสิทธิภาพสูง / ปริมาณงานสูง / เชื่อมต่อง่าย** สร้างโดยทีม NewLife ตั้งแต่ปี 2017 ทำงานเสถียรบนแพลตฟอร์มโปรดักชันหลายแห่งที่จัดการข้อมูลระดับพันล้านเรกคอร์ดและการทำงานพร้อมกันสูง โดยประมวลผลคำสั่ง **กว่า 80 พันล้านครั้ง** ต่อวัน

> 📖 เอกสารฉบับเต็ม: [ข้อกำหนด (中文)](Doc/需求文档.md) | [สถาปัตยกรรม (中文)](Doc/架构文档.md) | [รายการฟีเจอร์ (中文)](Doc/功能清单.md) | [การวิเคราะห์คู่แข่ง (中文)](Doc/竞品分析.md) | [ความเข้ากันได้กับ Garnet (中文)](Doc/Garnet兼容性.md) | [ความเข้ากันได้กับ AOT (中文)](Doc/AOT兼容性分析.md)

> ⚠️ คำแปลนี้อาจล้าสมัย ฉบับที่ถือเป็นทางการคือ [README ภาษาอังกฤษ](README.md)

**สารบัญ**: [เริ่มต้นอย่างรวดเร็ว](#เริ่มต้นอย่างรวดเร็ว) · [คุณสมบัติหลัก](#คุณสมบัติหลัก) · [แผนผังระบบนิเวศ](#แผนผังระบบนิเวศ) · [เอกสาร](#เอกสาร) · [การมีส่วนร่วม](#การมีส่วนร่วม) · [ทีมงาน](#ทีมงาน) · [สัญญาอนุญาต](#สัญญาอนุญาต)

## เริ่มต้นอย่างรวดเร็ว

### การติดตั้ง

```bash
# Stable release
dotnet add package NewLife.Redis
# ASP.NET Core extensions
dotnet add package NewLife.Redis.Extensions
# Development release (includes prereleases)
dotnet add package NewLife.Redis --prerelease
```

### การใช้งานพื้นฐาน

**แนะนำ: ใช้เป็น singleton, thread-safe และใช้ซ้ำตลอดอายุการทำงานของแอปพลิเคชัน:**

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

**โหมดสตริงการเชื่อมต่อ (แนะนำสำหรับศูนย์การกำหนดค่า):**

```csharp
var rds = FullRedis.Create("server=127.0.0.1:6379;password=pass;db=0;timeout=3000");
```

### การรองรับแพลตฟอร์ม

| รายการ | ความครอบคลุม |
| --- | --- |
| เฟรมเวิร์กเป้าหมาย | แพ็กเกจเดียว: net45, net461, netstandard2.0, netstandard2.1, net8.0; แพ็กเกจส่วนขยายเพิ่ม netcoreapp3.1 → net11 |
| ระบบปฏิบัติการและสถาปัตยกรรม | Windows, Linux, macOS, Android, iOS; x64, arm64, loongarch64, riscv64, s390x |
| NativeAOT | `net8.0` มาพร้อมการตรวจสอบ `IsAotCompatible`; `AotSmoke/` และเมทริกซ์ smoke บน CI ครอบคลุม win-x64 / linux-x64 / linux-arm64 / linux-la64 (LA64 ผ่าน QEMU) โดย win-arm64, macOS และ RID แบบ musl คอมไพล์แบบเนทีฟ linux-x64 และ win-x64 เป็นเกตที่บล็อกการผ่าน ส่วนรายการอื่นอยู่ระหว่างเฝ้าติดตาม หมายเหตุ: JIT ใช้ System.Text.Json และ NativeAOT ใช้ FastJson ข้อความ JSON ของออบเจ็กต์ที่ซับซ้อนจึงอาจแตกต่างกัน — ดู [ความเข้ากันได้กับ AOT](Doc/AOT兼容性分析.md) |

## คุณสมบัติหลัก

<details>
<summary><b>แกนหลัก</b> (7)</summary>

| ฟีเจอร์ | คุณลักษณะสำคัญ |
| --- | --- |
| ผ่านการพิสูจน์ในระดับใหญ่ | อินสแตนซ์ Redis กว่า 200 ตัวในโปรดักชัน โดยมียอดสูงสุดต่อวันเกิน 100 ล้านครั้งสำหรับการเขียนออบเจ็กต์ธุรกิจ และการเรียกคำสั่งกว่า 80 พันล้านครั้ง |
| ความหน่วงต่ำ | การไป-กลับของ Get/Set หนึ่งครั้งใช้เวลา 200–600µs รวมเวลาเครือข่าย |
| ปริมาณงานสูง | พูลการเชื่อมต่อในตัว (สูงสุด 100,000 รายการพร้อมกัน) พร้อมตัวแยกวิเคราะห์ RESP แบบซิงโครนัสและการรวม pipeline อัตโนมัติแบบเลือกได้ |
| ลองใหม่และสลับเมื่อขัดข้องหลายที่อยู่ | รายการโหนดคั่นด้วยจุลภาค สลับเมื่อขัดข้องอย่างรวดเร็วเมื่อเกิดข้อผิดพลาดเครือข่าย และมีหน้าต่างกักกัน 10 วินาทีตามค่าเริ่มต้น |
| เอนโคดเดอร์แบบเสียบได้ | ค่าเริ่มต้นเป็น JSON (`RedisJsonEncoder`) ขยายไปสู่การทำให้เป็นอนุกรมแบบไบนารีได้ผ่าน `IPacketEncoder` |
| การติดตาม APM | การติดตามแบบกระจายด้วย `ITracer` พร้อมตัวนับประสิทธิภาพ `PerfCounter` |
| ไม่มีดีเพนเดนซีหนัก | ใช้เฉพาะระบบนิเวศ NewLife (การบันทึก, การกำหนดค่า, การทำให้เป็นอนุกรม, ความปลอดภัย) บนพื้นฐาน BCL |

</details>

<details>
<summary><b>โครงสร้างข้อมูล</b> (10)</summary>

| โครงสร้าง | คุณลักษณะสำคัญ |
| --- | --- |
| String KV + แบบกลุ่ม | MGET / MSET / INCR / APPEND / GETRANGE และอื่น ๆ |
| List | LPUSH / RPOP / LRANGE / LMOVE |
| Hash | HGET / HSET / HMGET / HSCAN |
| Set | SADD / SMEMBERS / SUNION / SDIFF |
| Sorted Set | ZADD / ZRANGE / ZPOPMIN / ZSCAN |
| Stack | ตัวห่อแบบ LIFO บนพื้นฐาน List |
| Stream | XADD / XREAD / XGROUP / XACK ครบถ้วน |
| Geo | GEOADD / GEODIST / GEOSEARCH |
| HyperLogLog | PFADD / PFCOUNT / PFMERGE |
| Bitmap / Bitfield | SETBIT / BITCOUNT / BITFIELD (วางแผนไว้) |

</details>

<details>
<summary><b>คิวข้อความและ Pub/Sub</b> (7)</summary>

| ชนิด | คุณลักษณะสำคัญ |
| --- | --- |
| `RedisQueue<T>` | คิวแบบง่ายที่มีการส่งแบบ at-most-once |
| `RedisReliableQueue<T>` | การส่งแบบ at-least-once ด้วย RPOPLPUSH + การย้อนกลับเมื่อไม่ Ack |
| `RedisDelayQueue<T>` | การส่งแบบหน่วงเวลาบนพื้นฐาน Sorted Set |
| `RedisStream<T>` | สตรีมแบบมีลำดับพร้อม consumer group และ XACK |
| `MultipleConsumerGroupsQueue<T>` | กระจายไปยังหลาย consumer group |
| `PubSub` + `RedisEventBus` | เผยแพร่/สมัครรับแบบเรียลไทม์ |
| ล็อกแบบกระจาย RedLock | อัลกอริทึม Redlock หลายอินสแตนซ์ (อยู่ระหว่างดำเนินการ) |

</details>

<details>
<summary><b>คลัสเตอร์และความพร้อมใช้งานสูง</b> (7)</summary>

| โหมด | คุณลักษณะสำคัญ |
| --- | --- |
| Standalone | เชื่อมต่ออินสแตนซ์เดียวโดยตรง ใช้ทรัพยากรน้อยที่สุด |
| การจำลองแบบ Master-Replica | แยกการอ่าน/เขียนและสลับเมื่อขัดข้อง |
| Sentinel | ค้นหา Sentinel พร้อมสลับ master อัตโนมัติ |
| Native Cluster | การกำหนดเส้นทาง slot ด้วย CRC16 พร้อมการเปลี่ยนเส้นทาง MOVED / ASK |
| kvrocks | ปรับให้เข้ากับเอนจินสตอเรจ kvrocks โดยอัตโนมัติ |
| Garnet | ตรวจจับ Microsoft Garnet อัตโนมัติ และลดความสามารถอย่างนุ่มนวลเมื่อฟีเจอร์ไม่พร้อม |
| Valkey | ตรวจพบจาก INFO ของเซิร์ฟเวอร์ |

</details>

<details>
<summary><b>ความเข้ากันได้ของโปรโตคอลและเซิร์ฟเวอร์</b> (7)</summary>

| ความสามารถ | คุณลักษณะสำคัญ |
| --- | --- |
| RESP2 | อิมพลีเมนต์ simple string, error, integer, bulk string และ array ครบถ้วน |
| RESP3 | Map / Set / Double / Boolean / Null / Blob Error เจรจาผ่านแฮนด์เชก HELLO (Redis 6.0+) |
| Redis 2.8 – 7.x | คำสั่งหลักของทุกเวอร์ชัน รวมถึง COPY / GETDEL / GETEX / GEOSEARCH ตั้งแต่ 6.2 |
| การยืนยันตัวตน ACL | การยืนยันตัวตนด้วยชื่อผู้ใช้และรหัสผ่านของ Redis 6.0+ |
| ธุรกรรม | MULTI / EXEC / WATCH |
| สคริปต์ Lua | EVAL / EVALSHA |
| Redis Functions | FCALL / FUNCTION (วางแผนไว้) |

</details>

<details>
<summary><b>คลาวด์ ความปลอดภัย และการสังเกตการณ์</b> (8)</summary>

| ความสามารถ | คุณลักษณะสำคัญ |
| --- | --- |
| Alibaba Cloud KVStore / Tair | รุ่นมาตรฐาน, ACL, SSL และคำแนะนำโหมดพร็อกซี พร้อมโครงสร้าง Tair (TairString / TairHash / TairZSet) |
| Tencent Cloud Redis | ใช้ ID อินสแตนซ์เป็นชื่อผู้ใช้ (`instanceId:password`) |
| Huawei Cloud DCS | ความแตกต่างของรุ่น master/standby, SSL และคลัสเตอร์ (ไม่มี SELECT ในโหมดคลัสเตอร์) |
| TLS/SSL | กำหนดเวอร์ชันโปรโตคอลได้ และ mutual TLS ด้วยใบรับรองไคลเอนต์ |
| การบันทึกแบบมีโครงสร้าง | บันทึกระดับคอมโพเนนต์ (`Log`) และบันทึกระดับโปรโตคอล (`ClientLog`) |
| ตัวนับประสิทธิภาพ | `PerfCounter` รายงาน ops/s, ความหน่วง และอัตราข้อผิดพลาด |
| การติดตาม APM | span ของ `ITracer` ทุกจุด พร้อม `ActivitySource` (net8.0+) สำหรับ OpenTelemetry |
| การปกป้องสตริงการเชื่อมต่อ | `ProtectedKey` ถอดรหัสผ่านที่ฝังอยู่ในสตริงการเชื่อมต่อ |

</details>

<details>
<summary><b>แพลตฟอร์มและการผสานรวม</b> (5)</summary>

| ความสามารถ | คุณลักษณะสำคัญ |
| --- | --- |
| หลายเฟรมเวิร์กเป้าหมาย | net45 / net461 / netstandard2.0 / netstandard2.1 / net8.0; แพ็กเกจส่วนขยายครอบคลุม netcoreapp3.1 → net11 |
| ชื่อแข็ง (strong naming) | ลงชื่อด้วย `newlife.snk` เพื่อให้บิลด์และแทนที่แอสเซมบลีได้ |
| NativeAOT | การตรวจสอบแบบสแตติก `IsAotCompatible`, โปรเจกต์ `AotSmoke/` และเมทริกซ์ CI หลาย RID |
| แพ็กเกจ ASP.NET Core | `NewLife.Redis.Extensions` ลงทะเบียน `IDistributedCache` และ `FullRedis` ผ่าน `AddRedisCaching` |
| DataProtection | `PersistKeysToRedis` เก็บคีย์ป้องกันข้อมูลไว้ใน Redis |

</details>

## แผนผังระบบนิเวศ

NewLife คือระบบนิเวศแบบหลายชั้นของโปรเจ็กต์โอเพนซอร์สที่แยกเวอร์ชันจากกัน แผนผังด้านล่างใช้ร่วมกันแบบคำต่อคำในทุกคลังของ NewLife; แต่ละโปรเจ็กต์ลิงก์ไปยังคลังของตนและแพ็กเกจ NuGet หลัก

| โปรเจ็กต์ | หน้าที่ | ดาวน์โหลด |
| --- | --- | --- |
| **รากฐาน** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | การบันทึก, การกำหนดค่า, แคช, เครือข่าย, การทำให้เป็นอนุกรม, การจัดตารางเวลา และ APM tracing | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | มิดเดิลแวร์ข้อมูล: ตารางเดี่ยวระดับหมื่นล้านแถว, sharding อัตโนมัติ, การแยกอ่าน/เขียน, ฐานข้อมูลกว่า 10 ตัว | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | ไลบรารีเครือข่ายประสิทธิภาพสูง: 1.77M pps / 14.5 Gbps บนเครื่องเดียว (TCP 1KB, 2026-10), การเชื่อมต่อ TCP อายุยาว 4M รายการ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | การสื่อสารโปรโตคอลและกรอบ RPC สำหรับแอปพลิเคชันไคลเอนต์/เซิร์ฟเวอร์และอุปกรณ์ IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | ติดตั้งแอปพลิเคชัน .NET เป็นดีมอนของระบบปฏิบัติการ: บริการ Windows และ systemd บน Linux | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | เทมเพลตโปรเจ็กต์ `dotnet new` สำหรับโปรเจ็กต์คอนโซล, เว็บ, API, บริการ, ข้อมูล และ IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **ข้อมูลและข้อความ** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | ไคลเอนต์ Redis ที่มีความหน่วงระดับไมโครวินาที ล้านครั้งต่อวินาที และคิวข้อความในตัว | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | ไคลเอนต์ RocketMQ แบบ managed ล้วน สำหรับ Apache RocketMQ และ Alibaba Cloud Message Queue | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | ไคลเอนต์และเซิร์ฟเวอร์ MQTT รวมถึงการเชื่อมต่อ Alibaba Cloud IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | ฐานข้อมูลไฮบริดใน C#: แบบฝังตัวหรือแบบเครือข่าย, รีเลชันแนล, อนุกรมเวลา, คิวข้อความ และ KV ในตัวเดียว | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | ไดรเวอร์ MySql และเลเยอร์ตัวช่วยที่สร้างบนสแตกข้อมูลของ NewLife | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | ไดรเวอร์ TDengine ADO.NET แบบ managed ล้วน พร้อมการขนส่ง REST, WebSocket และ RPC แบบเนทีฟ ไม่ต้องพึ่งไบนารีเนทีฟ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | ไดรเวอร์ Presto/Trino ADO.NET แบบ C# ล้วน ไม่มีดีเพนเดนซีจากบุคคลที่สาม และผสานกับ ORM ของ XCode | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **เว็บและระบบกระจาย** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | กรอบแพลตฟอร์มผู้ดูแลระบบที่รวดเร็ว: สิทธิ์, SSO, เซิร์ฟเวอร์ OAuth และโครง CRUD | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | ตัวอย่างฟรอนต์เอนด์แบบแยกส่วนสำหรับ Cube: แบ็กเอนด์ WebAPI พร้อม Swagger และไคลเอนต์ React, Vue และ Blazor | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | แพลตฟอร์มบริการแบบกระจาย: การจัดการโหนด, APM, ศูนย์การกำหนดค่า, registry และศูนย์ Release | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | แพลตฟอร์มจัดงานแบบกระจายและการจัดตารางข้อมูลแบบเรียลไทม์ พร้อม sharding, retry และ backfill | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI และ Vision** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | ไคลเอนต์แบบรวมศูนย์สำหรับผู้ให้บริการ LLM 46 ราย พร้อม ChatAI แอปแชทเว็บที่พร้อมใช้งาน | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | รากฐาน imaging แบบ managed ล้วน: โมเดลพิกเซล, สัญญา codec, การวาด และเมทาดาทา โดยไม่พึ่งไบนารีเนทีฟ | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | อัลกอริทึม Vision: OCR, บาร์โค้ด, การตรวจจับวัตถุ และการจดจำใบหน้า บนพื้นฐาน NewLife.Imaging | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | แมชชีนเลิร์นนิงแบบตารางสำหรับ .NET: เปลี่ยนตารางฐานข้อมูลและชีต Excel เป็นโมเดลพยากรณ์และจำแนกที่นำไปใช้ได้จริง | — |
| **อุตสาหกรรมและ IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | ไลบรารีมาตรฐาน IoT ที่กำหนดสัญญาโปรโตคอลและนามธรรมของอุปกรณ์ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | การใช้งาน Modbus TCP/RTU/ASCII บนพื้นฐาน NewLife.IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | โปรโตคอล PLC ของ Siemens บนพื้นฐาน NewLife.IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | โปรโตคอล PLC ของ Omron บนพื้นฐาน NewLife.IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | โปรโตคอล PLC Mitsubishi Melsec บนพื้นฐาน NewLife.IoT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | ไดรเวอร์สื่อสาร PLC ของ Schneider ที่สร้างบน Modbus TCP | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | ไคลเอนต์ OPC สำหรับการเข้าถึงข้อมูลอุตสาหกรรม | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | สแตกโปรโตคอล BACnet สำหรับระบบอัตโนมัติในอาคาร | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | โปรโตคอล LoRaWAN กำลังส่งต่ำแบบเครือข่ายกว้าง สำหรับการเชื่อมต่อ IoT ระยะไกล | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | แพลตฟอร์ม IoT โอเพนซอร์สแบบเบา พร้อมการจัดการเกตเวย์และอุปกรณ์ | — |
| **โทรมาติกส์ยานพาหนะ** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | โปรโตคอลระบุตำแหน่งยานพาหนะ JT/T 808: ข้อความกว่า 70 ชนิด, 2011/2013/2019 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | โปรโตคอลแพลตฟอร์มถึงแพลตฟอร์ม JT/T 809 สำหรับหน่วยงานขนส่ง | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | วิดีโอในรถ JT/T 1078: การแยกวิเคราะห์ RTP, remux เป็น FLV/fMP4 และการสตรีมสด | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **คอมโพเนนต์เฉพาะทาง** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | แพ็กเกจเดียวสำหรับ Excel, Word, PPT, PDF และรูปแบบเอกสารกว่า 15 แบบ | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | เสียงข้ามแพลตฟอร์ม: codec, I/O อุปกรณ์, DSP, คอนเทนเนอร์ และสตรีมมิ่ง | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | codec วิดีโอ, รูปแบบคอนเทนเนอร์, การประมวลผลเฟรม และสตรีมมิ่ง | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | อินเทอร์เฟซแบบรวมศูนย์เหนือ Baidu, AMap, Tencent และ Tianditu พร้อม geocoding และการแปลงพิกัด | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | การระบุตำแหน่ง IPv4 ด้วยฐานข้อมูลออฟไลน์แบบ memory-mapped และ API ออนไลน์เป็นตัวสำรอง | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | ไลบรารีระบุวันหยุดจีนและวันทำการชดเชย พร้อมข้อมูลรายปีในตัวและรองรับเทศกาลจันทรคติ ทำงานแบบออฟไลน์ทั้งหมด | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **เครื่องมือและผลิตภัณฑ์** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | กล่องเครื่องมือนักพัฒนา: เครือข่าย, พอร์ตอนุกรม, การเข้ารหัส, regex, Modbus และ MQTT | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | ส่วนขยายการทดสอบหน่วย: คลาสฐานสำหรับทดสอบ, การทดสอบแบบขับด้วยข้อมูล และตัวช่วย dependency injection | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | ระบบจัดการซอร์สโค้ด Git ที่โฮสต์เอง | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | ติดตั้งรันไทม์ .NET ที่ตรงกันโดยอัตโนมัติเมื่อเปิดจากโฮสต์รุ่นเก่า | — |

> ป้ายแสดงแพ็กเกจหลักของแต่ละโปรเจ็กต์; แพ็กเกจธีม ส่วนขยาย และแพ็กเกจดาวเทียมแสดงอยู่ในหน้า NuGet ของแต่ละโปรเจ็กต์ แพ็กเกจกว่า 30 รายการที่ไม่ได้ระบุไว้ที่นี่ (FTP, ส่วนขยาย Office, ไดรเวอร์โปรโตคอล และอื่น ๆ) มีอยู่ใน[องค์กร NewLifeX](https://github.com/NewLifeX) และบน [newlifex.com](https://newlifex.com)

## เอกสาร

**NewLife.Redis** มอบการเข้าถึง Redis ตลอดวงจรชีวิตให้กับนักพัฒนา .NET:

- **โปรโตคอลครบถ้วน**: อิมพลีเมนต์ RESP2 ครอบคลุมคำสั่งหลักทั้งหมดตั้งแต่ Redis 2.8 ถึง 7.x รองรับโครงสร้างข้อมูลทั้งหมด: String / List / Hash / Set / Sorted Set / Stream / Geo / HyperLogLog
- **คิวข้อความ**: คิวแบบง่ายในตัว, **คิวที่เชื่อถือได้ (RPOPLPUSH + ความหมายแบบ Ack)**, คิวหน่วงเวลา และคิว Stream แบบหลาย consumer group — พร้อมใช้ ไม่ต้องสร้างใหม่เอง
- **คลัสเตอร์และ HA**: รองรับ Standalone / Master-Replica / Sentinel / Native Cluster พร้อมสลับเมื่อขัดข้องอัตโนมัติ
- **อะแดปเตอร์ผู้ให้บริการคลาวด์**: การกำหนดค่าและปรับแต่งเฉพาะสำหรับ **Alibaba Cloud KVStore / Tencent Cloud Redis / Huawei Cloud DCS** ครอบคลุมโหมดพร็อกซี การยืนยันตัวตน ACL การเข้ารหัส SSL รูปแบบ auth พิเศษ และความแตกต่างอื่น ๆ
- **การทำงานที่เข้ากันได้**: ตรวจจับ Microsoft Garnet, kvrocks และเซิร์ฟเวอร์ที่เข้ากันได้กับ Redis อื่น ๆ โดยอัตโนมัติ และลดความสามารถอย่างนุ่มนวลพร้อมทางเลือกที่ชัดเจนเมื่อฟีเจอร์ไม่รองรับ
- **รองรับเฟรมเวิร์กหลากหลาย**: แพ็กเกจเดียวครอบคลุม **.NET Framework 4.5 ถึง .NET 11+** เหมาะกับระบบควบคุมอุตสาหกรรม ภาครัฐ IoT และระบบเดิมอื่น ๆ

### คู่มือ

- [ข้อกำหนด (中文)](Doc/需求文档.md): วิสัยทัศน์ เป้าหมาย และความต้องการเชิงฟังก์ชัน
- [สถาปัตยกรรม (中文)](Doc/架构文档.md): การแบ่งชั้น คอมโพเนนต์ และการตัดสินใจออกแบบสำคัญ
- [รายการฟีเจอร์ (中文)](Doc/功能清单.md): สถานะการใช้งาน การทดสอบ และความคิดเห็นของทุกฟีเจอร์
- [การวิเคราะห์คู่แข่ง (中文)](Doc/竞品分析.md): การเปรียบเทียบกับไคลเอนต์ Redis ชั้นนำ
- [ความเข้ากันได้กับ Garnet (中文)](Doc/Garnet兼容性.md): ขอบเขตที่รองรับและการลดความสามารถอย่างนุ่มนวล
- [ความเข้ากันได้กับ AOT (中文)](Doc/AOT兼容性分析.md): ขอบเขต NativeAOT และข้อสรุปที่วัดแล้ว
- [การแปลภาษา (中文)](Doc/多语言本地化.md): โมเดลข้อความสำหรับข้อยกเว้นและบันทึก
- [การผสานรวม RedisSwitch (中文)](Doc/RedisSwitch项目说明.md): เครื่องมือสลับ Redis โดยไม่มี downtime
- [การวิเคราะห์การจัดสรร GC (中文)](Doc/dotMemory分析Redis的GC分配.md): การวัดด้วย dotMemory
- [เว็บไซต์ทางการ](https://newlifex.com/core/redis): หน้าเพจคอมโพเนนต์และเอกสารออนไลน์

### การรองรับโปรโตคอลและเวอร์ชัน

#### การรองรับโปรโตคอล RESP

| โปรโตคอล | สถานะ | คำอธิบาย |
|----------|--------|-------------|
| RESP2 | ✅ รองรับครบถ้วน | Simple String / Error / Integer / Bulk String / Array |
| RESP3 | ✅ รองรับครบถ้วน | ชนิด Map / Set / Double / Boolean / Null / Blob Error เจรจาผ่านแฮนด์เชก HELLO (Redis 6.0+) |

#### การรองรับฟีเจอร์ตามเวอร์ชัน Redis

| เวอร์ชัน Redis | ฟีเจอร์สำคัญ | สถานะ |
|---------------|--------------|--------|
| 2.8 | คำสั่งพื้นฐาน, SCAN, HyperLogLog, Pub/Sub | ✅ รองรับครบถ้วน |
| 3.0 | Native Cluster, การกำหนดเส้นทาง shard ด้วย CRC16 | ✅ รองรับครบถ้วน |
| 3.2 | ข้อมูลเชิงพื้นที่ GEO | ✅ รองรับครบถ้วน |
| 4.0 | UNLINK ลบแบบอะซิงโครนัส, MODULE | 🔄 รองรับบางส่วน |
| 5.0 | โครงสร้างข้อมูล Stream (XADD/XREAD/XGROUP/XACK ครบถ้วน) | ✅ รองรับครบถ้วน |
| 6.0 | การควบคุมการเข้าถึง ACL, TLS/SSL, LMOVE, RESET | ✅ รองรับครบถ้วน |
| 6.2 | COPY, GETDEL, GETEX, GEOSEARCH | ✅ รองรับคำสั่งหลัก |
| 7.0 | Functions (FCALL), LMPOP/ZMPOP, sharded Pub/Sub | 🔄 วางแผนไว้ |
| 7.2 | SSUBSCRIBE / SPUBLISH | 🔄 วางแผนไว้ |

### สถาปัตยกรรม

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

คำอธิบายคลาสหลัก:

| คลาส | บทบาท |
|-------|------|
| `Redis` | ไคลเอนต์หลัก: พูลการเชื่อมต่อ, การสลับเมื่อขัดข้องหลายโหนด, pipeline, การจัดการการกำหนดค่า |
| `FullRedis` | ไคลเอนต์เสริม: การกำหนดเส้นทางคลัสเตอร์, คำนำหน้าคีย์, เมธอดโรงงานสำหรับโครงสร้างข้อมูล |
| `RedisClient` | หน่วยโปรโตคอล RESP: การเชื่อมต่อ TCP, การเข้ารหัส/ถอดรหัสคำสั่ง (ภายใน จัดการโดยพูล) |
| `RedisList<T>` และอื่น ๆ | ตัวห่อโครงสร้างข้อมูลแบบเจเนอริกที่มีกลยุทธ์การเข้ารหัสเดียวกัน |
| `RedisReliableQueue<T>` | คิวข้อความที่เชื่อถือได้ (RPOPLPUSH + การยืนยัน Ack) |
| `RedisStream<T>` | คิว Stream (Redis 5.0+, โหมด consumer group) |
| `IPacketEncoder` | กลยุทธ์การเข้ารหัส/ถอดรหัสแบบเสียบได้ |

### ตัวอย่างการใช้งาน

ทุกตัวอย่างด้านล่างทำงานกับอินสแตนซ์ `FullRedis` จริงที่สร้างไว้ใน[เริ่มต้นอย่างรวดเร็ว](#เริ่มต้นอย่างรวดเร็ว)

<details>
<summary><b>การดำเนินการพื้นฐาน</b></summary>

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
<summary><b>โครงสร้างข้อมูล</b></summary>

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

> หมายเหตุ: อินสแตนซ์ `Redis` พื้นฐานรองรับเฉพาะการดำเนินการ KV สำหรับคอลเลกชันขั้นสูงให้ใช้ `FullRedis`

</details>

<details>
<summary><b>Pipeline และการรวมกลุ่มอัตโนมัติ</b></summary>

Pipeline ลดการไป-กลับของเครือข่าย (RTT) อย่างมีนัยสำคัญ และเพิ่มปริมาณงานของการดำเนินการแบบกลุ่ม:

```csharp
// Explicit pipeline
rds.StartPipeline();
for (var i = 0; i < 1000; i++) rds.Set($"p:{i}", i);
var results = rds.StopPipeline(true);
```

**โหมดอัตโนมัติ** (แนะนำสำหรับโปรดักชัน):

```csharp
rds.AutoPipeline = 100;    // Auto-commit when 100 write operations accumulate
rds.FullPipeline = true;   // Both reads and writes enter the pipeline (throughput-first scenarios)
```

</details>

<details>
<summary><b>คิวข้อความ</b></summary>

#### คิวแบบง่าย

```csharp
var queue = rds.GetQueue<OrderMsg>("orders");

// Producer
queue.Add(new OrderMsg { OrderId = "12345", Amount = 99.9m });

// Consumer (blocking wait; timeout=0 means block indefinitely)
var msg = queue.TakeOne(timeout: 30);
```

#### คิวที่เชื่อถือได้ (ความหมายแบบ at-least-once)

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

#### คิวหน่วงเวลา

```csharp
var delay = rds.GetDelayQueue<OrderMsg>("orders:delay");

// Available for consumption after 60 seconds
delay.Add(new OrderMsg { OrderId = "12345" }, delay: 60);

// Consume (auto-waits for due messages)
var msg = delay.TakeOne(timeout: 5);
```

#### คิว Stream (Redis 5.0+, หลาย consumer group)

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
<summary><b>เผยแพร่ / สมัครรับ</b></summary>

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
<summary><b>คลัสเตอร์และความพร้อมใช้งานสูง</b></summary>

#### การสลับอัตโนมัติหลายที่อยู่

```csharp
// Comma-separated addresses; auto-failover on network errors;
// switches back to the primary node after 60 seconds
var rds = new FullRedis("10.0.0.1:6379,10.0.0.2:6379,10.0.0.3:6379", "pass", 0)
{
    ShieldingTime = 10,   // Shield unavailable nodes for 10 seconds (default)
    Retry = 3,            // Retry count (default)
};
```

#### การตรวจจับโหมดคลัสเตอร์อัตโนมัติ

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
<summary><b>อะแดปเตอร์ผู้ให้บริการคลาวด์</b></summary>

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

**หมายเหตุทั่วไปสำหรับผู้ให้บริการคลาวด์:**
- โหมดพร็อกซีบนคลาวด์สาธารณะ: คง `AutoDetect = false` (ค่าเริ่มต้น) เพื่อป้องกันการตรวจจับโหนดภายในอัตโนมัติ
- โควตาการเชื่อมต่อ: ผู้ให้บริการคลาวด์และขนาดอินสแตนซ์แต่ละแบบมีขีดจำกัดการเชื่อมต่อ ตั้งค่าพารามิเตอร์ `Max` ของพูลให้เหมาะสม
- TCP keepalive: Huawei Cloud มีค่าเริ่มต้น TCP idle timeout 300 วินาที ตั้ง `Timeout` ให้ต่ำกว่านั้นและส่ง PING เป็นระยะ

</details>

<details>
<summary><b>การทำให้เป็นอนุกรมและเอนโคดเดอร์</b></summary>

เอนโคดเดอร์เริ่มต้น: `RedisJsonEncoder` (JSON host ในตัว) พร้อมใช้ได้ทันที

```csharp
// Inspect current JSON configuration
var jsonHost = RedisJsonEncoder.GetJsonHost();

// Switch to a custom encoder (e.g., MessagePack)
rds.Encoder = new MyMessagePackEncoder();
```

ชนิดพื้นฐาน (`String` / `Int32` / `Int64` / `Double` / `Boolean`) จะถูกทำให้เป็นอนุกรมโดยตรงโดยไม่ผ่าน JSON เพื่อประสิทธิภาพสูงสุด

</details>

<details>
<summary><b>ความปลอดภัยและการยืนยันตัวตน</b></summary>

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
<summary><b>การสังเกตการณ์</b></summary>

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
<summary><b>แพ็กเกจส่วนขยาย</b></summary>

`NewLife.Redis.Extensions` มอบการผสานรวมกับ ASP.NET Core อย่างลึกซึ้ง:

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
<summary><b>ความเข้ากันได้กับ Garnet</b></summary>

NewLife.Redis รองรับเซิร์ฟเวอร์ [Garnet](https://github.com/microsoft/garnet) ประสิทธิภาพสูงที่เข้ากันได้กับ Redis ของ Microsoft อย่างเต็มรูปแบบ พร้อมการตรวจจับอัตโนมัติและการลดความสามารถอย่างนุ่มนวล

```csharp
var redis = new FullRedis("127.0.0.1:7000", null, 0);

// Auto-detect server type
if (redis.IsGarnet)
    Console.WriteLine("Connected to Garnet server");

Console.WriteLine($"Server type: {redis.ServerType}");  // Redis / Garnet / Unknown
Console.WriteLine($"Server version: {redis.Version}");
```

| ฟีเจอร์ | สถานะการรองรับของ Garnet |
|---------|----------------------|
| String / List / Hash / Set / Sorted Set | ✅ รองรับครบถ้วน |
| HyperLogLog / Geo | ✅ รองรับครบถ้วน |
| Pub/Sub / ธุรกรรม / สคริปต์ Lua | ✅ รองรับครบถ้วน |
| Pipeline | ✅ รองรับครบถ้วน |
| `RedisQueue<T>` / `RedisDelayQueue<T>` | ✅ รองรับครบถ้วน |
| `RedisReliableQueue<T>` | ✅ รองรับครบถ้วน |
| `RedisStream<T>` | ❌ Garnet ยังไม่รองรับ Stream; จะโยน `NotSupportedException` พร้อมข้อเสนอทางเลือกให้อัตโนมัติ |

ดู: [เอกสารความเข้ากันได้กับ Garnet (中文)](Doc/Garnet兼容性.md)

</details>

### ข้อมูลอ้างอิง

<details>
<summary><b>สถานะความสมบูรณ์ของฟีเจอร์</b></summary>

> คำอธิบายสัญลักษณ์: ✅ เสร็จสมบูรณ์ | 🔄 วางแผนไว้ | ❌ ไม่วางแผนอย่างชัดเจน

#### โครงสร้างข้อมูล

| โครงสร้าง | สถานะ | คำอธิบาย |
|-----------|--------|-------------|
| String KV + Batch | ✅ | MGET/MSET/INCR/APPEND/GETRANGE เป็นต้น |
| List | ✅ | LPUSH/RPOP/LRANGE/LMOVE เป็นต้น |
| Hash | ✅ | HGET/HSET/HMGET/HSCAN เป็นต้น |
| Set | ✅ | SADD/SMEMBERS/SUNION/SDIFF เป็นต้น |
| Sorted Set | ✅ | ZADD/ZRANGE/ZPOPMIN/ZSCAN เป็นต้น |
| Stream | ✅ | XADD/XREAD/XGROUP/XACK ครบถ้วน |
| Geo | ✅ | GEOADD/GEODIST/GEOSEARCH เป็นต้น |
| HyperLogLog | ✅ | PFADD/PFCOUNT/PFMERGE |
| Bitmap / Bitfield | 🔄 | SETBIT/BITCOUNT/BITFIELD |

#### คิวข้อความ

| ชนิดคิว | สถานะ | ความหมายการส่ง |
|------------|--------|-------------------|
| `RedisQueue<T>` | ✅ | อย่างมากหนึ่งครั้ง |
| `RedisReliableQueue<T>` | ✅ | อย่างน้อยหนึ่งครั้ง (RPOPLPUSH + Ack) |
| `RedisDelayQueue<T>` | ✅ | การส่งแบบหน่วงเวลา (Sorted Set) |
| `RedisStream<T>` | ✅ | มีลำดับ + Consumer Group + XACK |
| `MultipleConsumerGroupsQueue<T>` | ✅ | กระจายไปหลาย consumer group |
| `PubSub` + `RedisEventBus` | ✅ | พุชแบบเรียลไทม์ |
| ล็อกแบบกระจาย RedLock | 🔄 | อัลกอริทึม Redlock หลายอินสแตนซ์ |

#### การรองรับคลัสเตอร์

| โหมด | สถานะ |
|------|--------|
| Standalone | ✅ |
| การจำลองแบบ Master-Replica | ✅ |
| Sentinel | ✅ |
| Native Cluster | ✅ |
| ปรับตาม kvrocks อัตโนมัติ | ✅ |
| ตรวจจับ Garnet อัตโนมัติ | ✅ |
| ตรวจจับ Valkey อัตโนมัติ | ✅ |

#### โปรโตคอลและฟีเจอร์ขั้นสูง

| ฟีเจอร์ | สถานะ |
|---------|--------|
| รองรับ RESP2 ครบถ้วน | ✅ |
| RESP3 | ✅ |
| SSL/TLS | ✅ |
| การยืนยันตัวตน ACL | ✅ |
| ธุรกรรม MULTI/EXEC/WATCH | ✅ |
| สคริปต์ Lua EVAL/EVALSHA | ✅ |
| Redis Functions | 🔄 วางแผนไว้ |
| Pipeline (แบบชัดเจน + อัตโนมัติ) | ✅ |
| การสมัครรับตามรูปแบบ PSUBSCRIBE | 🔄 |
| การลบแบบอะซิงโครนัส UNLINK | 🔄 |

</details>

<details>
<summary><b>เบนช์มาร์กประสิทธิภาพ</b></summary>

เบนช์มาร์กในตัวในซอร์สโค้ด (`Samples/Benchmark`) ผลลัพธ์โดยทั่วไป (โปรเซสเซอร์ลอจิก 40 ตัว, Redis 7.0 โลคัล):

```
Write 400,000 items | 4 threads  | ~576,368 ops/s
Read  800,000 items | 8 threads  | ~647,249 ops/s
Delete 800,000 items | 8 threads | ~1,011,378 ops/s
Batch Write (pipeline) | 4 threads | ~1,800,000 ops/s
```

การเรียกเบนช์ด้วยมือ:

```csharp
rds.Bench(rand: true, batch: 100);  // Random keys + batch optimization
```

> ประสิทธิภาพจริงขึ้นอยู่กับ RTT ของเครือข่าย / ขนาดค่า / ความซับซ้อนของการทำให้เป็นอนุกรม แนะนำให้เก็บค่าแต่ละรายการไว้ระหว่าง 1–1.4KB

</details>

<details>
<summary><b>แนวปฏิบัติที่ดีที่สุด</b></summary>

- **ใช้ singleton ซ้ำ**: `FullRedis` มีพูลการเชื่อมต่อภายใน แนะนำอย่างยิ่งให้ใช้อินสแตนซ์เดียวตลอดอายุการทำงานของแอปพลิเคชัน — อย่า `new` ทุกครั้ง
- **การออกแบบคีย์**: ใช้ `:` เป็นตัวคั่นตามลำดับชั้น เช่น `user:1001:profile`; ใช้ `Prefix` เพื่อแยกเนมสเปซในโปรดักชัน
- **เน้นแบบกลุ่มก่อน**: เลือกใช้ `GetAll/SetAll` แทนการวนลูปดำเนินการทีละคีย์; ใช้ `AutoPipeline` เพื่อรวมการเขียนอัตโนมัติ
- **ขนาดค่า**: เก็บค่าไว้ในช่วง 1–2KB; แตกออบเจ็กต์ขนาดใหญ่ / บีบอัด / ใช้ Hash เก็บระดับฟิลด์
- **การบริโภคที่เชื่อถือได้**: ใช้ `RedisReliableQueue<T>` ในโปรดักชันแทน List ธรรมดาเพื่อหลีกเลี่ยงการสูญหายของข้อความ
- **ผู้ให้บริการคลาวด์**: คง `AutoDetect = false` บนคลาวด์สาธารณะเพื่อหลีกเลี่ยงปัญหาแอดเดรสโหนดภายใน
- **การตรวจวัด**: เปิดสถิติ `Counter` ในโปรดักชัน; เปิด `ClientLog` เฉพาะเมื่อดีบักเพื่อหลีกเลี่ยงภาระการบันทึกบน hot path
- **SSL**: เปิดการขนส่งแบบเข้ารหัส TLS บนคลาวด์สาธารณะและในสภาพแวดล้อมโปรดักชัน

</details>

<details>
<summary><b>คำถามที่พบบ่อย</b></summary>

**ถาม: รองรับ sharding ของ Redis Cluster หรือไม่?**
ตอบ: รองรับ `FullRedis` ตรวจจับโหมด Cluster อัตโนมัติด้วย `AutoDetect=true` การกำหนดเส้นทาง CRC16 และการเปลี่ยนเส้นทาง MOVED/ASK ถูกอิมพลีเมนต์ครบถ้วน สำหรับโหมดพร็อกซีบนคลาวด์สาธารณะ ให้คงค่าเริ่มต้น `AutoDetect=false`

**ถาม: เปรียบเทียบกับ StackExchange.Redis อย่างไร?**
ตอบ: NewLife.Redis ใช้โมเดลพูลการเชื่อมต่อ (ต่างจาก multiplexing ของ StackExchange) ทำให้พฤติกรรมการเชื่อมต่อเข้าใจง่ายกว่า ตัวห่อคิวข้อความในตัว (คิวที่เชื่อถือได้ / คิวหน่วงเวลา) เป็นจุดแตกต่างสำคัญ อีกทั้งรองรับ .NET Framework 4.5 ดู [การวิเคราะห์คู่แข่ง (中文)](Doc/竞品分析.md)

**ถาม: จะจัดการกับคำสั่งที่ช้าเพราะค่าขนาดใหญ่ได้อย่างไร?**
ตอบ: แตกโครงสร้างข้อมูล (เช่น Hash แยกตามฟิลด์) + อ่าน/เขียนแบบกลุ่ม + เอนโคดเดอร์แบบไบนารี + ควบคุม `MaxMessageSize` (ขีดจำกัดเริ่มต้น 1MB)

**ถาม: หากพูลการเชื่อมต่อหมดจะทำอย่างไร?**
ตอบ: ค่าสูงสุดเริ่มต้นคือ 100,000 การเชื่อมต่อ ปริมาณงานปกติจะไม่ถึงขีดจำกัดนี้ พูลกำหนดค่าได้ผ่าน `Redis.PoolConfig` (`RedisPoolConfig`): จำนวน idle ขั้นต่ำ / ความจุสูงสุด / เวลาล้าง idle / อายุการใช้งานสูงสุด / เวลารอเมื่อยืม การเชื่อมต่อที่ idle เกิน `IdleTime` จะถูกตรวจ PING เชิงรุกเมื่อถูกยืม; สำหรับการสลับ master-slave หรือการอัปเดตพร็อกซีแบบ rolling ให้ลด `MaxLifetime` เพื่อรีไซเคิลการเชื่อมต่อเร็วขึ้น หากพบการรอจนหมดเวลา ให้ตรวจสอบการรั่วของการเชื่อมต่อ (ลืม `Dispose`) หรือการดำเนินการที่ถือการเชื่อมต่อนานเกินไป

**ถาม: ทำไมการเชื่อมต่อล้มเหลวบน Alibaba Cloud / Tencent Cloud?**
ตอบ: ตรวจสอบ: ① `AutoDetect` ถูกตั้งเป็น `false` (ค่าเริ่มต้นที่ถูกต้อง) หรือไม่? ② รูปแบบ auth ถูกต้องหรือไม่ (Tencent Cloud ต้องใช้ `username=instanceId`)? ③ กลุ่มความปลอดภัยเครือข่าย / whitelist อนุญาต IP ของไคลเอนต์หรือไม่? ④ รุ่นคลัสเตอร์ห้ามใช้ SELECT เพื่อสลับฐานข้อมูลหรือไม่?

**ถาม: Garnet รองรับทุกฟีเจอร์หรือไม่?**
ตอบ: การดำเนินการพื้นฐาน, List/Hash/Set/ZSet/HLL/Geo และคิว รองรับทั้งหมด ส่วน Stream ยังไม่รองรับ และจะโยน `NotSupportedException` พร้อมแนะนำให้ใช้ `RedisQueue<T>` แทน

</details>

<details>
<summary><b>แผนงาน</b></summary>

- [x] ~~รองรับโปรโตคอล RESP3~~ (เสร็จสมบูรณ์)
- [ ] Redis Functions (FCALL/FUNCTION แทนสคริปต์ Lua)
- [ ] LMPOP / ZMPOP (batch pop ของ Redis 7.0)
- [ ] ล็อกแบบกระจาย RedLock หลายอินสแตนซ์
- [ ] การดำเนินการ Bitmap / Bitfield
- [ ] การอิมพลีเมนต์การสมัครรับตามรูปแบบ PSUBSCRIBE อย่างสมบูรณ์
- [ ] การลบแบบอะซิงโครนัส UNLINK
- [ ] อะแดปเตอร์ส่งออกเมตริก Prometheus
- [x] ส่วนขยาย Alibaba Cloud Tair (รองรับ TairString / TairHash / TairZSet)
- [ ] อะแดปเตอร์แมปแอดเดรสโหนดสำหรับรุ่นคลัสเตอร์ของ Huawei Cloud DCS
- [x] ~~Pub/Sub~~ (เสร็จสมบูรณ์)
- [x] ~~RedisStream หลาย consumer group~~ (เสร็จสมบูรณ์)
- [x] ~~การตรวจจับชนิดเซิร์ฟเวอร์ Garnet~~ (เสร็จสมบูรณ์)

ยินดีรับความคิดเห็นและคำขอฟีเจอร์ผ่าน Issue / PR

</details>

<details>
<summary><b>การเปรียบเทียบกับคู่แข่ง</b></summary>

| ความสามารถ | NewLife.Redis | StackExchange.Redis | FreeRedis | หมายเหตุ |
|------------|--------------|---------------------|-----------|-------|
| .NET Framework 4.5 | ✅ | ❌ (4.6.1+) | ❌ | สำคัญสำหรับระบบเดิมในงานอุตสาหกรรม/ภาครัฐ |
| โมเดลการเชื่อมต่อ | พูลการเชื่อมต่อ | Multiplexing | พูลการเชื่อมต่อ | แต่ละแบบมีสถานการณ์ที่เหมาะสม |
| ความครอบคลุมคำสั่ง | ~98% | ~95% | ~98% | คำสั่งที่มีเอกสารทั้งหมด ยกเว้นคำสั่งที่ไม่ได้วางแผนอย่างชัดเจน |
| ตัวห่อคิวข้อความในตัว | ✅ ครบถ้วน | ❌ | 🔄 บางส่วน | คิวที่เชื่อถือได้/หน่วงเวลาที่เป็นเอกลักษณ์ |
| การทำให้เป็นอนุกรมในตัว | ✅ | ❌ ต้องทำเอง | ❌ ต้องทำเอง | ลดโค้ดซ้ำซาก |
| อะแดปเตอร์เฉพาะสำหรับผู้ให้บริการคลาวด์ | ✅ (Alibaba/Tencent/Huawei) | ทั่วไป | ทั่วไป | มีเอกสารเฉพาะ |
| อะแดปเตอร์ Garnet ที่ชัดเจน | ✅ | ❌ | ❌ | ตรวจจับชนิด + ลดความสามารถอย่างนุ่มนวล |
| อะแดปเตอร์ kvrocks | ✅ | ❌ | ❌ | ตรวจจับอัตโนมัติ |
| ตรวจจับ Valkey อัตโนมัติ | ✅ | ❌ | ❌ | INFO `server=valkey` / `valkey_version` |
| การติดตาม APM | ITracer + ActivitySource (net8.0+) | ActivitySource | ❌ | ผสานรวม OpenTelemetry แบบเนทีฟ |
| RESP3 | ✅ | ✅ | ✅ | ตรวจสอบผ่านชุดทดสอบ RESP3 |

ดูรายละเอียดได้ที่[เอกสารการวิเคราะห์คู่แข่ง (中文)](Doc/竞品分析.md)

</details>

### บันทึกการออกรุ่น

- [ChangeLog.md](ChangeLog.md): ประวัติเวอร์ชัน (ภาษาจีน)
- [ChangeLog.en.md](ChangeLog.en.md): ประวัติเวอร์ชัน (ภาษาอังกฤษ)

## การมีส่วนร่วม

### การบิลด์และทดสอบ

```bash
dotnet build NewLife.Redis/NewLife.Redis.csproj -c Release
dotnet test XUnitTest -c Release
```

- การทดสอบแบบอินทิเกรชันต้องมี Redis ที่ทำงานอยู่: ตั้งค่า `REDIS_CONNECTION` หรือเริ่ม Redis บน `127.0.0.1:6379`; มิฉะนั้นการทดสอบที่ทำเครื่องหมาย `[RedisFact]` / `[RedisTopologyFact]` จะถูกข้ามอัตโนมัติ
- NativeAOT smoke: `AotSmoke/`, CI ใน `.github/workflows/aot.yml`
- เบนช์มาร์ก: `Samples/Benchmark`

### โครงสร้างคลัง

| โฟลเดอร์ | คำอธิบาย |
| --- | --- |
| `NewLife.Redis/` | ซอร์สไคลเอนต์: พูลการเชื่อมต่อ, RESP codec, โครงสร้างข้อมูล และคิว |
| `NewLife.Redis.Extensions/` | การผสานรวม ASP.NET Core: `IDistributedCache`, DI และการป้องกันข้อมูล |
| `NewLife.Extensions.Caching.Redis/` | แพ็กเกจความเข้ากันได้ของส่วนขยายแคชรุ่นเก่า |
| `XUnitTest/` | ชุดทดสอบ xUnit (net11.0) |
| `AotSmoke/` | โปรเจ็กต์ smoke สำหรับ NativeAOT |
| `Samples/` | ตัวอย่าง Benchmark, WebDemo, QueueDemo, RedisSwitch และ mobile smoke |
| `Doc/` | ข้อกำหนด สถาปัตยกรรม รายการฟีเจอร์ และเอกสารเฉพาะเรื่อง |

### การออกรุ่น

พุชแท็กที่ขึ้นต้นด้วย `v` (เช่น `v7.0.2026.1024`) เพื่อทริกเกอร์ `.github/workflows/publish.yml` เวิร์กโฟลว์จะแพ็ก `NewLife.Redis` และ `NewLife.Redis.Extensions` เผยแพร่ไปยัง NuGet.org และ GitHub Packages และสร้าง GitHub Release ที่บันทึกหมายเหตุมาจากส่วนที่ตรงกันใน `ChangeLog.md`; การรันด้วยมือจะเผยแพร่เฉพาะแพ็กเกจ

### ข้อเสนอแนะ

1. ก่อนส่ง ตรวจสอบว่า `dotnet build` และการทดสอบที่เกี่ยวข้องผ่าน และปฏิบัติตามสไตล์โค้ดและข้อตกลงการคอมมิตของคลัง
2. PR: ให้การเปลี่ยนแปลงกระชับที่สุด และเพิ่มความคิดเห็นและคำอธิบายการทดสอบที่จำเป็น
3. Issue: ระบุเวอร์ชัน สภาพแวดล้อมรันไทม์ และสถานการณ์จำลองปัญหาขั้นต่ำ

ชุมชน: กลุ่ม QQ 1600800 / 1600838; GitHub Discussions / Issues

## ทีมงาน

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

ทีม NewLife ก่อตั้งในปี 2002 และใช้เวลากว่าสองทศวรรษในระบบนิเวศ .NET และ IoT ดูแลโปรเจ็กต์โอเพนซอร์สเกือบ 100 โปรเจ็กต์ (44 โปรเจ็กต์เป็นแกนของแผนผังนี้) และส่งมอบโซลูชันซอฟต์แวร์และฮาร์ดแวร์แบบครบวงจรสำหรับอุตสาหกรรมพลังงาน โลจิสติกส์ การแพทย์ การควบคุมอุตสาหกรรม และอินเทอร์เน็ต เรายึดคติว่า "การเรียนรู้ไม่มีอาวุโส ผู้เชี่ยวชาญคือผู้ที่ได้รับความนับถือ"

คอมโพเนนต์โอเพนซอร์สถูกดาวน์โหลด <!--nuget-total:start-->6.48M<!--nuget-total:end--> ครั้งจาก NuGet (ทั้งระบบนิเวศ ณ 2026-10)

เว็บไซต์: https://newlifex.com · องค์กรโอเพนซอร์ส: https://github.com/NewLifeX

<details>
<summary>บัญชีทางการ WeChat: 智能大石头 (สแกนเพื่อติดตาม)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## สัญญาอนุญาต

สัญญาอนุญาต MIT ใช้เชิงพาณิชย์ / แก้ไข / แจกจ่ายต่อได้อย่างอิสระ (ไม่ต้องขออนุญาตเพิ่มเติม) เพียงคงประกาศลิขสิทธิ์ไว้

> หากเอกสารนี้ไม่ครอบคลุมกรณีการใช้งานของคุณ ยินดีส่ง Issue มาได้เลย — มาร่วมปรับปรุงเอกสารให้ดีขึ้นด้วยกัน!
