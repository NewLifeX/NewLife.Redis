# NewLife.Redis — مؤلفه کلاینت Redis با کارایی بالا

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

`NewLife.Redis` یک مؤلفه کلاینت Redis برای .NET است که **کارایی بالا / گذردهی بالا / یکپارچه‌سازی آسان** دارد و تیم NewLife آن را ساخته است. از سال 2017، این کامپوننت به‌طور پایدار روی چندین پلتفرم تولیدی با میلیاردها رکورد و هم‌زمانی بالا اجرا می‌شود و روزانه **بیش از 80 میلیارد** فراخوان دستور را پردازش می‌کند.

> 📖 مستندات کامل: [نیازمندی‌ها (中文)](Doc/需求文档.md) | [معماری (中文)](Doc/架构文档.md) | [فهرست ویژگی‌ها (中文)](Doc/功能清单.md) | [تحلیل رقابتی (中文)](Doc/竞品分析.md) | [سازگاری Garnet (中文)](Doc/Garnet兼容性.md) | [سازگاری AOT (中文)](Doc/AOT兼容性分析.md)

> ⚠️ ممکن است این ترجمه از نسخه اصلی عقب‌تر باشد؛ نسخه معتبر [English README](README.md) است.

**محتوا**: [شروع سریع](#شروع-سریع) · [ویژگی‌های اصلی](#ویژگیهای-اصلی) · [نقشه زیست‌بوم](#نقشه-زیستبوم) · [مستندات](#مستندات) · [مشارکت](#مشارکت) · [تیم](#تیم) · [مجوز](#مجوز)

## شروع سریع

### نصب

```bash
# Stable release
dotnet add package NewLife.Redis
# ASP.NET Core extensions
dotnet add package NewLife.Redis.Extensions
# Development release (includes prereleases)
dotnet add package NewLife.Redis --prerelease
```

### استفاده پایه

**توصیه‌شده: تک‌نمونه (singleton)، ایمن برای چندریسمانی، در تمام عمر برنامه یک بار ساخته و بازاستفاده شود:**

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

**حالت رشته اتصال (توصیه‌شده برای مراکز پیکربندی):**

```csharp
var rds = FullRedis.Create("server=127.0.0.1:6379;password=pass;db=0;timeout=3000");
```

### پشتیبانی پلتفرم

| مورد | پوشش |
| --- | --- |
| چارچوب‌های هدف | یک بسته: net45، net461، netstandard2.0، netstandard2.1، net8.0؛ بسته‌های افزونه netcoreapp3.1 → net11 را اضافه می‌کنند |
| سیستم‌عامل و معماری | Windows، Linux، macOS، Android، iOS؛ x64، arm64، loongarch64، riscv64، s390x |
| NativeAOT | `net8.0` همراه با بررسی‌های `IsAotCompatible` عرضه می‌شود؛ `AotSmoke/` به‌همراه ماتریس دود CI پوشش win-x64 / linux-x64 / linux-arm64 / linux-la64 (LA64 از طریق QEMU) را می‌دهند، در حالی که win-arm64، macOS و RIDهای musl به‌صورت بومی کامپایل می‌شوند. linux-x64 و win-x64 دروازه‌های مسدودکننده هستند و بقیه زیر مشاهده هستند. توجه: JIT از System.Text.Json و NativeAOT از FastJson استفاده می‌کند، بنابراین متن JSON اشیای پیچیده ممکن است متفاوت باشد — بنگرید به [سازگاری AOT](Doc/AOT兼容性分析.md) |

## ویژگی‌های اصلی

<details>
<summary><b>موتور هسته</b> (7)</summary>

| ویژگی | مشخصه‌های کلیدی |
| --- | --- |
| آزموده‌شده در مقیاس بزرگ | بیش از 200 نمونه Redis در تولید، با اوج روزانه بیش از 100 میلیون نوشتن شیء کسب‌وکار و بیش از 80 میلیارد فراخوان دستور. |
| تأخیر کم | یک رفت‌وبرگشت Get/Set با احتساب شبکه 200–600µs طول می‌کشد. |
| گذردهی بالا | استخر اتصال داخلی (تا 100,000 اتصال هم‌زمان) با تجزیه‌گر هم‌زمان RESP و دسته‌بندی اختیاری خط لوله خودکار. |
| تلاش مجدد خودکار و انتقال خودکار چندآدرسی | فهرست گره‌های جداشده با کاما، انتقال سریع در خطاهای شبکه و پنجره محافظت 10 ثانیه‌ای به‌طور پیش‌فرض. |
| کدگذار قابل تعویض | به‌طور پیش‌فرض JSON (`RedisJsonEncoder`) و از طریق `IPacketEncoder` تا سریال‌سازی دودویی قابل گسترش. |
| ردیابی APM | ردیابی توزیع‌شده `ITracer` به‌همراه شمارنده‌های کارایی `PerfCounter`. |
| بدون وابستگی سنگین | تنها زیست‌بوم NewLife (ثبت لاگ، پیکربندی، سریال‌سازی، امنیت) روی BCL. |

</details>

<details>
<summary><b>ساختارهای داده</b> (10)</summary>

| ساختار | مشخصه‌های کلیدی |
| --- | --- |
| String KV + دسته‌ای | MGET / MSET / INCR / APPEND / GETRANGE و مشابه‌ها. |
| List | LPUSH / RPOP / LRANGE / LMOVE. |
| Hash | HGET / HSET / HMGET / HSCAN. |
| Set | SADD / SMEMBERS / SUNION / SDIFF. |
| Sorted Set | ZADD / ZRANGE / ZPOPMIN / ZSCAN. |
| Stack | پوشش LIFO روی List. |
| Stream | XADD / XREAD / XGROUP / XACK کامل. |
| Geo | GEOADD / GEODIST / GEOSEARCH. |
| HyperLogLog | PFADD / PFCOUNT / PFMERGE. |
| Bitmap / Bitfield | SETBIT / BITCOUNT / BITFIELD (برنامه‌ریزی‌شده). |

</details>

<details>
<summary><b>صف‌های پیام و انتشار/اشتراک</b> (7)</summary>

| نوع | مشخصه‌های کلیدی |
| --- | --- |
| `RedisQueue<T>` | صف ساده با تحویل حداکثر یک‌بار. |
| `RedisReliableQueue<T>` | تحویل حداقل یک‌بار با RPOPLPUSH + بازگردانی Ack. |
| `RedisDelayQueue<T>` | تحویل تأخیری با پشتیبانی Sorted Set. |
| `RedisStream<T>` | جریان مرتب با گروه‌های مصرف‌کننده و XACK. |
| `MultipleConsumerGroupsQueue<T>` | انتشار به چند گروه مصرف‌کننده. |
| `PubSub` + `RedisEventBus` | انتشار/اشتراک بلادرنگ. |
| قفل توزیع‌شده RedLock | الگوریتم Redlock چندنمونه‌ای (در حال انجام). |

</details>

<details>
<summary><b>خوشه‌بندی و دسترس‌پذیری بالا</b> (7)</summary>

| حالت | مشخصه‌های کلیدی |
| --- | --- |
| Standalone | اتصال مستقیم تک‌نمونه‌ای با کمترین ردپا. |
| تکرار Master-Replica | تفکیک خواندن/نوشتن و انتقال خودکار. |
| Sentinel | کشف Sentinel با جابه‌جایی خودکار master. |
| Native Cluster | مسیریابی اسلات CRC16 با تغییرمسیر MOVED / ASK. |
| kvrocks | سازگاری خودکار با موتور ذخیره‌سازی kvrocks. |
| Garnet | تشخیص خودکار Microsoft Garnet و تنزل آبرومند هنگام نبود یک ویژگی. |
| Valkey | از INFO سرور تشخیص داده می‌شود. |

</details>

<details>
<summary><b>سازگاری پروتکل و سرور</b> (7)</summary>

| قابلیت | مشخصه‌های کلیدی |
| --- | --- |
| RESP2 | پیاده‌سازی کامل simple string، error، integer، bulk string و array. |
| RESP3 | Map / Set / Double / Boolean / Null / Blob Error، مذاکره‌شده از طریق دست‌دادن HELLO (Redis 6.0+). |
| Redis 2.8 – 7.x | دستورهای جریان اصلی همه نسخه‌ها، شامل COPY / GETDEL / GETEX / GEOSEARCH از 6.2. |
| احراز هویت ACL | احراز هویت نام کاربری به‌همراه گذرواژه در Redis 6.0+. |
| تراکنش‌ها | MULTI / EXEC / WATCH. |
| اسکریپت‌های Lua | EVAL / EVALSHA. |
| Redis Functions | FCALL / FUNCTION (برنامه‌ریزی‌شده). |

</details>

<details>
<summary><b>ابر، امنیت و قابلیت مشاهده</b> (8)</summary>

| قابلیت | مشخصه‌های کلیدی |
| --- | --- |
| Alibaba Cloud KVStore / Tair | راهنمای نسخه استاندارد، ACL، SSL و حالت پروکسی به‌همراه ساختارهای Tair (TairString / TairHash / TairZSet). |
| Tencent Cloud Redis | شناسه نمونه را به‌عنوان نام کاربری به کار می‌برد (`instanceId:password`). |
| Huawei Cloud DCS | تفاوت‌های نسخه master/standby، SSL و نسخه خوشه‌ای (بدون SELECT در حالت خوشه). |
| TLS/SSL | نسخه پروتکل قابل پیکربندی و TLS دوسویه با گواهی‌های کلاینت. |
| ثبت لاگ ساختاریافته | لاگ مؤلفه (`Log`) و لاگ سطح پروتکل (`ClientLog`). |
| شمارنده‌های کارایی | `PerfCounter` نرخ عملیات بر ثانیه، تأخیر و نرخ خطا را گزارش می‌کند. |
| ردیابی APM | `ITracer` در همه‌جا به‌همراه `ActivitySource` (net8.0+) برای OpenTelemetry. |
| محافظت از رشته اتصال | `ProtectedKey` گذرواژه‌های جای‌گذاری‌شده در رشته اتصال را رمزگشایی می‌کند. |

</details>

<details>
<summary><b>پلتفرم و یکپارچه‌سازی</b> (5)</summary>

| قابلیت | مشخصه‌های کلیدی |
| --- | --- |
| چندهدفه | net45 / net461 / netstandard2.0 / netstandard2.1 / net8.0؛ بسته‌های افزونه netcoreapp3.1 → net11 را پوشش می‌دهند. |
| نام‌گذاری قوی | با `newlife.snk` امضا شده تا اسمبلی‌ها قابل بازسازی و جایگزینی باشند. |
| NativeAOT | بررسی‌های ایستا `IsAotCompatible`، پروژه `AotSmoke/` و ماتریس CI چند RID. |
| بسته ASP.NET Core | `NewLife.Redis.Extensions` با `AddRedisCaching` هم `IDistributedCache` و هم `FullRedis` را ثبت می‌کند. |
| DataProtection | `PersistKeysToRedis` کلیدهای محافظت از داده را در Redis نگه می‌دارد. |

</details>

## نقشه زیست‌بوم

NewLife یک زیست‌بوم لایه‌ای از پروژه‌های متن‌باز با نسخه‌بندی مستقل است. نقشه زیر عیناً در همه مخزن‌های NewLife استفاده می‌شود؛ هر پروژه به مخزن خود و بسته اصلی NuGet خود پیوند دارد.

| پروژه | کارکرد | دانلودها |
| --- | --- | --- |
| **پایه** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | ثبت لاگ، پیکربندی، حافظه نهان، شبکه، سریال‌سازی، زمان‌بندی و ردیابی APM. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | میان‌افزار داده: جدول‌های منفرد در مقیاس ده‌ها میلیارد ردیف، شاردینگ خودکار، تفکیک خواندن/نوشتن، بیش از 10 پایگاه داده. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | کتابخانه شبکه پرکارایی: 1.77M pps / 14.5 Gbps روی یک ماشین (TCP 1KB، 2026-10)، 4M اتصال TCP دیرپا. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | چارچوب ارتباط پروتکلی و RPC برای برنامه‌های کلاینت/سرور و دستگاه‌های IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | برنامه‌های .NET را به‌عنوان دیمن سیستم‌عامل نصب می‌کند: سرویس‌های Windows و systemd لینوکس. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | قالب‌های پروژه `dotnet new` برای پروژه‌های کنسول، وب، API، سرویس، داده و IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **داده و پیام‌رسانی** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | کلاینت Redis با تأخیر میکروثانیه‌ای، میلیون‌ها عملیات در ثانیه و صف‌های پیام داخلی. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | کلاینت RocketMQ کاملاً مدیریت‌شده برای Apache RocketMQ و Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | کلاینت و سرور MQTT، شامل اتصال به Alibaba Cloud IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | پایگاه داده هیبریدی به C#: نهفته یا شبکه‌ای، رابطه‌ای، سری زمانی، صف پیام و KV در یک بسته. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | درایور MySql و لایه کمکی ساخته‌شده روی پشته داده NewLife. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | درایور ADO.NET کاملاً مدیریت‌شده TDengine با انتقال‌های REST، WebSocket و RPC بومی، بدون وابستگی بومی. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | درایور ADO.NET کاملاً C# برای Presto/Trino بدون هیچ وابستگی شخص ثالث و با یکپارچگی ORM XCode. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **وب و توزیع‌شده** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | چارچوب سریع پلتفرم مدیریت: مجوزها، SSO، سرور OAuth و اسکلت‌بندی CRUD. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | نمونه فرانت‌اند جداشده برای Cube: بک‌اند WebAPI با Swagger به‌همراه کلاینت‌های React، Vue و Blazor. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | پلتفرم سرویس توزیع‌شده: مدیریت گره، APM، مرکز پیکربندی، رجیستری و مرکز انتشار. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | پلتفرم زمان‌بندی کارهای توزیع‌شده و داده بلادرنگ با شاردینگ، تلاش مجدد و پرکردن عقب‌افتاده. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **هوش مصنوعی و بینایی** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | کلاینت یکپارچه برای 46 ارائه‌دهنده LLM به‌همراه ChatAI، یک برنامه گفتگوی وب آماده اجرا. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | شالوده تصویرپردازی کاملاً مدیریت‌شده: مدل پیکسل، قراردادهای کدک، رسم و فراداده بدون هیچ وابستگی بومی. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | الگوریتم‌های بینایی: OCR، بارکد، تشخیص شیء و تشخیص چهره بر پایه NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | یادگیری ماشین جدولی برای .NET: جدول‌های پایگاه داده و برگه‌های Excel را به مدل‌های پیش‌بینی و طبقه‌بندی قابل استقرار تبدیل می‌کند. | — |
| **صنعتی و IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | کتابخانه استاندارد IoT که قراردادهای پروتکل و انتزاع‌های دستگاه را تعریف می‌کند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | پیاده‌سازی Modbus TCP/RTU/ASCII بر پایه NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | پروتکل PLC زیمنس بر پایه NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | پروتکل PLC Omron بر پایه NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | پروتکل PLC Mitsubishi Melsec بر پایه NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | درایور ارتباط PLC Schneider ساخته‌شده روی Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | کلاینت OPC برای دسترسی به داده صنعتی. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | پشته پروتکل اتوماسیون ساختمان BACnet. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | پروتکل گسترده‌باند کم‌مصرف LoRaWAN برای اتصال IoT در فواصل دور. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | پلتفرم IoT متن‌باز سبک با مدیریت گیت‌وی و دستگاه. | — |
| **تله‌ماتیک خودرو** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | پروتکل موقعیت‌یابی خودرو JT/T 808: بیش از 70 بدنه پیام، 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | پروتکل پلتفرم به پلتفرم JT/T 809 برای سازمان‌های حمل‌ونقل. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | ویدیوی درون‌خودرو JT/T 1078: تجزیه RTP، بازبسته‌بندی FLV/fMP4 و پخش زنده. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **مؤلفه‌های دامنه** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | یک بسته برای Excel، Word، PPT، PDF و بیش از 15 قالب سند. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | صدای چندپلتفرمی: کدک‌ها، ورودی/خروجی دستگاه، DSP، ظرف‌ها و پخش جریانی. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | کدک‌های ویدیو، قالب‌های ظرف، پردازش فریم و پخش جریانی. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | رابط یکپارچه روی Baidu، AMap، Tencent و Tianditu با ژئوکدینگ و تبدیل مختصات. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | مکانیابی جغرافیایی IPv4 با پایگاه داده نگاشت‌شده در حافظه به‌صورت آفلاین و API آنلاین به‌عنوان جایگزین. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | کتابخانه تشخیص تعطیلات چین و روزهای کاری جابه‌جاشده با داده سالانه داخلی و پشتیبانی از جشن‌های قمری، کاملاً آفلاین. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **ابزارها و محصولات** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | جعبه ابزار توسعه‌دهنده: شبکه، پورت سریال، رمزنگاری، عبارت باقاعده، Modbus و MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | افزونه‌های آزمون واحد: کلاس‌های پایه آزمون، آزمون‌های داده‌گرا و کمک‌تابع‌های تزریق وابستگی. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | سیستم مدیریت کد منبع Git خودمیزبان. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | هنگام اجرا از یک میزبان قدیمی، زمان اجرای .NET متناسب را به‌طور خودکار نصب می‌کند. | — |

> نشان‌ها بسته اصلی هر پروژه را نشان می‌دهند؛ بسته‌های پوسته، افزونه و ماهواره‌ای در صفحه‌های NuGet هر پروژه فهرست شده‌اند. بیش از 30 بسته که در اینجا فهرست نشده‌اند (FTP، افزونه‌های Office، درایورهای پروتکل و بیشتر) در [سازمان NewLifeX](https://github.com/NewLifeX) و در [newlifex.com](https://newlifex.com) در دسترس هستند.

## مستندات

**NewLife.Redis** دسترسی کامل چرخه عمر Redis را برای توسعه‌دهندگان .NET فراهم می‌کند:

- **پروتکل کامل**: RESP2 را پیاده‌سازی می‌کند، همه دستورهای جریان اصلی Redis 2.8 تا 7.x را پوشش می‌دهد و از همه ساختارهای داده پشتیبانی می‌کند: String / List / Hash / Set / Sorted Set / Stream / Geo / HyperLogLog.
- **صف‌های پیام**: صف ساده، **صف قابل اعتماد (RPOPLPUSH + معناشناسی Ack)**، صف تأخیری و صف چندگروه مصرف‌کننده Stream به‌صورت داخلی — آماده استفاده، بدون نیاز به بازسازی چرخ.
- **خوشه‌بندی و دسترس‌پذیری بالا**: پشتیبانی از Standalone / Master-Replica / Sentinel / Native Cluster با انتقال خودکار.
- **آداپترهای ارائه‌دهنده ابر**: پیکربندی و سازگارسازی تخصصی برای **Alibaba Cloud KVStore / Tencent Cloud Redis / Huawei Cloud DCS**، شامل حالت پروکسی، احراز هویت ACL، رمزنگاری SSL، قالب‌های احراز هویت ویژه و تفاوت‌های دیگر.
- **پیاده‌سازی‌های سازگار**: تشخیص خودکار Microsoft Garnet، kvrocks و دیگر سرورهای سازگار با Redis، با تنزل آبرومند و جایگزین‌های روشن وقتی ویژگی پشتیبانی نمی‌شود.
- **پشتیبانی گسترده از چارچوب‌ها**: یک بسته **.NET Framework 4.5 تا .NET 11+** را پوشش می‌دهد و برای کنترل صنعتی، دولتی، IoT و سناریوهای قدیمی مناسب است.

### راهنماها

- [نیازمندی‌ها (中文)](Doc/需求文档.md): چشم‌انداز، اهداف و نیازمندی‌های کارکردی
- [معماری (中文)](Doc/架构文档.md): لایه‌بندی، مؤلفه‌ها و تصمیم‌های کلیدی طراحی
- [فهرست ویژگی‌ها (中文)](Doc/功能清单.md): وضعیت پیاده‌سازی، آزمون و توضیحات هر ویژگی
- [تحلیل رقابتی (中文)](Doc/竞品分析.md): مقایسه با کلاینت‌های جریان اصلی Redis
- [سازگاری Garnet (中文)](Doc/Garnet兼容性.md): دامنه پشتیبانی‌شده و تنزل آبرومند
- [سازگاری AOT (中文)](Doc/AOT兼容性分析.md): دامنه NativeAOT و نتیجه‌های اندازه‌گیری‌شده
- [بومی‌سازی (中文)](Doc/多语言本地化.md): مدل پیام برای استثناها و لاگ‌ها
- [یکپارچه‌سازی RedisSwitch (中文)](Doc/RedisSwitch项目说明.md): ابزار جابه‌جایی Redis بدون قطعی
- [تحلیل تخصیص GC (中文)](Doc/dotMemory分析Redis的GC分配.md): اندازه‌گیری‌های dotMemory
- [سایت رسمی](https://newlifex.com/core/redis): صفحه مؤلفه و مستندات آنلاین

### پشتیبانی پروتکل و نسخه

#### پشتیبانی پروتکل RESP

| پروتکل | وضعیت | توضیح |
|----------|--------|-------------|
| RESP2 | ✅ کاملاً پشتیبانی می‌شود | Simple String / Error / Integer / Bulk String / Array |
| RESP3 | ✅ کاملاً پشتیبانی می‌شود | انواع Map / Set / Double / Boolean / Null / Blob Error، مذاکره‌شده از طریق دست‌دادن HELLO (Redis 6.0+) |

#### پشتیبانی ویژگی‌های نسخه Redis

| نسخه Redis | ویژگی‌های کلیدی | وضعیت |
|---------------|--------------|--------|
| 2.8 | دستورهای پایه، SCAN، HyperLogLog، Pub/Sub | ✅ کاملاً پشتیبانی می‌شود |
| 3.0 | Native Cluster، مسیریابی شارد CRC16 | ✅ کاملاً پشتیبانی می‌شود |
| 3.2 | داده مکانی GEO | ✅ کاملاً پشتیبانی می‌شود |
| 4.0 | حذف غیرهمزمان UNLINK، MODULE | 🔄 پشتیبانی جزئی |
| 5.0 | ساختار داده Stream (XADD/XREAD/XGROUP/XACK کامل) | ✅ کاملاً پشتیبانی می‌شود |
| 6.0 | کنترل دسترسی ACL، TLS/SSL، LMOVE، RESET | ✅ کاملاً پشتیبانی می‌شود |
| 6.2 | COPY، GETDEL، GETEX، GEOSEARCH | ✅ دستورهای هسته پشتیبانی می‌شوند |
| 7.0 | Functions (FCALL)، LMPOP/ZMPOP، Pub/Sub شاردشده | 🔄 برنامه‌ریزی‌شده |
| 7.2 | SSUBSCRIBE / SPUBLISH | 🔄 برنامه‌ریزی‌شده |

### معماری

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

توضیح کلاس‌های کلیدی:

| کلاس | نقش |
|-------|------|
| `Redis` | کلاینت هسته: استخر اتصال، انتقال خودکار چندگره‌ای، خط لوله، مدیریت پیکربندی |
| `FullRedis` | کلاینت پیشرفته: مسیریابی خوشه، پیشوند کلید، متدهای سازنده ساختارهای داده |
| `RedisClient` | واحد پروتکل RESP: اتصال TCP، رمزگذاری/رمزگشایی دستور (داخلی، مدیریت‌شده با استخر) |
| `RedisList<T>` و غیره | پوشش‌های عمومی ساختار داده با راهبرد رمزگذاری یکپارچه |
| `RedisReliableQueue<T>` | صف پیام قابل اعتماد (RPOPLPUSH + تأیید Ack) |
| `RedisStream<T>` | صف Stream (Redis 5.0+، حالت گروه مصرف‌کننده) |
| `IPacketEncoder` | راهبرد رمزگذاری/رمزگشایی قابل تعویض |

### نمونه‌های استفاده

هر نمونه زیر روی یک نمونه زنده `FullRedis` که در [شروع سریع](#شروع-سریع) ساخته می‌شود اجرا می‌شود.

<details>
<summary><b>عملیات پایه</b></summary>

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
<summary><b>ساختارهای داده</b></summary>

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

> توجه: نمونه پایه `Redis` تنها از عملیات KV پشتیبانی می‌کند. برای مجموعه‌های پیشرفته از `FullRedis` استفاده کنید.

</details>

<details>
<summary><b>خط لوله و دسته‌بندی خودکار</b></summary>

خط لوله به‌طور چشمگیری رفت‌وبرگشت‌های شبکه (RTT) را کاهش می‌دهد و گذردهی عملیات انبوه را بهبود می‌بخشد:

```csharp
// Explicit pipeline
rds.StartPipeline();
for (var i = 0; i < 1000; i++) rds.Set($"p:{i}", i);
var results = rds.StopPipeline(true);
```

**حالت خودکار** (توصیه‌شده برای تولید):

```csharp
rds.AutoPipeline = 100;    // Auto-commit when 100 write operations accumulate
rds.FullPipeline = true;   // Both reads and writes enter the pipeline (throughput-first scenarios)
```

</details>

<details>
<summary><b>صف‌های پیام</b></summary>

#### صف ساده

```csharp
var queue = rds.GetQueue<OrderMsg>("orders");

// Producer
queue.Add(new OrderMsg { OrderId = "12345", Amount = 99.9m });

// Consumer (blocking wait; timeout=0 means block indefinitely)
var msg = queue.TakeOne(timeout: 30);
```

#### صف قابل اعتماد (معناشناسی at-least-once)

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

#### صف تأخیری

```csharp
var delay = rds.GetDelayQueue<OrderMsg>("orders:delay");

// Available for consumption after 60 seconds
delay.Add(new OrderMsg { OrderId = "12345" }, delay: 60);

// Consume (auto-waits for due messages)
var msg = delay.TakeOne(timeout: 5);
```

#### صف Stream (Redis 5.0+، چندگروه مصرف‌کننده)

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
<summary><b>انتشار / اشتراک</b></summary>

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
<summary><b>خوشه‌بندی و دسترس‌پذیری بالا</b></summary>

#### انتقال خودکار چندآدرسی

```csharp
// Comma-separated addresses; auto-failover on network errors;
// switches back to the primary node after 60 seconds
var rds = new FullRedis("10.0.0.1:6379,10.0.0.2:6379,10.0.0.3:6379", "pass", 0)
{
    ShieldingTime = 10,   // Shield unavailable nodes for 10 seconds (default)
    Retry = 3,            // Retry count (default)
};
```

#### تشخیص خودکار حالت خوشه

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
<summary><b>آداپترهای ارائه‌دهنده ابر</b></summary>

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

**نکته‌های عمومی ارائه‌دهندگان ابر:**
- حالت پروکسی ابر عمومی: `AutoDetect = false` را (پیش‌فرض) نگه دارید تا از تشخیص خودکار گره‌های داخلی جلوگیری شود
- سهمیه اتصال: هر ارائه‌دهنده ابر و هر اندازه نمونه محدودیت اتصال دارد؛ پارامتر `Max` استخر را متناسب تنظیم کنید
- TCP keepalive: Huawei Cloud به‌طور پیش‌فرض مهلت بیکاری TCP 300 ثانیه‌ای دارد؛ `Timeout` را کمتر از آن مقدار تنظیم کنید و به‌طور دوره‌ای PING بزنید

</details>

<details>
<summary><b>سریال‌سازی و کدگذارها</b></summary>

کدگذار پیش‌فرض: `RedisJsonEncoder` (میزبان JSON توکار)، آماده استفاده بدون تنظیم اضافه.

```csharp
// Inspect current JSON configuration
var jsonHost = RedisJsonEncoder.GetJsonHost();

// Switch to a custom encoder (e.g., MessagePack)
rds.Encoder = new MyMessagePackEncoder();
```

انواع ابتدایی (`String` / `Int32` / `Int64` / `Double` / `Boolean`) برای بیشترین کارایی مستقیماً و بدون عبور از JSON سریال‌سازی می‌شوند.

</details>

<details>
<summary><b>امنیت و احراز هویت</b></summary>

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
<summary><b>قابلیت مشاهده</b></summary>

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
<summary><b>بسته‌های افزونه</b></summary>

`NewLife.Redis.Extensions` یکپارچگی عمیق با ASP.NET Core ارائه می‌دهد:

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
<summary><b>سازگاری Garnet</b></summary>

NewLife.Redis به‌طور کامل از سرور سازگار با Redis و پرکارایی [Garnet](https://github.com/microsoft/garnet) مایکروسافت پشتیبانی می‌کند، با تشخیص خودکار و تنزل آبرومند.

```csharp
var redis = new FullRedis("127.0.0.1:7000", null, 0);

// Auto-detect server type
if (redis.IsGarnet)
    Console.WriteLine("Connected to Garnet server");

Console.WriteLine($"Server type: {redis.ServerType}");  // Redis / Garnet / Unknown
Console.WriteLine($"Server version: {redis.Version}");
```

| ویژگی | وضعیت پشتیبانی Garnet |
|---------|----------------------|
| String / List / Hash / Set / Sorted Set | ✅ کاملاً پشتیبانی می‌شود |
| HyperLogLog / Geo | ✅ کاملاً پشتیبانی می‌شود |
| Pub/Sub / تراکنش‌ها / اسکریپت‌های Lua | ✅ کاملاً پشتیبانی می‌شود |
| Pipeline | ✅ کاملاً پشتیبانی می‌شود |
| `RedisQueue<T>` / `RedisDelayQueue<T>` | ✅ کاملاً پشتیبانی می‌شود |
| `RedisReliableQueue<T>` | ✅ کاملاً پشتیبانی می‌شود |
| `RedisStream<T>` | ❌ Garnet هنوز از Stream پشتیبانی نمی‌کند؛ به‌طور خودکار `NotSupportedException` با جایگزین‌های پیشنهادی پرتاب می‌شود |

بنگرید به: [مستندات سازگاری Garnet (中文)](Doc/Garnet兼容性.md)

</details>

### مرجع

<details>
<summary><b>وضعیت تکمیل ویژگی‌ها</b></summary>

> راهنما: ✅ تکمیل‌شده | 🔄 برنامه‌ریزی‌شده | ❌ صراحتاً برنامه‌ریزی‌نشده

#### ساختارهای داده

| ساختار | وضعیت | توضیح |
|-----------|--------|-------------|
| String KV + دسته‌ای | ✅ | MGET/MSET/INCR/APPEND/GETRANGE و غیره. |
| List | ✅ | LPUSH/RPOP/LRANGE/LMOVE و غیره. |
| Hash | ✅ | HGET/HSET/HMGET/HSCAN و غیره. |
| Set | ✅ | SADD/SMEMBERS/SUNION/SDIFF و غیره. |
| Sorted Set | ✅ | ZADD/ZRANGE/ZPOPMIN/ZSCAN و غیره. |
| Stream | ✅ | XADD/XREAD/XGROUP/XACK کامل |
| Geo | ✅ | GEOADD/GEODIST/GEOSEARCH و غیره. |
| HyperLogLog | ✅ | PFADD/PFCOUNT/PFMERGE |
| Bitmap / Bitfield | 🔄 | SETBIT/BITCOUNT/BITFIELD |

#### صف‌های پیام

| نوع صف | وضعیت | معناشناسی تحویل |
|------------|--------|-------------------|
| `RedisQueue<T>` | ✅ | حداکثر یک‌بار |
| `RedisReliableQueue<T>` | ✅ | حداقل یک‌بار (RPOPLPUSH + Ack) |
| `RedisDelayQueue<T>` | ✅ | تحویل تأخیری (Sorted Set) |
| `RedisStream<T>` | ✅ | مرتب + گروه مصرف‌کننده + XACK |
| `MultipleConsumerGroupsQueue<T>` | ✅ | انتشار چندگروه مصرف‌کننده |
| `PubSub` + `RedisEventBus` | ✅ | ارسال بلادرنگ |
| قفل توزیع‌شده RedLock | 🔄 | الگوریتم Redlock چندنمونه‌ای |

#### پشتیبانی خوشه

| حالت | وضعیت |
|------|--------|
| Standalone | ✅ |
| تکرار Master-Replica | ✅ |
| Sentinel | ✅ |
| Native Cluster | ✅ |
| سازگاری خودکار kvrocks | ✅ |
| تشخیص خودکار Garnet | ✅ |
| تشخیص خودکار Valkey | ✅ |

#### پروتکل و ویژگی‌های پیشرفته

| ویژگی | وضعیت |
|---------|--------|
| پشتیبانی کامل RESP2 | ✅ |
| RESP3 | ✅ |
| SSL/TLS | ✅ |
| احراز هویت ACL | ✅ |
| تراکنش‌های MULTI/EXEC/WATCH | ✅ |
| اسکریپت‌های Lua EVAL/EVALSHA | ✅ |
| Redis Functions | 🔄 برنامه‌ریزی‌شده |
| خط لوله (صریح + خودکار) | ✅ |
| اشتراک الگو PSUBSCRIBE | 🔄 |
| حذف غیرهمزمان UNLINK | 🔄 |

</details>

<details>
<summary><b>محک‌های عملکرد</b></summary>

محک داخلی در کد منبع (`Samples/Benchmark`)، نتیجه‌های معمول (40 پردازنده منطقی، Redis 7.0 محلی):

```
Write 400,000 items | 4 threads  | ~576,368 ops/s
Read  800,000 items | 8 threads  | ~647,249 ops/s
Delete 800,000 items | 8 threads | ~1,011,378 ops/s
Batch Write (pipeline) | 4 threads | ~1,800,000 ops/s
```

اجرای دستی محک:

```csharp
rds.Bench(rand: true, batch: 100);  // Random keys + batch optimization
```

> کارایی واقعی تحت تأثیر RTT شبکه / اندازه مقدار / پیچیدگی سریال‌سازی است. توصیه می‌شود مقادیر منفرد بین 1–1.4KB بمانند.

</details>

<details>
<summary><b>بهترین شیوه‌ها</b></summary>

- **بازاستفاده تک‌نمونه**: `FullRedis` استخر اتصال داخلی دارد؛ اکیداً توصیه می‌شود یک نمونه برای تمام عمر برنامه استفاده شود — هر بار `new` نکنید
- **طراحی کلید**: از `:` به‌عنوان جداکننده سلسله‌مراتبی استفاده کنید، مثلاً `user:1001:profile`؛ در تولید برای جداسازی فضای نام از `Prefix` بهره ببرید
- **اولویت عملیات دسته‌ای**: `GetAll/SetAll` را به حلقه عملیات تک‌کلیدی ترجیح دهید؛ از `AutoPipeline` برای ادغام خودکار عملیات نوشتن استفاده کنید
- **اندازه مقدار**: مقادیر را در 1–2KB نگه دارید؛ اشیای بزرگ را تقسیم / فشرده کنید یا از Hash برای ذخیره سطح فیلد استفاده کنید
- **مصرف قابل اعتماد**: در تولید به‌جای List ساده از `RedisReliableQueue<T>` استفاده کنید تا پیام از دست نرود
- **ارائه‌دهندگان ابر**: در ابرهای عمومی `AutoDetect = false` را نگه دارید تا از مشکل آدرس گره‌های داخلی جلوگیری شود
- **پایش**: در تولید آمار `Counter` را فعال کنید؛ `ClientLog` را فقط هنگام اشکال‌زدایی فعال کنید تا سربار لاگ در مسیر داغ حذف شود
- **SSL**: در ابرهای عمومی و محیط‌های تولید انتقال رمزنگاری‌شده TLS را فعال کنید

</details>

<details>
<summary><b>پرسش‌های متداول</b></summary>

**پ: آیا از شاردینگ Redis Cluster پشتیبانی می‌شود؟**
پاسخ: بله. `FullRedis` با `AutoDetect=true` حالت Cluster را خودکار تشخیص می‌دهد. مسیریابی CRC16 و تغییرمسیرهای MOVED/ASK همگی پیاده‌سازی شده‌اند. برای حالت پروکسی ابر عمومی، `AutoDetect=false` پیش‌فرض را نگه دارید.

**پ: در مقایسه با StackExchange.Redis چگونه است؟**
پاسخ: NewLife.Redis از مدل استخر اتصال (در برابر چندگانه‌سازی StackExchange) استفاده می‌کند تا رفتار اتصال شهودی‌تر باشد. پوشش‌های صف پیام داخلی (صف قابل اعتماد / صف تأخیری) یک تمایز کلیدی است. همچنین از .NET Framework 4.5 پشتیبانی می‌کند. [تحلیل رقابتی (中文)](Doc/竞品分析.md) را ببینید.

**پ: پرس‌وجوهای کند ناشی از مقادیر بزرگ را چگونه مدیریت کنیم؟**
پاسخ: تقسیم ساختار داده (مثلاً Hash به‌ازای هر فیلد) + خواندن/نوشتن دسته‌ای + کدگذار دودویی + کنترل `MaxMessageSize` (محدودیت پیش‌فرض 1MB).

**پ: اگر استخر اتصال تمام شود چه می‌شود؟**
پاسخ: حداکثر پیش‌فرض 100,000 اتصال است؛ بارهای عادی آن را تمام نمی‌کنند. استخر از طریق `Redis.PoolConfig` (`RedisPoolConfig`) قابل پیکربندی است: حداقل بیکار / حداکثر ظرفیت / زمان پاک‌سازی بیکار / حداکثر عمر / مهلت انتظار قرض. اتصالاتی که بیش از `IdleTime` بیکار بوده‌اند هنگام قرض گرفتن به‌صورت فعال با PING بررسی می‌شوند؛ برای سناریوهای جابه‌جایی master-slave یا به‌روزرسانی چرخشی پروکسی، `MaxLifetime` را کمتر کنید تا اتصال‌ها سریع‌تر بازیافت شوند. اگر مهلت انتظار می‌بینید، نشت اتصال (نبود `Dispose`) یا عملیاتی که اتصال را بیش از حد طولانی نگه می‌دارد را بررسی کنید.

**پ: چرا اتصال‌ها در Alibaba Cloud / Tencent Cloud شکست می‌خورند؟**
پاسخ: بررسی کنید: ① آیا `AutoDetect` روی `false` است (پیش‌فرض درست)؟ ② آیا قالب احراز هویت درست است (Tencent Cloud نیاز به `username=instanceId` دارد)؟ ③ آیا گروه امنیتی شبکه / فهرست سفید IP کلاینت را مجاز می‌کند؟ ④ آیا نسخه خوشه‌ای استفاده از SELECT برای تغییر پایگاه داده را ممنوع می‌کند؟

**پ: آیا Garnet از همه ویژگی‌ها پشتیبانی می‌کند؟**
پاسخ: عملیات پایه، List/Hash/Set/ZSet/HLL/Geo و صف‌ها همگی پشتیبانی می‌شوند. Stream هنوز پشتیبانی نمی‌شود و به‌طور خودکار `NotSupportedException` با پیشنهاد استفاده از `RedisQueue<T>` به‌عنوان جایگزین پرتاب می‌شود.

</details>

<details>
<summary><b>نقشه راه</b></summary>

- [x] ~~پشتیبانی پروتکل RESP3~~ (تکمیل‌شده)
- [ ] Redis Functions (FCALL/FUNCTION، جایگزین اسکریپت‌های Lua)
- [ ] LMPOP / ZMPOP (برداشت دسته‌ای Redis 7.0)
- [ ] قفل توزیع‌شده چندنمونه‌ای RedLock
- [ ] عملیات Bitmap / Bitfield
- [ ] پیاده‌سازی کامل اشتراک الگو PSUBSCRIBE
- [ ] حذف غیرهمزمان UNLINK
- [ ] آداپتر خروجی متریک Prometheus
- [x] افزونه Alibaba Cloud Tair (پشتیبانی TairString / TairHash / TairZSet)
- [ ] آداپتر نگاشت آدرس گره نسخه خوشه‌ای Huawei Cloud DCS
- [x] ~~Pub/Sub~~ (تکمیل‌شده)
- [x] ~~چندگروه مصرف‌کننده RedisStream~~ (تکمیل‌شده)
- [x] ~~تشخیص نوع سرور Garnet~~ (تکمیل‌شده)

بازخورد و درخواست ویژگی از طریق Issue / PR پذیرفته می‌شود.

</details>

<details>
<summary><b>مقایسه رقابتی</b></summary>

| قابلیت | NewLife.Redis | StackExchange.Redis | FreeRedis | یادداشت |
|------------|--------------|---------------------|-----------|-------|
| .NET Framework 4.5 | ✅ | ❌ (4.6.1+) | ❌ | حیاتی برای سیستم‌های قدیمی صنعتی/دولتی |
| مدل اتصال | استخر اتصال | چندگانه‌سازی (Multiplexing) | استخر اتصال | هرکدام موارد کاربرد خود را دارند |
| پوشش دستورها | ~98% | ~95% | ~98% | همه دستورهای مستندشده به‌جز موارد صراحتاً برنامه‌ریزی‌نشده |
| پوشش‌های صف پیام داخلی | ✅ کامل | ❌ | 🔄 جزئی | صف‌های قابل اعتماد/تأخیری متمایز |
| سریال‌سازی داخلی | ✅ | ❌ دستی | ❌ دستی | کدهای تکراری را کاهش می‌دهد |
| آداپترهای تخصصی ارائه‌دهنده ابر | ✅ (Alibaba/Tencent/Huawei) | عمومی | عمومی | مستندات اختصاصی |
| آداپتر صریح Garnet | ✅ | ❌ | ❌ | تشخیص نوع + تنزل آبرومند |
| آداپتر kvrocks | ✅ | ❌ | ❌ | تشخیص خودکار |
| تشخیص خودکار Valkey | ✅ | ❌ | ❌ | INFO `server=valkey` / `valkey_version` |
| ردیابی APM | ITracer + ActivitySource (net8.0+) | ActivitySource | ❌ | یکپارچگی بومی OpenTelemetry |
| RESP3 | ✅ | ✅ | ✅ | تأییدشده با مجموعه آزمون RESP3 |

برای جزئیات [سند تحلیل رقابتی (中文)](Doc/竞品分析.md) را ببینید.

</details>

### یادداشت‌های انتشار

- [ChangeLog.md](ChangeLog.md): تاریخچه نسخه‌ها (چینی)
- [ChangeLog.en.md](ChangeLog.en.md): تاریخچه نسخه‌ها (انگلیسی)

## مشارکت

### ساخت و آزمون

```bash
dotnet build NewLife.Redis/NewLife.Redis.csproj -c Release
dotnet test XUnitTest -c Release
```

- آزمون‌های یکپارچه‌سازی به Redis زنده نیاز دارند: `REDIS_CONNECTION` را تنظیم کنید یا یکی روی `127.0.0.1:6379` اجرا کنید؛ در غیر این صورت آزمون‌های دارای نشان `[RedisFact]` / `[RedisTopologyFact]` به‌طور خودکار نادیده گرفته می‌شوند.
- آزمون دود NativeAOT: `AotSmoke/`، CI در `.github/workflows/aot.yml`.
- محک‌های عملکرد: `Samples/Benchmark`.

### ساختار مخزن

| پوشه | توضیح |
| --- | --- |
| `NewLife.Redis/` | کدهای منبع کلاینت: استخر اتصال، کدک RESP، ساختارهای داده و صف‌ها |
| `NewLife.Redis.Extensions/` | یکپارچه‌سازی ASP.NET Core: `IDistributedCache`، DI و محافظت از داده |
| `NewLife.Extensions.Caching.Redis/` | بسته سازگاری افزونه حافظه نهان قدیمی |
| `XUnitTest/` | مجموعه آزمون xUnit (net11.0) |
| `AotSmoke/` | پروژه آزمون دود NativeAOT |
| `Samples/` | نمونه‌های Benchmark، WebDemo، QueueDemo، RedisSwitch و نمونه‌های دود موبایل |
| `Doc/` | نیازمندی‌ها، معماری، فهرست ویژگی‌ها و سندهای موضوعی |

### انتشار

یک برچسب با پیشوند `v` (برای نمونه `v7.0.2026.1024`) را push کنید تا `.github/workflows/publish.yml` فعال شود. این گردش‌کار `NewLife.Redis` و `NewLife.Redis.Extensions` را بسته‌بندی می‌کند، آن‌ها را در NuGet.org و GitHub Packages منتشر می‌کند و یک GitHub Release می‌سازد که یادداشت‌هایش از بخش متناظر `ChangeLog.md` گرفته می‌شود؛ اجرای دستی فقط بسته‌ها را منتشر می‌کند.

### بازخورد

1. پیش از ارسال مطمئن شوید `dotnet build` و آزمون‌های مرتبط موفق می‌شوند و سبک کد و قراردادهای commit مخزن را رعایت کنید
2. PRها: تغییرات را کمینه نگه دارید، توضیحات و توصیف آزمون‌های لازم را اضافه کنید
3. Issueها: نسخه، محیط اجرا و سناریوی بازتولید حداقلی را ارائه دهید

جامعه: گروه‌های QQ 1600800 / 1600838؛ GitHub Discussions / Issues.

## تیم

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

تیم NewLife در سال 2002 بنیان‌گذاری شد و بیش از دو دهه را در زیست‌بوم .NET و IoT گذرانده است؛ نزدیک به 100 پروژه متن‌باز (که 44 از آن‌ها هسته این نقشه هستند) را نگهداری می‌کند و راه‌حل‌های یکپارچه نرم‌افزاری و سخت‌افزاری برای صنایع برق، لجستیک، بهداشت و درمان، کنترل صنعتی و اینترنت ارائه می‌دهد. شعار ما این است: «دانش ارشدیت نمی‌شناسد — تسلط، احترام می‌آورد».

مؤلفه‌های متن‌باز <!--nuget-total:start-->6.48M<!--nuget-total:end--> بار از NuGet دانلود شده‌اند (در کل زیست‌بوم، تا 2026-10).

وب‌سایت: https://newlifex.com · سازمان متن‌باز: https://github.com/NewLifeX

<details>
<summary>حساب رسمی WeChat: 智能大石头 (برای دنبال‌کردن اسکن کنید)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## مجوز

مجوز MIT. استفاده تجاری / تغییر / بازتوزیع آزاد است (نیازی به مجوز اضافی نیست). فقط اعلان حق نسخه‌برداری را حفظ کنید.

> اگر این سند مورد استفاده شما را پوشش نمی‌دهد، با خیال راحت یک Issue ثبت کنید — بیایید مستندات را با هم بهتر کنیم!
