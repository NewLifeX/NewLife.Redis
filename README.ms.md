# NewLife.Redis — Komponen Klien Redis Berprestasi Tinggi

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md)
<!-- lang:end -->

`NewLife.Redis` ialah komponen klien Redis .NET yang **berprestasi tinggi / daya pemprosesan tinggi / mudah disepadukan**, dibina oleh pasukan NewLife. Sejak 2017, ia telah berjalan dengan stabil pada beberapa platform pengeluaran yang mengendalikan berbilion rekod dan konkurensi tinggi, memproses **80+ bilion** panggilan arahan setiap hari.

> 📖 Dokumentasi Penuh: [Keperluan (中文)](Doc/需求文档.md) | [Seni Bina (中文)](Doc/架构文档.md) | [Senarai Ciri (中文)](Doc/功能清单.md) | [Analisis Persaingan (中文)](Doc/竞品分析.md) | [Keserasian Garnet (中文)](Doc/Garnet兼容性.md) | [Keserasian AOT (中文)](Doc/AOT兼容性分析.md)

> ⚠️ Terjemahan ini mungkin ketinggalan zaman; [English README](README.md) ialah versi muktamad.

**Kandungan**: [Mula Pantas](#mula-pantas) · [Ciri-ciri Utama](#ciri-ciri-utama) · [Peta Ekosistem](#peta-ekosistem) · [Dokumentasi](#dokumentasi) · [Menyumbang](#menyumbang) · [Pasukan](#pasukan) · [Lesen](#lesen)

## Mula Pantas

### Pemasangan

```bash
# Stable release
dotnet add package NewLife.Redis
# ASP.NET Core extensions
dotnet add package NewLife.Redis.Extensions
# Development release (includes prereleases)
dotnet add package NewLife.Redis --prerelease
```

### Penggunaan asas

**Disyorkan: singleton, selamat benang, guna semula sepanjang hayat aplikasi:**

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

**Mod rentetan sambungan (disyorkan untuk pusat konfigurasi):**

```csharp
var rds = FullRedis.Create("server=127.0.0.1:6379;password=pass;db=0;timeout=3000");
```

### Sokongan platform

| Item | Liputan |
| --- | --- |
| Rangka kerja sasaran | Satu pakej: net45, net461, netstandard2.0, netstandard2.1, net8.0; sambungan menambah netcoreapp3.1 → net11 |
| OS dan seni bina | Windows, Linux, macOS, Android, iOS; x64, arm64, loongarch64, riscv64, s390x |
| NativeAOT | `net8.0` disertakan dengan semakan `IsAotCompatible`; `AotSmoke/` serta matriks smoke CI meliputi win-x64 / linux-x64 / linux-arm64 / linux-la64 (LA64 melalui QEMU), manakala RID win-arm64, macOS dan musl dikompil secara asli. linux-x64 dan win-x64 ialah gerbang penyekat, yang lain dalam pemerhatian. Nota: JIT menggunakan System.Text.Json dan NativeAOT menggunakan FastJson, jadi teks JSON objek kompleks mungkin berbeza — lihat [Keserasian AOT](Doc/AOT兼容性分析.md) |

## Ciri-ciri Utama

<details>
<summary><b>Enjin Teras</b> (7)</summary>

| Ciri | Ciri-ciri utama |
| --- | --- |
| Terbukti pada skala besar | 200+ instans Redis dalam pengeluaran, dengan puncak harian 100 juta+ tulisan objek perniagaan dan 80 bilion+ panggilan arahan. |
| Kependaman rendah | Satu pusingan pergi-balik Get/Set mengambil masa 200–600µs termasuk rangkaian. |
| Daya pemprosesan tinggi | Kolam sambungan terbina dalam (sehingga 100,000 serentak) dengan penghurai RESP segerak dan pengelompokan auto-pipeline pilihan. |
| Cuba semula automatik dan kegagalan alih berbilang alamat | Senarai nod dipisahkan koma, kegagalan alih pantas pada ralat rangkaian dan tetingkap perlindungan 10 saat secara lalai. |
| Pengekod boleh pasang | JSON secara lalai (`RedisJsonEncoder`), boleh diperluas kepada serialisasi binari melalui `IPacketEncoder`. |
| Penjejakan APM | Penjejakan teragih `ITracer` serta pembilang prestasi `PerfCounter`. |
| Tiada kebergantungan berat | Hanya ekosistem NewLife (pengelogan, konfigurasi, serialisasi, keselamatan) di atas BCL. |

</details>

<details>
<summary><b>Struktur Data</b> (10)</summary>

| Struktur | Ciri-ciri utama |
| --- | --- |
| String KV + kelompok | MGET / MSET / INCR / APPEND / GETRANGE dan seumpamanya. |
| List | LPUSH / RPOP / LRANGE / LMOVE. |
| Hash | HGET / HSET / HMGET / HSCAN. |
| Set | SADD / SMEMBERS / SUNION / SDIFF. |
| Sorted Set | ZADD / ZRANGE / ZPOPMIN / ZSCAN. |
| Stack | Pembalut LIFO di atas List. |
| Stream | XADD / XREAD / XGROUP / XACK penuh. |
| Geo | GEOADD / GEODIST / GEOSEARCH. |
| HyperLogLog | PFADD / PFCOUNT / PFMERGE. |
| Bitmap / Bitfield | SETBIT / BITCOUNT / BITFIELD (dirancang). |

</details>

<details>
<summary><b>Baris Gilir Mesej dan Pub/Sub</b> (7)</summary>

| Jenis | Ciri-ciri utama |
| --- | --- |
| `RedisQueue<T>` | Baris gilir ringkas dengan penghantaran paling banyak sekali. |
| `RedisReliableQueue<T>` | Penghantaran sekurang-kurangnya sekali dengan RPOPLPUSH + gulung balik Ack. |
| `RedisDelayQueue<T>` | Penghantaran tertunda disokong oleh Sorted Set. |
| `RedisStream<T>` | Strim tersusun dengan kumpulan pengguna dan XACK. |
| `MultipleConsumerGroupsQueue<T>` | Siaran kepada berbilang kumpulan pengguna. |
| `PubSub` + `RedisEventBus` | Terbit/langgan masa nyata. |
| Kunci teragih RedLock | Algoritma Redlock berbilang instans (dalam proses). |

</details>

<details>
<summary><b>Pengelompokan dan Ketersediaan Tinggi</b> (7)</summary>

| Mod | Ciri-ciri utama |
| --- | --- |
| Standalone | Sambungan instans tunggal terus dengan penggunaan sumber minimum. |
| Replikasi Master-Replica | Pemisahan baca/tulis dan kegagalan alih. |
| Sentinel | Penemuan Sentinel dengan pertukaran induk automatik. |
| Native Cluster | Penghalaan slot CRC16 dengan ubah hala MOVED / ASK. |
| kvrocks | Menyesuaikan secara automatik kepada enjin storan kvrocks. |
| Garnet | Mengesan Microsoft Garnet secara automatik dan menurun dengan baik apabila ciri tiada. |
| Valkey | Dikesan daripada INFO pelayan. |

</details>

<details>
<summary><b>Keserasian Protokol dan Pelayan</b> (7)</summary>

| Keupayaan | Ciri-ciri utama |
| --- | --- |
| RESP2 | String ringkas, ralat, integer, string pukal dan tatasusunan dilaksanakan sepenuhnya. |
| RESP3 | Map / Set / Double / Boolean / Null / Blob Error, dirunding melalui jabat tangan HELLO (Redis 6.0+). |
| Redis 2.8 – 7.x | Arahan arus perdana setiap versi, termasuk COPY / GETDEL / GETEX / GEOSEARCH dari 6.2. |
| Pengesahan ACL | Pengesahan nama pengguna serta kata laluan Redis 6.0+. |
| Transaksi | MULTI / EXEC / WATCH. |
| Skrip Lua | EVAL / EVALSHA. |
| Redis Functions | FCALL / FUNCTION (dirancang). |

</details>

<details>
<summary><b>Awan, Keselamatan dan Kebolehmerhatian</b> (8)</summary>

| Keupayaan | Ciri-ciri utama |
| --- | --- |
| Alibaba Cloud KVStore / Tair | Edisi standard, ACL, SSL dan panduan mod proksi serta struktur Tair (TairString / TairHash / TairZSet). |
| Tencent Cloud Redis | Menggunakan ID instans sebagai nama pengguna (`instanceId:password`). |
| Huawei Cloud DCS | Perbezaan edisi induk/standby, SSL dan kelompok (tiada SELECT dalam mod kelompok). |
| TLS/SSL | Versi protokol boleh dikonfigurasi dan TLS bersama dengan sijil klien. |
| Pengelogan berstruktur | Log komponen (`Log`) dan log peringkat protokol (`ClientLog`). |
| Pembilang prestasi | `PerfCounter` melaporkan ops/s, kependaman dan kadar ralat. |
| Penjejakan APM | Span `ITracer` di merata tempat serta `ActivitySource` (net8.0+) untuk OpenTelemetry. |
| Perlindungan rentetan sambungan | `ProtectedKey` menyahsulit kata laluan yang tertanam dalam rentetan sambungan. |

</details>

<details>
<summary><b>Platform dan Integrasi</b> (5)</summary>

| Keupayaan | Ciri-ciri utama |
| --- | --- |
| Berbilang sasaran | net45 / net461 / netstandard2.0 / netstandard2.1 / net8.0; pakej sambungan meliputi netcoreapp3.1 → net11. |
| Penamaan kuat | Ditandatangani dengan `newlife.snk` supaya assembly boleh dibina semula dan diganti. |
| NativeAOT | Semakan statik `IsAotCompatible`, projek `AotSmoke/` dan matriks CI berbilang RID. |
| Pakej ASP.NET Core | `NewLife.Redis.Extensions` mendaftarkan `IDistributedCache` dan `FullRedis` melalui `AddRedisCaching`. |
| DataProtection | `PersistKeysToRedis` menyimpan kunci perlindungan data dalam Redis. |

</details>

## Peta Ekosistem

NewLife ialah ekosistem berlapis yang terdiri daripada projek sumber terbuka berversi secara bebas. Peta di bawah dikongsi secara verbatim oleh setiap repositori NewLife; setiap projek memaut ke repositorinya dan pakej NuGet utamanya.

| Projek | Fungsi | Muat Turun |
| --- | --- | --- |
| **Asas** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Pengelogan, konfigurasi, cache, rangkaian, serialisasi, penjadualan dan penjejakan APM. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Middleware data: jadual tunggal pada skala puluhan bilion, penserpihan automatik, pemisahan baca-tulis, 10+ pangkalan data. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Pustaka rangkaian berprestasi tinggi: 1.77 juta pps / 14.5 Gbps pada satu mesin (TCP 1KB, 2026-10), 4 juta sambungan TCP jangka panjang. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Komunikasi protokol dan rangka kerja RPC untuk aplikasi klien/pelayan dan peranti IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Memasang aplikasi .NET sebagai daemon OS: perkhidmatan Windows dan systemd Linux. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Templat projek `dotnet new` untuk projek konsol, web, API, perkhidmatan, data dan IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Data & Pemesejan** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Klien Redis dengan kependaman mikrosaat, berjuta operasi/s dan baris gilir mesej terbina dalam. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Klien RocketMQ terurus sepenuhnya untuk Apache RocketMQ dan Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Klien dan pelayan MQTT, termasuk kesambungan Alibaba Cloud IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Pangkalan data hibrid dalam C#: terbenam atau berangkaian, relasional, siri masa, baris gilir mesej dan KV dalam satu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Pemacu MySql dan lapisan pembantu yang dibina di atas timbunan data NewLife. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Pemacu ADO.NET TDengine terurus sepenuhnya dengan pengangkutan REST, WebSocket dan RPC asli, tanpa kebergantungan asli. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Pemacu ADO.NET Presto/Trino C# tulen tanpa kebergantungan pihak ketiga dan integrasi ORM XCode. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web & Teragih** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Rangka kerja platform pentadbir pantas: kebenaran, SSO, pelayan OAuth dan perancah CRUD. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Contoh bahagian hadapan terpisah untuk Cube: bahagian belakang WebAPI dengan Swagger serta klien React, Vue dan Blazor. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Platform perkhidmatan teragih: pengurusan nod, APM, pusat konfigurasi, pendaftaran dan pusat pelepasan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Platform penjadualan tugas teragih dan data masa nyata dengan penserpihan, cubaan semula dan backfill. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI & Penglihatan** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Klien bersatu untuk 46 penyedia LLM serta ChatAI, aplikasi sembang web sedia guna. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Asas pengimejan terurus sepenuhnya: model piksel, kontrak codec, lukisan dan metadata tanpa kebergantungan asli. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Algoritma penglihatan: OCR, kod bar, pengesanan objek dan pengecaman wajah di atas NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Pembelajaran mesin jadual untuk .NET: tukar jadual pangkalan data dan helaian Excel menjadi model ramalan dan pengelasan yang boleh diguna pakai. | — |
| **Industri & IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Pustaka piawai IoT yang mentakrifkan kontrak protokol dan abstraksi peranti. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Pelaksanaan Modbus TCP/RTU/ASCII di atas NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Protokol PLC Siemens di atas NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Protokol PLC Omron di atas NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Protokol PLC Mitsubishi Melsec di atas NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Pemacu komunikasi PLC Schneider yang dibina di atas Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Klien OPC untuk capaian data industri. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Timbunan protokol automasi bangunan BACnet. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Protokol luas kawasan berkuasa rendah LoRaWAN untuk kesambungan IoT jarak jauh. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Platform IoT sumber terbuka ringan dengan pengurusan gerbang dan peranti. | — |
| **Telematik Kenderaan** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Protokol kedudukan kenderaan JT/T 808: 70+ badan mesej, 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Protokol platform-ke-platform JT/T 809 untuk pihak berkuasa pengangkutan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Video dalam kenderaan JT/T 1078: penghuraian RTP, remux FLV/fMP4 dan penstriman langsung. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Komponen Domain** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Satu pakej untuk Excel, Word, PPT, PDF dan 15+ format dokumen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Audio merentas platform: codec, I/O peranti, DSP, kontena dan penstriman. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Codec video, format kontena, pemprosesan bingkai dan penstriman. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Antara muka bersatu untuk Baidu, AMap, Tencent dan Tianditu dengan geokod dan penukaran koordinat. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Geolokasi IPv4 dengan pangkalan data terpeta memori luar talian dan API dalam talian sebagai sandaran. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Pustaka pengenalpastian cuti China dan hari bekerja larasan dengan data tahunan terbina dalam dan sokongan perayaan lunar, sepenuhnya luar talian. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Alat & Produk** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Kotak alat pembangun: rangkaian, port bersiri, kripto, regex, Modbus dan MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Sambungan ujian unit: kelas asas ujian, ujian dipacu data dan pembantu suntikan kebergantungan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Sistem pengurusan kod sumber Git yang dihoskan sendiri. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Memasang runtime .NET yang sepadan secara automatik apabila dilancarkan daripada hos lama. | — |

> Lencana menunjukkan pakej utama setiap projek; pakej tema, sambungan dan satelit disenaraikan pada halaman NuGet masing-masing. 30+ pakej yang tidak disenaraikan di sini (FTP, sambungan Office, pemacu protokol dan banyak lagi) tersedia di bawah [organisasi NewLifeX](https://github.com/NewLifeX) dan di [newlifex.com](https://newlifex.com).

## Dokumentasi

**NewLife.Redis** menyediakan pembangun .NET akses Redis kitaran hayat penuh:

- **Protokol Lengkap**: Melaksanakan RESP2, meliputi semua arahan arus perdana daripada Redis 2.8 hingga 7.x, menyokong semua struktur data: String / List / Hash / Set / Sorted Set / Stream / Geo / HyperLogLog.
- **Baris Gilir Mesej**: Baris gilir ringkas terbina dalam, **baris gilir boleh dipercayai (RPOPLPUSH + semantik Ack)**, baris gilir tertunda, dan baris gilir kumpulan berbilang pengguna Stream — sedia guna, tidak perlu mencipta semula roda.
- **Pengelompokan & HA**: Menyokong Standalone / Master-Replica / Sentinel / Native Cluster, dengan kegagalan alih automatik.
- **Penyesuai Penyedia Awan**: Konfigurasi dan penyesuaian khusus untuk **Alibaba Cloud KVStore / Tencent Cloud Redis / Huawei Cloud DCS**, meliputi mod proksi, pengesahan ACL, penyulitan SSL, format pengesahan khas dan perbezaan lain.
- **Pelaksanaan Serasi**: Mengesan Microsoft Garnet, kvrocks dan pelayan serasi Redis lain secara automatik, menurun dengan baik dengan alternatif yang jelas apabila ciri tidak disokong.
- **Sokongan Rangka Kerja Luas**: Satu pakej meliputi **.NET Framework 4.5 hingga .NET 11+**, sesuai untuk kawalan industri, kerajaan, IoT dan senario warisan lain.

### Panduan

- [Keperluan (中文)](Doc/需求文档.md): visi, matlamat dan keperluan fungsi
- [Seni Bina (中文)](Doc/架构文档.md): lapisan, komponen dan keputusan reka bentuk utama
- [Senarai ciri (中文)](Doc/功能清单.md): status pelaksanaan, ujian dan komen bagi setiap ciri
- [Analisis persaingan (中文)](Doc/竞品分析.md): perbandingan dengan klien Redis arus perdana
- [Keserasian Garnet (中文)](Doc/Garnet兼容性.md): skop sokongan dan penurunan baik
- [Keserasian AOT (中文)](Doc/AOT兼容性分析.md): skop NativeAOT dan kesimpulan yang diukur
- [Penyetempatan (中文)](Doc/多语言本地化.md): model mesej untuk pengecualian dan log
- [Integrasi RedisSwitch (中文)](Doc/RedisSwitch项目说明.md): alat tukar Redis tanpa henti
- [Analisis peruntukan GC (中文)](Doc/dotMemory分析Redis的GC分配.md): ukuran dotMemory
- [Laman rasmi](https://newlifex.com/core/redis): halaman komponen dan dokumentasi dalam talian

### Sokongan protokol dan versi

#### Sokongan Protokol RESP

| Protokol | Status | Keterangan |
|----------|--------|-------------|
| RESP2 | ✅ Disokong sepenuhnya | Simple String / Error / Integer / Bulk String / Array |
| RESP3 | ✅ Disokong sepenuhnya | Jenis Map / Set / Double / Boolean / Null / Blob Error, dirunding melalui jabat tangan HELLO (Redis 6.0+) |

#### Sokongan Ciri Versi Redis

| Versi Redis | Ciri Utama | Status |
|---------------|--------------|--------|
| 2.8 | Arahan asas, SCAN, HyperLogLog, Pub/Sub | ✅ Disokong sepenuhnya |
| 3.0 | Native Cluster, penghalaan serpihan CRC16 | ✅ Disokong sepenuhnya |
| 3.2 | Data spatial GEO | ✅ Disokong sepenuhnya |
| 4.0 | UNLINK pemadaman tak segerak, MODULE | 🔄 Sokongan separa |
| 5.0 | Struktur data Stream (XADD/XREAD/XGROUP/XACK penuh) | ✅ Disokong sepenuhnya |
| 6.0 | Kawalan akses ACL, TLS/SSL, LMOVE, RESET | ✅ Disokong sepenuhnya |
| 6.2 | COPY, GETDEL, GETEX, GEOSEARCH | ✅ Arahan teras disokong |
| 7.0 | Functions (FCALL), LMPOP/ZMPOP, Pub/Sub berserpih | 🔄 Dirancang |
| 7.2 | SSUBSCRIBE / SPUBLISH | 🔄 Dirancang |

### Seni Bina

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

Keterangan Kelas Utama:

| Kelas | Peranan |
|-------|------|
| `Redis` | Klien teras: kolam sambungan, kegagalan alih berbilang nod, saluran paip, pengurusan konfigurasi |
| `FullRedis` | Klien dipertingkat: penghalaan kelompok, awalan kunci, kaedah kilang struktur data |
| `RedisClient` | Unit protokol RESP: sambungan TCP, pengekodan/penyahkodan arahan (dalaman, diurus kolam) |
| `RedisList<T>` dsb. | Pembalut struktur data generik dengan strategi pengekodan bersatu |
| `RedisReliableQueue<T>` | Baris gilir mesej boleh dipercayai (RPOPLPUSH + pengesahan Ack) |
| `RedisStream<T>` | Baris gilir strim (Redis 5.0+, mod kumpulan pengguna) |
| `IPacketEncoder` | Strategi pengekodan/penyahkodan boleh pasang |

### Contoh penggunaan

Setiap contoh di bawah berjalan terhadap instans `FullRedis` hidup yang dicipta dalam [Mula Pantas](#mula-pantas).

<details>
<summary><b>Operasi asas</b></summary>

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
<summary><b>Struktur data</b></summary>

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

> Nota: Instans asas `Redis` hanya menyokong operasi KV. Gunakan `FullRedis` untuk koleksi lanjutan.

</details>

<details>
<summary><b>Saluran paip dan pengelompokan automatik</b></summary>

Saluran paip mengurangkan pusingan perjalanan rangkaian (RTT) dengan ketara dan meningkatkan daya pemprosesan operasi pukal:

```csharp
// Explicit pipeline
rds.StartPipeline();
for (var i = 0; i < 1000; i++) rds.Set($"p:{i}", i);
var results = rds.StopPipeline(true);
```

**Mod automatik** (disyorkan untuk pengeluaran):

```csharp
rds.AutoPipeline = 100;    // Auto-commit when 100 write operations accumulate
rds.FullPipeline = true;   // Both reads and writes enter the pipeline (throughput-first scenarios)
```

</details>

<details>
<summary><b>Baris gilir mesej</b></summary>

#### Baris Gilir Ringkas

```csharp
var queue = rds.GetQueue<OrderMsg>("orders");

// Producer
queue.Add(new OrderMsg { OrderId = "12345", Amount = 99.9m });

// Consumer (blocking wait; timeout=0 means block indefinitely)
var msg = queue.TakeOne(timeout: 30);
```

#### Baris Gilir Boleh Dipercayai (semantik sekurang-kurangnya sekali)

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

#### Baris Gilir Tertunda

```csharp
var delay = rds.GetDelayQueue<OrderMsg>("orders:delay");

// Available for consumption after 60 seconds
delay.Add(new OrderMsg { OrderId = "12345" }, delay: 60);

// Consume (auto-waits for due messages)
var msg = delay.TakeOne(timeout: 5);
```

#### Baris Gilir Strim (Redis 5.0+, berbilang kumpulan pengguna)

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
<summary><b>Terbit / Langgan</b></summary>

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
<summary><b>Pengelompokan dan ketersediaan tinggi</b></summary>

#### Kegagalan Alih Automatik Berbilang Alamat

```csharp
// Comma-separated addresses; auto-failover on network errors;
// switches back to the primary node after 60 seconds
var rds = new FullRedis("10.0.0.1:6379,10.0.0.2:6379,10.0.0.3:6379", "pass", 0)
{
    ShieldingTime = 10,   // Shield unavailable nodes for 10 seconds (default)
    Retry = 3,            // Retry count (default)
};
```

#### Pengesanan Mod Kelompok Automatik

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
<summary><b>Penyesuai penyedia awan</b></summary>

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

**Nota Umum Penyedia Awan:**
- Mod proksi awan awam: Kekalkan `AutoDetect = false` (lalai) untuk mengelakkan pengesanan automatik nod dalaman
- Kuota sambungan: Setiap penyedia awan dan saiz instans mempunyai had sambungan; tetapkan parameter `Max` kolam sewajarnya
- TCP keepalive: Huawei Cloud secara lalai mempunyai tamat masa melahu TCP 300 saat; tetapkan `Timeout` di bawah nilai itu dan hantar PING secara berkala

</details>

<details>
<summary><b>Serialisasi dan pengekod</b></summary>

Pengekod lalai: `RedisJsonEncoder` (hos JSON terbina dalam), sedia guna tanpa persediaan tambahan.

```csharp
// Inspect current JSON configuration
var jsonHost = RedisJsonEncoder.GetJsonHost();

// Switch to a custom encoder (e.g., MessagePack)
rds.Encoder = new MyMessagePackEncoder();
```

Jenis primitif (`String` / `Int32` / `Int64` / `Double` / `Boolean`) diserialkan terus tanpa melalui JSON untuk prestasi maksimum.

</details>

<details>
<summary><b>Keselamatan dan pengesahan</b></summary>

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
<summary><b>Kebolehmerhatian</b></summary>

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
<summary><b>Pakej sambungan</b></summary>

`NewLife.Redis.Extensions` menyediakan integrasi ASP.NET Core yang mendalam:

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
<summary><b>Keserasian Garnet</b></summary>

NewLife.Redis menyokong sepenuhnya [Garnet](https://github.com/microsoft/garnet) pelayan serasi Redis berprestasi tinggi Microsoft, dengan pengesanan automatik dan penurunan baik.

```csharp
var redis = new FullRedis("127.0.0.1:7000", null, 0);

// Auto-detect server type
if (redis.IsGarnet)
    Console.WriteLine("Connected to Garnet server");

Console.WriteLine($"Server type: {redis.ServerType}");  // Redis / Garnet / Unknown
Console.WriteLine($"Server version: {redis.Version}");
```

| Ciri | Status Sokongan Garnet |
|---------|----------------------|
| String / List / Hash / Set / Sorted Set | ✅ Disokong sepenuhnya |
| HyperLogLog / Geo | ✅ Disokong sepenuhnya |
| Pub/Sub / Transaksi / Skrip Lua | ✅ Disokong sepenuhnya |
| Saluran paip | ✅ Disokong sepenuhnya |
| `RedisQueue<T>` / `RedisDelayQueue<T>` | ✅ Disokong sepenuhnya |
| `RedisReliableQueue<T>` | ✅ Disokong sepenuhnya |
| `RedisStream<T>` | ❌ Garnet belum menyokong Stream; melontar `NotSupportedException` secara automatik dengan alternatif yang dicadangkan |

Lihat: [Dokumentasi Keserasian Garnet (中文)](Doc/Garnet兼容性.md)

</details>

### Rujukan

<details>
<summary><b>Status penyiapan ciri</b></summary>

> Legenda: ✅ Selesai | 🔄 Dirancang | ❌ Tidak Dirancang Secara Eksplisit

#### Struktur Data

| Struktur | Status | Keterangan |
|-----------|--------|-------------|
| String KV + Kelompok | ✅ | MGET/MSET/INCR/APPEND/GETRANGE, dsb. |
| List | ✅ | LPUSH/RPOP/LRANGE/LMOVE, dsb. |
| Hash | ✅ | HGET/HSET/HMGET/HSCAN, dsb. |
| Set | ✅ | SADD/SMEMBERS/SUNION/SDIFF, dsb. |
| Sorted Set | ✅ | ZADD/ZRANGE/ZPOPMIN/ZSCAN, dsb. |
| Stream | ✅ | XADD/XREAD/XGROUP/XACK penuh |
| Geo | ✅ | GEOADD/GEODIST/GEOSEARCH, dsb. |
| HyperLogLog | ✅ | PFADD/PFCOUNT/PFMERGE |
| Bitmap / Bitfield | 🔄 | SETBIT/BITCOUNT/BITFIELD |

#### Baris Gilir Mesej

| Jenis Baris Gilir | Status | Semantik Penghantaran |
|------------|--------|-------------------|
| `RedisQueue<T>` | ✅ | Paling banyak sekali |
| `RedisReliableQueue<T>` | ✅ | Sekurang-kurangnya sekali (RPOPLPUSH + Ack) |
| `RedisDelayQueue<T>` | ✅ | Penghantaran tertunda (Sorted Set) |
| `RedisStream<T>` | ✅ | Tersusun + Kumpulan Pengguna + XACK |
| `MultipleConsumerGroupsQueue<T>` | ✅ | Siaran berbilang kumpulan pengguna |
| `PubSub` + `RedisEventBus` | ✅ | Tolak masa nyata |
| Kunci Teragih RedLock | 🔄 | Algoritma Redlock berbilang instans |

#### Sokongan Kelompok

| Mod | Status |
|------|--------|
| Standalone | ✅ |
| Replikasi Master-Replica | ✅ |
| Sentinel | ✅ |
| Native Cluster | ✅ |
| Adaptasi Auto kvrocks | ✅ |
| Pengesanan Auto Garnet | ✅ |
| Pengesanan Auto Valkey | ✅ |

#### Protokol & Ciri Lanjutan

| Ciri | Status |
|---------|--------|
| Sokongan Penuh RESP2 | ✅ |
| RESP3 | ✅ |
| SSL/TLS | ✅ |
| Pengesahan ACL | ✅ |
| Transaksi MULTI/EXEC/WATCH | ✅ |
| Skrip Lua EVAL/EVALSHA | ✅ |
| Redis Functions | 🔄 Dirancang |
| Saluran paip (Eksplisit + Auto) | ✅ |
| Langganan Corak PSUBSCRIBE | 🔄 |
| Pemadaman Asinkron UNLINK | 🔄 |

</details>

<details>
<summary><b>Penanda aras prestasi</b></summary>

Penanda aras terbina dalam sumber (`Samples/Benchmark`), keputusan biasa (40 pemproses logik, Redis 7.0 setempat):

```
Write 400,000 items | 4 threads  | ~576,368 ops/s
Read  800,000 items | 8 threads  | ~647,249 ops/s
Delete 800,000 items | 8 threads | ~1,011,378 ops/s
Batch Write (pipeline) | 4 threads | ~1,800,000 ops/s
```

Cetus penanda aras manual:

```csharp
rds.Bench(rand: true, batch: 100);  // Random keys + batch optimization
```

> Prestasi sebenar dipengaruhi oleh RTT rangkaian / saiz nilai / kerumitan serialisasi. Adalah disyorkan untuk mengekalkan nilai individu antara 1–1.4KB.

</details>

<details>
<summary><b>Amalan terbaik</b></summary>

- **Guna semula singleton**: `FullRedis` mempunyai kolam sambungan dalaman; sangat disyorkan menggunakan satu instans untuk keseluruhan hayat aplikasi — jangan `new` setiap kali
- **Reka bentuk kunci**: Gunakan `:` sebagai pemisah hierarki, contohnya `user:1001:profile`; gunakan `Prefix` untuk pengasingan ruang nama dalam pengeluaran
- **Utamakan kelompok**: Utamakan `GetAll/SetAll` berbanding gelung operasi kunci tunggal; gunakan `AutoPipeline` untuk menggabungkan operasi tulis secara automatik
- **Saiz nilai**: Kekalkan nilai dalam 1–2KB; pecahkan objek besar / mampatkan / gunakan Hash untuk storan peringkat medan
- **Penggunaan boleh dipercayai**: Gunakan `RedisReliableQueue<T>` dalam pengeluaran dan bukan List ringkas untuk mengelakkan kehilangan mesej
- **Penyedia awan**: Kekalkan `AutoDetect = false` pada awan awam untuk mengelakkan isu alamat nod dalaman
- **Pemantauan**: Aktifkan statistik `Counter` dalam pengeluaran; aktifkan `ClientLog` hanya semasa nyahpepijat untuk mengelakkan overhed pengelogan laluan panas
- **SSL**: Aktifkan pengangkutan penyulitan TLS pada awan awam dan dalam persekitaran pengeluaran

</details>

<details>
<summary><b>FAQ</b></summary>

**S: Adakah ia menyokong serpihan Redis Cluster?**
J: Ya. `FullRedis` mengesan mod Cluster secara automatik dengan `AutoDetect=true`. Penghalaan CRC16, ubah hala MOVED/ASK semuanya dilaksanakan. Untuk mod proksi awan awam, kekalkan `AutoDetect=false` lalai.

**S: Bagaimana ia berbanding dengan StackExchange.Redis?**
J: NewLife.Redis menggunakan model kolam sambungan (berbanding pemultipleksan StackExchange) untuk tingkah laku sambungan yang lebih intuitif. Pembalut baris gilir mesej terbina dalam (baris gilir boleh dipercayai / baris gilir tertunda) ialah pembeza utama. Ia juga menyokong .NET Framework 4.5. Lihat [Analisis Persaingan (中文)](Doc/竞品分析.md).

**S: Bagaimana mengendalikan pertanyaan perlahan yang disebabkan oleh nilai besar?**
J: Pecahkan struktur data (contohnya Hash setiap medan) + baca/tulis kelompok + pengekod binari + kawal `MaxMessageSize` (had lalai 1MB).

**S: Bagaimana jika kolam sambungan habis?**
J: Maksimum lalai ialah 100,000 sambungan; beban kerja biasa tidak akan menghabiskannya. Kolam boleh dikonfigurasi melalui `Redis.PoolConfig` (`RedisPoolConfig`): melahu minimum / kapasiti maksimum / masa pembersihan melahu / hayat maksimum / tamat masa menunggu pinjam. Sambungan melahu melebihi `IdleTime` disemak PING secara proaktif apabila dipinjam; untuk senario pertukaran induk-hamba atau kemas kini proksi bergilir, rendahkan `MaxLifetime` untuk mengitar semula sambungan lebih pantas. Jika anda melihat tamat masa menunggu, periksa kebocoran sambungan (`Dispose` hilang) atau operasi yang memegang sambungan terlalu lama.

**S: Mengapa sambungan gagal pada Alibaba Cloud / Tencent Cloud?**
J: Semak: ① Adakah `AutoDetect` ditetapkan kepada `false` (lalai yang betul)? ② Adakah format pengesahan betul (Tencent Cloud memerlukan `username=instanceId`)? ③ Adakah kumpulan keselamatan rangkaian / senarai putih membenarkan IP klien? ④ Adakah edisi kelompok melarang penggunaan SELECT untuk menukar pangkalan data?

**S: Adakah Garnet menyokong semua ciri?**
J: Operasi asas, List/Hash/Set/ZSet/HLL/Geo, dan baris gilir semuanya disokong. Stream belum disokong dan akan melontar `NotSupportedException` secara automatik dengan cadangan menggunakan `RedisQueue<T>` sebagai alternatif.

</details>

<details>
<summary><b>Pelan Hala Tuju</b></summary>

- [x] ~~Sokongan protokol RESP3~~ (Selesai)
- [ ] Redis Functions (FCALL/FUNCTION, menggantikan skrip Lua)
- [ ] LMPOP / ZMPOP (pop kelompok Redis 7.0)
- [ ] Kunci teragih berbilang instans RedLock
- [ ] Operasi Bitmap / Bitfield
- [ ] Pelaksanaan penuh langganan corak PSUBSCRIBE
- [ ] Pemadaman asinkron UNLINK
- [ ] Penyesuai eksport metrik Prometheus
- [x] Sambungan Alibaba Cloud Tair (TairString / TairHash / TairZSet disokong)
- [ ] Penyesuai pemetaan alamat nod edisi kelompok Huawei Cloud DCS
- [x] ~~Pub/Sub~~ (Selesai)
- [x] ~~RedisStream berbilang kumpulan pengguna~~ (Selesai)
- [x] ~~Pengesanan jenis pelayan Garnet~~ (Selesai)

Maklum balas dan permintaan ciri dialu-alukan melalui Issue / PR.

</details>

<details>
<summary><b>Perbandingan persaingan</b></summary>

| Keupayaan | NewLife.Redis | StackExchange.Redis | FreeRedis | Nota |
|------------|--------------|---------------------|-----------|-------|
| .NET Framework 4.5 | ✅ | ❌ (4.6.1+) | ❌ | Kritikal untuk sistem warisan industri/kerajaan |
| Model Sambungan | Kolam Sambungan | Pemultipleksan | Kolam Sambungan | Masing-masing ada kegunaan |
| Liputan Arahan | ~98% | ~95% | ~98% | Semua arahan terdokumentasi kecuali yang tidak dirancang secara eksplisit |
| Pembalut Baris Gilir Mesej Terbina Dalam | ✅ Lengkap | ❌ | 🔄 Separa | Baris gilir boleh dipercayai/tertunda yang unik |
| Serialisasi Terbina Dalam | ✅ | ❌ Manual | ❌ Manual | Mengurangkan kod boilerplate |
| Penyesuai Khusus Penyedia Awan | ✅ (Alibaba/Tencent/Huawei) | Generik | Generik | Dokumentasi khusus |
| Penyesuai Eksplisit Garnet | ✅ | ❌ | ❌ | Pengesanan jenis + penurunan baik |
| Penyesuai kvrocks | ✅ | ❌ | ❌ | Pengesanan automatik |
| Pengesanan Auto Valkey | ✅ | ❌ | ❌ | INFO `server=valkey` / `valkey_version` |
| Penjejakan APM | ITracer + ActivitySource (net8.0+) | ActivitySource | ❌ | Integrasi OpenTelemetry asli |
| RESP3 | ✅ | ✅ | ✅ | Disahkan melalui suite ujian RESP3 |

Lihat [Dokumen Analisis Persaingan (中文)](Doc/竞品分析.md) untuk butiran.

</details>

### Nota pelepasan

- [ChangeLog.md](ChangeLog.md): sejarah versi (Cina)
- [ChangeLog.en.md](ChangeLog.en.md): sejarah versi (Inggeris)

## Menyumbang

### Bina dan uji

```bash
dotnet build NewLife.Redis/NewLife.Redis.csproj -c Release
dotnet test XUnitTest -c Release
```

- Ujian integrasi memerlukan Redis hidup: tetapkan `REDIS_CONNECTION` atau mulakan satu pada `127.0.0.1:6379`; jika tidak, ujian bertanda `[RedisFact]` / `[RedisTopologyFact]` akan dilangkau secara automatik.
- Smoke NativeAOT: `AotSmoke/`, CI dalam `.github/workflows/aot.yml`.
- Penanda aras: `Samples/Benchmark`.

### Susun atur repositori

| Direktori | Keterangan |
| --- | --- |
| `NewLife.Redis/` | Sumber klien: kolam sambungan, codec RESP, struktur data dan baris gilir |
| `NewLife.Redis.Extensions/` | Integrasi ASP.NET Core: `IDistributedCache`, DI dan perlindungan data |
| `NewLife.Extensions.Caching.Redis/` | Pakej keserasian sambungan cache warisan |
| `XUnitTest/` | Suite ujian xUnit (net11.0) |
| `AotSmoke/` | Projek smoke NativeAOT |
| `Samples/` | Penanda aras, WebDemo, QueueDemo, RedisSwitch dan contoh smoke mudah alih |
| `Doc/` | Keperluan, seni bina, senarai ciri dan dokumen topik |

### Pelepasan

Tolak tag berawalan `v` (contohnya `v7.0.2026.1024`) untuk mencetuskan `.github/workflows/publish.yml`. Aliran kerja membungkus `NewLife.Redis` dan `NewLife.Redis.Extensions`, menerbitkannya ke NuGet.org dan GitHub Packages, serta mencipta GitHub Release yang notanya diambil daripada bahagian `ChangeLog.md` yang sepadan; larian manual hanya menerbitkan pakej.

### Maklum balas

1. Sebelum menghantar, pastikan `dotnet build` dan ujian berkaitan lulus, serta ikuti gaya kod dan konvensyen commit repositori
2. PR: Kekalkan perubahan minimum, tambah komen dan keterangan ujian yang perlu
3. Isu: Berikan versi, persekitaran masa jalan dan senario pembiakan minimum

Komuniti: kumpulan QQ 1600800 / 1600838; GitHub Discussions / Issues.

## Pasukan

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Ditubuhkan pada 2002, pasukan NewLife telah menghabiskan lebih dua dekad dalam ekosistem .NET dan IoT, menyelia hampir 100 projek sumber terbuka (44 daripadanya teras kepada peta ini), dan menyampaikan penyelesaian perisian serta perkakasan bersepadu untuk industri tenaga, logistik, penjagaan kesihatan, kawalan industri dan internet. Kami berpegang pada moto "ilmu tiada pangkat — penguasaan meraih penghormatan".

Komponen sumber terbuka telah dimuat turun <!--nuget-total:start-->6.48M<!--nuget-total:end--> kali daripada NuGet (seluruh ekosistem, setakat 2026-10).

Laman web: https://newlifex.com · Organisasi sumber terbuka: https://github.com/NewLifeX

<details>
<summary>Akaun Rasmi WeChat: 智能大石头 (imbas untuk mengikuti)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Lesen

Lesen MIT. Bebas digunakan secara komersial / diubah suai / diedarkan semula (tiada kebenaran tambahan diperlukan). Hanya kekalkan notis hak cipta.

> Jika dokumen ini tidak meliputi kes penggunaan anda, sila hantar Issue — mari kita tingkatkan dokumentasi bersama!
