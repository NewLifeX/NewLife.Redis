# NewLife.Redis — Komponen Klien Redis Berperforma Tinggi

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->
> ⚠️ Terjemahan ini mungkin sudah usang; acuan resminya adalah [English README](README.md).

`NewLife.Redis` adalah komponen klien Redis .NET **berperforma tinggi, throughput tinggi, dan mudah diintegrasikan** yang dikembangkan oleh tim NewLife. Sejak 2017, komponen ini berjalan stabil di berbagai platform produksi yang menangani miliaran catatan dan konkurensi tinggi, serta memproses **lebih dari 80 miliar** panggilan perintah setiap hari.

> 📖 Dokumentasi Lengkap: [Kebutuhan (中文)](Doc/需求文档.md) | [Arsitektur (中文)](Doc/架构文档.md) | [Daftar Fitur (中文)](Doc/功能清单.md) | [Analisis Kompetitif (中文)](Doc/竞品分析.md) | [Kompatibilitas Garnet (中文)](Doc/Garnet兼容性.md) | [Kompatibilitas AOT (中文)](Doc/AOT兼容性分析.md)

**Isi**: [Mulai Cepat](#mulai-cepat) · [Fitur Utama](#fitur-utama) · [Peta Ekosistem](#peta-ekosistem) · [Dokumentasi](#dokumentasi) · [Berkontribusi](#berkontribusi) · [Tim](#tim) · [Lisensi](#lisensi)

## Mulai Cepat

### Instalasi

```bash
# Stable release
dotnet add package NewLife.Redis
# ASP.NET Core extensions
dotnet add package NewLife.Redis.Extensions
# Development release (includes prereleases)
dotnet add package NewLife.Redis --prerelease
```

### Penggunaan dasar

**Direkomendasikan: singleton, thread-safe, dan digunakan ulang sepanjang masa hidup aplikasi:**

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

**Mode string koneksi (direkomendasikan untuk pusat konfigurasi):**

```csharp
var rds = FullRedis.Create("server=127.0.0.1:6379;password=pass;db=0;timeout=3000");
```

### Dukungan platform

| Item | Cakupan |
| --- | --- |
| Kerangka kerja target | Satu paket: net45, net461, netstandard2.0, netstandard2.1, net8.0; ekstensi menambahkan netcoreapp3.1 → net11 |
| Sistem operasi dan arsitektur | Windows, Linux, macOS, Android, iOS; x64, arm64, loongarch64, riscv64, s390x |
| NativeAOT | `net8.0` hadir dengan pemeriksaan `IsAotCompatible`; `AotSmoke/` serta matriks smoke CI mencakup win-x64 / linux-x64 / linux-arm64 / linux-la64 (LA64 melalui QEMU), sementara RID win-arm64, macOS, dan musl dikompilasi secara native. linux-x64 dan win-x64 adalah gerbang pemblokir, sisanya dalam pengamatan. Catatan: JIT memakai System.Text.Json dan NativeAOT memakai FastJson, sehingga teks JSON objek kompleks dapat berbeda — lihat [Kompatibilitas AOT](Doc/AOT兼容性分析.md) |

## Fitur Utama

<details>
<summary><b>Mesin Inti</b> (7)</summary>

| Fitur | Karakteristik utama |
| --- | --- |
| Teruji di skala besar | 200+ instans Redis di produksi, dengan puncak harian 100 juta+ penulisan objek bisnis dan 80 miliar+ panggilan perintah. |
| Latensi rendah | Satu round-trip Get/Set memakan 200–600µs termasuk jaringan. |
| Throughput tinggi | Pool koneksi bawaan (hingga 100.000 konkuren) dengan parser RESP sinkron dan batching pipeline otomatis opsional. |
| Retry otomatis dan failover multi-alamat | Daftar node yang dipisahkan koma, failover cepat saat terjadi kesalahan jaringan, dan waktu shielding 10 detik secara default. |
| Encoder yang dapat diganti | JSON secara default (`RedisJsonEncoder`), dapat diperluas ke serialisasi biner melalui `IPacketEncoder`. |
| Tracing APM | Tracing terdistribusi `ITracer` plus penghitung performa `PerfCounter`. |
| Tanpa dependensi berat | Hanya ekosistem NewLife (logging, konfigurasi, serialisasi, keamanan) di atas BCL. |

</details>

<details>
<summary><b>Struktur Data</b> (10)</summary>

| Struktur | Karakteristik utama |
| --- | --- |
| KV String + batch | MGET / MSET / INCR / APPEND / GETRANGE dan sejenisnya. |
| List | LPUSH / RPOP / LRANGE / LMOVE. |
| Hash | HGET / HSET / HMGET / HSCAN. |
| Set | SADD / SMEMBERS / SUNION / SDIFF. |
| Sorted Set | ZADD / ZRANGE / ZPOPMIN / ZSCAN. |
| Stack | Pembungkus LIFO di atas List. |
| Stream | XADD / XREAD / XGROUP / XACK lengkap. |
| Geo | GEOADD / GEODIST / GEOSEARCH. |
| HyperLogLog | PFADD / PFCOUNT / PFMERGE. |
| Bitmap / Bitfield | SETBIT / BITCOUNT / BITFIELD (direncanakan). |

</details>

<details>
<summary><b>Antrean Pesan dan Pub/Sub</b> (7)</summary>

| Jenis | Karakteristik utama |
| --- | --- |
| `RedisQueue<T>` | Antrean sederhana dengan pengiriman paling banyak sekali. |
| `RedisReliableQueue<T>` | Pengiriman setidaknya sekali dengan RPOPLPUSH + rollback Ack. |
| `RedisDelayQueue<T>` | Pengiriman tertunda yang didukung Sorted Set. |
| `RedisStream<T>` | Stream terurut dengan grup konsumen dan XACK. |
| `MultipleConsumerGroupsQueue<T>` | Siaran ke beberapa grup konsumen. |
| `PubSub` + `RedisEventBus` | Publikasi/langganan real-time. |
| Kunci terdistribusi RedLock | Algoritma Redlock multi-instans (sedang dikerjakan). |

</details>

<details>
<summary><b>Clustering dan Ketersediaan Tinggi</b> (7)</summary>

| Mode | Karakteristik utama |
| --- | --- |
| Standalone | Koneksi langsung satu instans dengan jejak paling kecil. |
| Replikasi Master-Replica | Pemisahan baca/tulis dan failover. |
| Sentinel | Penemuan Sentinel dengan pengalihan master otomatis. |
| Cluster Native | Perutean slot CRC16 dengan pengalihan MOVED / ASK. |
| kvrocks | Beradaptasi otomatis dengan mesin penyimpanan kvrocks. |
| Garnet | Mendeteksi Microsoft Garnet secara otomatis dan terdegradasi secara mulus saat fitur tidak tersedia. |
| Valkey | Dideteksi dari INFO server. |

</details>

<details>
<summary><b>Protokol dan Kompatibilitas Server</b> (7)</summary>

| Kemampuan | Karakteristik utama |
| --- | --- |
| RESP2 | Simple string, error, integer, bulk string, dan array diimplementasikan sepenuhnya. |
| RESP3 | Map / Set / Double / Boolean / Null / Blob Error, dinegosiasikan melalui handshake HELLO (Redis 6.0+). |
| Redis 2.8 – 7.x | Perintah utama setiap versi, termasuk COPY / GETDEL / GETEX / GEOSEARCH dari 6.2. |
| Autentikasi ACL | Autentikasi nama pengguna serta kata sandi Redis 6.0+. |
| Transaksi | MULTI / EXEC / WATCH. |
| Skrip Lua | EVAL / EVALSHA. |
| Redis Functions | FCALL / FUNCTION (direncanakan). |

</details>

<details>
<summary><b>Cloud, Keamanan, dan Observabilitas</b> (8)</summary>

| Kemampuan | Karakteristik utama |
| --- | --- |
| Alibaba Cloud KVStore / Tair | Panduan edisi standar, ACL, SSL, dan mode proxy, serta struktur Tair (TairString / TairHash / TairZSet). |
| Tencent Cloud Redis | Menggunakan ID instans sebagai nama pengguna (`instanceId:password`). |
| Huawei Cloud DCS | Perbedaan edisi master/standby, SSL, dan cluster (tanpa SELECT dalam mode cluster). |
| TLS/SSL | Versi protokol yang dapat dikonfigurasi dan mTLS dengan sertifikat klien. |
| Logging terstruktur | Log komponen (`Log`) dan log tingkat protokol (`ClientLog`). |
| Penghitung performa | `PerfCounter` melaporkan operasi/dtk, latensi, dan tingkat kesalahan. |
| Tracing APM | Span `ITracer` di mana-mana plus `ActivitySource` (net8.0+) untuk OpenTelemetry. |
| Perlindungan string koneksi | `ProtectedKey` mendekripsi kata sandi yang tertanam dalam string koneksi. |

</details>

<details>
<summary><b>Platform dan Integrasi</b> (5)</summary>

| Kemampuan | Karakteristik utama |
| --- | --- |
| Multi-target | net45 / net461 / netstandard2.0 / netstandard2.1 / net8.0; paket ekstensi mencakup netcoreapp3.1 → net11. |
| Strong naming | Ditandatangani dengan `newlife.snk` sehingga assembly dapat dibangun ulang dan diganti. |
| NativeAOT | Pemeriksaan statis `IsAotCompatible`, proyek `AotSmoke/`, dan matriks CI multi-RID. |
| Paket ASP.NET Core | `NewLife.Redis.Extensions` mendaftarkan `IDistributedCache` dan `FullRedis` melalui `AddRedisCaching`. |
| DataProtection | `PersistKeysToRedis` menyimpan kunci perlindungan data di Redis. |

</details>

## Peta Ekosistem

NewLife adalah ekosistem berlapis yang terdiri dari proyek sumber terbuka dengan versi independen. Peta di bawah ini dibagikan secara identik oleh setiap repositori NewLife; setiap proyek menautkan ke repositorinya dan paket NuGet utamanya.

| Proyek | Fungsinya | Unduhan |
| --- | --- | --- |
| **Fondasi** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Logging, konfigurasi, caching, jaringan, serialisasi, penjadwalan, dan tracing APM. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Middleware data: tabel tunggal pada skala puluhan miliar baris, sharding otomatis, pemisahan baca-tulis, 10+ basis data. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Pustaka jaringan berperforma tinggi: 1,77 juta pps / 14,5 Gbps pada satu mesin (TCP 1KB, 2026-10), 4 juta koneksi TCP berumur panjang. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Komunikasi protokol dan kerangka RPC untuk aplikasi klien/server dan perangkat IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Memasang aplikasi .NET sebagai daemon sistem operasi: layanan Windows dan systemd Linux. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Template proyek `dotnet new` untuk proyek konsol, web, API, layanan, data, dan IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Data & Pesan** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Klien Redis dengan latensi mikrodetik, jutaan operasi per detik, dan antrean pesan bawaan. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Klien RocketMQ sepenuhnya managed untuk Apache RocketMQ dan Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Klien dan server MQTT, termasuk konektivitas Alibaba Cloud IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Basis data hibrida dalam C#: tertanam atau melalui jaringan, relasional, deret waktu, antrean pesan, dan KV dalam satu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Driver MySql dan lapisan pembantu yang dibangun di atas tumpukan data NewLife. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Driver ADO.NET TDengine sepenuhnya managed dengan transport REST, WebSocket, dan RPC native, tanpa dependensi native. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Driver ADO.NET Presto/Trino C# murni tanpa dependensi pihak ketiga dengan integrasi ORM XCode. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web & Terdistribusi** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Kerangka platform admin yang cepat: izin, SSO, server OAuth, dan scaffolding CRUD. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Contoh front-end terpisah untuk Cube: backend WebAPI dengan Swagger plus klien React, Vue, dan Blazor. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Platform layanan terdistribusi: manajemen node, APM, pusat konfigurasi, registry, dan pusat rilis. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Platform penjadwalan tugas terdistribusi dan data real-time dengan sharding, retry, dan backfill. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI & Visi** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Klien terpadu untuk 46 penyedia LLM plus ChatAI, aplikasi obrolan web siap pakai. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Fondasi imaging sepenuhnya managed: model piksel, kontrak codec, penggambaran, dan metadata tanpa dependensi native. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Algoritma visi: OCR, barcode, deteksi objek, dan pengenalan wajah di atas NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Machine learning tabular untuk .NET: mengubah tabel basis data dan lembar Excel menjadi model prediksi serta klasifikasi yang siap diterapkan. | — |
| **Industri & IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Pustaka standar IoT yang mendefinisikan kontrak protokol dan abstraksi perangkat. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Implementasi Modbus TCP/RTU/ASCII di atas NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Protokol PLC Siemens di atas NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Protokol PLC Omron di atas NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Protokol PLC Mitsubishi Melsec di atas NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Driver komunikasi PLC Schneider yang dibangun di atas Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Klien OPC untuk akses data industri. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Tumpukan protokol otomasi gedung BACnet. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Protokol area luas berdaya rendah LoRaWAN untuk konektivitas IoT jarak jauh. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Platform IoT sumber terbuka yang ringan dengan manajemen gateway dan perangkat. | — |
| **Telematika Kendaraan** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Protokol penentuan posisi kendaraan JT/T 808: 70+ badan pesan, 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Protokol platform-ke-platform JT/T 809 untuk otoritas transportasi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Video dalam kendaraan JT/T 1078: parsing RTP, remuxing FLV/fMP4, dan streaming langsung. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Komponen Domain** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Satu paket untuk Excel, Word, PPT, PDF, dan 15+ format dokumen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Audio lintas platform: codec, I/O perangkat, DSP, kontainer, dan streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Codec video, format kontainer, pemrosesan frame, dan streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Antarmuka terpadu atas Baidu, AMap, Tencent, dan Tianditu dengan geocoding dan konversi koordinat. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Geolokasi IPv4 dengan basis data offline memory-mapped dan API online sebagai fallback. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Pustaka identifikasi hari libur Tiongkok dan hari kerja pengganti dengan data tahunan bawaan serta dukungan festival lunar, sepenuhnya offline. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Perkakas & Produk** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Kotak alat pengembang: jaringan, port serial, kripto, regex, Modbus, dan MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Ekstensi unit test: kelas dasar pengujian, pengujian berbasis data, dan pembantu injeksi dependensi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Sistem manajemen kode sumber Git yang dihosting sendiri. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Memasang runtime .NET yang sesuai secara otomatis saat diluncurkan dari host yang lebih lama. | — |

> Badge menampilkan paket utama setiap proyek; paket tema, ekstensi, dan satelit tercantum di halaman NuGet masing-masing. 30+ paket yang tidak tercantum di sini (FTP, ekstensi Office, driver protokol, dan lainnya) tersedia di [organisasi NewLifeX](https://github.com/NewLifeX) dan di [newlifex.com](https://newlifex.com).

## Dokumentasi

**NewLife.Redis** memberi pengembang .NET akses Redis sepanjang siklus hidup:

- **Protokol Lengkap**: Mengimplementasikan RESP2, mencakup semua perintah utama dari Redis 2.8 hingga 7.x, serta mendukung semua struktur data: String / List / Hash / Set / Sorted Set / Stream / Geo / HyperLogLog.
- **Antrean Pesan**: Antrean sederhana bawaan, **antrean andal (semantik RPOPLPUSH + Ack)**, antrean tunda, dan antrean Stream multi-grup konsumen — siap pakai, tanpa perlu membangun ulang.
- **Clustering & HA**: Mendukung Standalone / Master-Replica / Sentinel / Native Cluster, dengan failover otomatis.
- **Adapter Penyedia Cloud**: Konfigurasi dan adaptasi khusus untuk **Alibaba Cloud KVStore / Tencent Cloud Redis / Huawei Cloud DCS**, mencakup mode proxy, autentikasi ACL, enkripsi SSL, format autentikasi khusus, dan perbedaan lainnya.
- **Implementasi Kompatibel**: Mendeteksi otomatis Microsoft Garnet, kvrocks, dan server kompatibel Redis lainnya, serta terdegradasi secara mulus dengan alternatif yang jelas saat fitur tidak didukung.
- **Dukungan Kerangka Luas**: Satu paket mencakup **.NET Framework 4.5 hingga .NET 11+**, cocok untuk skenario industri, pemerintahan, IoT, dan legacy lainnya.

### Panduan

- [Kebutuhan (中文)](Doc/需求文档.md): visi, tujuan, dan kebutuhan fungsional
- [Arsitektur (中文)](Doc/架构文档.md): pelapisan, komponen, dan keputusan desain utama
- [Daftar fitur (中文)](Doc/功能清单.md): status implementasi, pengujian, dan komentar setiap fitur
- [Analisis kompetitif (中文)](Doc/竞品分析.md): perbandingan dengan klien Redis populer
- [Kompatibilitas Garnet (中文)](Doc/Garnet兼容性.md): cakupan dukungan dan degradasi yang mulus
- [Kompatibilitas AOT (中文)](Doc/AOT兼容性分析.md): cakupan NativeAOT dan kesimpulan terukur
- [Lokalisasi (中文)](Doc/多语言本地化.md): model pesan untuk pengecualian dan log
- [Integrasi RedisSwitch (中文)](Doc/RedisSwitch项目说明.md): alat pengalihan Redis tanpa downtime
- [Analisis alokasi GC (中文)](Doc/dotMemory分析Redis的GC分配.md): pengukuran dotMemory
- [Situs resmi](https://newlifex.com/core/redis): halaman komponen dan dokumentasi online

### Dukungan protokol dan versi

#### Dukungan Protokol RESP

| Protokol | Status | Deskripsi |
|----------|--------|-------------|
| RESP2 | ✅ Didukung sepenuhnya | Simple String / Error / Integer / Bulk String / Array |
| RESP3 | ✅ Didukung sepenuhnya | Tipe Map / Set / Double / Boolean / Null / Blob Error, dinegosiasikan melalui handshake HELLO (Redis 6.0+) |

#### Dukungan Fitur per Versi Redis

| Versi Redis | Fitur Utama | Status |
|---------------|--------------|--------|
| 2.8 | Perintah dasar, SCAN, HyperLogLog, Pub/Sub | ✅ Didukung sepenuhnya |
| 3.0 | Cluster Native, perutean shard CRC16 | ✅ Didukung sepenuhnya |
| 3.2 | Data spasial GEO | ✅ Didukung sepenuhnya |
| 4.0 | Penghapusan asinkron UNLINK, MODULE | 🔄 Dukungan sebagian |
| 5.0 | Struktur data Stream (XADD/XREAD/XGROUP/XACK lengkap) | ✅ Didukung sepenuhnya |
| 6.0 | Kontrol akses ACL, TLS/SSL, LMOVE, RESET | ✅ Didukung sepenuhnya |
| 6.2 | COPY, GETDEL, GETEX, GEOSEARCH | ✅ Perintah inti didukung |
| 7.0 | Functions (FCALL), LMPOP/ZMPOP, Pub/Sub ter-shard | 🔄 Direncanakan |
| 7.2 | SSUBSCRIBE / SPUBLISH | 🔄 Direncanakan |

### Arsitektur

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

Deskripsi Kelas Utama:

| Kelas | Peran |
|-------|------|
| `Redis` | Klien inti: pool koneksi, failover multi-node, pipeline, manajemen konfigurasi |
| `FullRedis` | Klien yang disempurnakan: perutean cluster, prefiks kunci, metode pabrik struktur data |
| `RedisClient` | Unit protokol RESP: koneksi TCP, pengodean/pendekodean perintah (internal, dikelola oleh pool) |
| `RedisList<T>` dll. | Pembungkus struktur data generik dengan strategi pengodean terpadu |
| `RedisReliableQueue<T>` | Antrean pesan andal (RPOPLPUSH + konfirmasi Ack) |
| `RedisStream<T>` | Antrean Stream (Redis 5.0+, mode grup konsumen) |
| `IPacketEncoder` | Strategi pengodean/pendekodean yang dapat diganti |

### Contoh penggunaan

Setiap contoh di bawah ini berjalan terhadap instans `FullRedis` aktif yang dibuat di [Mulai Cepat](#mulai-cepat).

<details>
<summary><b>Operasi dasar</b></summary>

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

> Catatan: Instans `Redis` dasar hanya mendukung operasi KV. Gunakan `FullRedis` untuk koleksi lanjutan.

</details>

<details>
<summary><b>Pipeline dan batching otomatis</b></summary>

Pipeline secara signifikan mengurangi round-trip jaringan (RTT) dan meningkatkan throughput operasi massal:

```csharp
// Explicit pipeline
rds.StartPipeline();
for (var i = 0; i < 1000; i++) rds.Set($"p:{i}", i);
var results = rds.StopPipeline(true);
```

**Mode otomatis** (direkomendasikan untuk produksi):

```csharp
rds.AutoPipeline = 100;    // Auto-commit when 100 write operations accumulate
rds.FullPipeline = true;   // Both reads and writes enter the pipeline (throughput-first scenarios)
```

</details>

<details>
<summary><b>Antrean pesan</b></summary>

#### Antrean Sederhana

```csharp
var queue = rds.GetQueue<OrderMsg>("orders");

// Producer
queue.Add(new OrderMsg { OrderId = "12345", Amount = 99.9m });

// Consumer (blocking wait; timeout=0 means block indefinitely)
var msg = queue.TakeOne(timeout: 30);
```

#### Antrean Andal (semantik at-least-once)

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

#### Antrean Tunda

```csharp
var delay = rds.GetDelayQueue<OrderMsg>("orders:delay");

// Available for consumption after 60 seconds
delay.Add(new OrderMsg { OrderId = "12345" }, delay: 60);

// Consume (auto-waits for due messages)
var msg = delay.TakeOne(timeout: 5);
```

#### Antrean Stream (Redis 5.0+, multi-grup konsumen)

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
<summary><b>Publikasi / Langganan</b></summary>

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
<summary><b>Clustering dan ketersediaan tinggi</b></summary>

#### Failover Otomatis Multi-Alamat

```csharp
// Comma-separated addresses; auto-failover on network errors;
// switches back to the primary node after 60 seconds
var rds = new FullRedis("10.0.0.1:6379,10.0.0.2:6379,10.0.0.3:6379", "pass", 0)
{
    ShieldingTime = 10,   // Shield unavailable nodes for 10 seconds (default)
    Retry = 3,            // Retry count (default)
};
```

#### Deteksi Otomatis Mode Cluster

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
<summary><b>Adapter penyedia cloud</b></summary>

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

**Catatan Umum Penyedia Cloud:**
- Mode proxy cloud publik: Pertahankan `AutoDetect = false` (default) untuk mencegah deteksi otomatis node internal
- Kuota koneksi: Setiap penyedia cloud dan ukuran instans memiliki batas koneksi; atur parameter `Max` pool koneksi sesuai kebutuhan
- TCP keepalive: Huawei Cloud secara default memakai timeout idle TCP 300 detik; atur `Timeout` di bawah nilai tersebut dan kirim PING secara berkala

</details>

<details>
<summary><b>Serialisasi dan encoder</b></summary>

Encoder default: `RedisJsonEncoder` (host JSON bawaan), siap pakai langsung.

```csharp
// Inspect current JSON configuration
var jsonHost = RedisJsonEncoder.GetJsonHost();

// Switch to a custom encoder (e.g., MessagePack)
rds.Encoder = new MyMessagePackEncoder();
```

Tipe primitif (`String` / `Int32` / `Int64` / `Double` / `Boolean`) diserialisasi langsung tanpa melalui JSON untuk performa maksimum.

</details>

<details>
<summary><b>Keamanan dan autentikasi</b></summary>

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
<summary><b>Observabilitas</b></summary>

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
<summary><b>Paket ekstensi</b></summary>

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
<summary><b>Kompatibilitas Garnet</b></summary>

NewLife.Redis sepenuhnya mendukung server kompatibel Redis berperforma tinggi [Garnet](https://github.com/microsoft/garnet) dari Microsoft, dengan deteksi otomatis dan degradasi yang mulus.

```csharp
var redis = new FullRedis("127.0.0.1:7000", null, 0);

// Auto-detect server type
if (redis.IsGarnet)
    Console.WriteLine("Connected to Garnet server");

Console.WriteLine($"Server type: {redis.ServerType}");  // Redis / Garnet / Unknown
Console.WriteLine($"Server version: {redis.Version}");
```

| Fitur | Status Dukungan Garnet |
|---------|----------------------|
| String / List / Hash / Set / Sorted Set | ✅ Didukung sepenuhnya |
| HyperLogLog / Geo | ✅ Didukung sepenuhnya |
| Pub/Sub / Transaksi / Skrip Lua | ✅ Didukung sepenuhnya |
| Pipeline | ✅ Didukung sepenuhnya |
| `RedisQueue<T>` / `RedisDelayQueue<T>` | ✅ Didukung sepenuhnya |
| `RedisReliableQueue<T>` | ✅ Didukung sepenuhnya |
| `RedisStream<T>` | ❌ Garnet belum mendukung Stream; otomatis melempar `NotSupportedException` dengan saran alternatif |

Lihat: [Dokumentasi Kompatibilitas Garnet (中文)](Doc/Garnet兼容性.md)

</details>

### Referensi

<details>
<summary><b>Status penyelesaian fitur</b></summary>

> Legenda: ✅ Selesai | 🔄 Direncanakan | ❌ Tidak Direncanakan Secara Eksplisit

#### Struktur Data

| Struktur | Status | Deskripsi |
|-----------|--------|-------------|
| KV String + Batch | ✅ | MGET/MSET/INCR/APPEND/GETRANGE, dll. |
| List | ✅ | LPUSH/RPOP/LRANGE/LMOVE, dll. |
| Hash | ✅ | HGET/HSET/HMGET/HSCAN, dll. |
| Set | ✅ | SADD/SMEMBERS/SUNION/SDIFF, dll. |
| Sorted Set | ✅ | ZADD/ZRANGE/ZPOPMIN/ZSCAN, dll. |
| Stream | ✅ | XADD/XREAD/XGROUP/XACK lengkap |
| Geo | ✅ | GEOADD/GEODIST/GEOSEARCH, dll. |
| HyperLogLog | ✅ | PFADD/PFCOUNT/PFMERGE |
| Bitmap / Bitfield | 🔄 | SETBIT/BITCOUNT/BITFIELD |

#### Antrean Pesan

| Jenis Antrean | Status | Semantik Pengiriman |
|------------|--------|-------------------|
| `RedisQueue<T>` | ✅ | Paling banyak sekali |
| `RedisReliableQueue<T>` | ✅ | Setidaknya sekali (RPOPLPUSH + Ack) |
| `RedisDelayQueue<T>` | ✅ | Pengiriman tertunda (Sorted Set) |
| `RedisStream<T>` | ✅ | Terurut + Grup Konsumen + XACK |
| `MultipleConsumerGroupsQueue<T>` | ✅ | Siaran multi-grup konsumen |
| `PubSub` + `RedisEventBus` | ✅ | Push real-time |
| Kunci Terdistribusi RedLock | 🔄 | Algoritma Redlock multi-instans |

#### Dukungan Cluster

| Mode | Status |
|------|--------|
| Standalone | ✅ |
| Replikasi Master-Replica | ✅ |
| Sentinel | ✅ |
| Cluster Native | ✅ |
| Adaptasi Otomatis kvrocks | ✅ |
| Deteksi Otomatis Garnet | ✅ |
| Deteksi Otomatis Valkey | ✅ |

#### Protokol & Fitur Lanjutan

| Fitur | Status |
|---------|--------|
| Dukungan Penuh RESP2 | ✅ |
| RESP3 | ✅ |
| SSL/TLS | ✅ |
| Autentikasi ACL | ✅ |
| Transaksi MULTI/EXEC/WATCH | ✅ |
| Skrip Lua EVAL/EVALSHA | ✅ |
| Redis Functions | 🔄 Direncanakan |
| Pipeline (Eksplisit + Otomatis) | ✅ |
| Langganan Pola PSUBSCRIBE | 🔄 |
| Penghapusan Asinkron UNLINK | 🔄 |

</details>

<details>
<summary><b>Benchmark performa</b></summary>

Benchmark bawaan di kode sumber (`Samples/Benchmark`), hasil tipikal (40 prosesor logis, Redis 7.0 lokal):

```
Write 400,000 items | 4 threads  | ~576,368 ops/s
Read  800,000 items | 8 threads  | ~647,249 ops/s
Delete 800,000 items | 8 threads | ~1,011,378 ops/s
Batch Write (pipeline) | 4 threads | ~1,800,000 ops/s
```

Cara memicu bench secara manual:

```csharp
rds.Bench(rand: true, batch: 100);  // Random keys + batch optimization
```

> Performa aktual dipengaruhi oleh RTT jaringan / ukuran nilai / kompleksitas serialisasi. Disarankan menjaga setiap nilai antara 1–1,4KB.

</details>

<details>
<summary><b>Praktik terbaik</b></summary>

- **Penggunaan ulang singleton**: `FullRedis` memiliki kumpulan koneksi internal; sangat disarankan menggunakan satu instans untuk seluruh masa hidup aplikasi — jangan `new` setiap kali
- **Desain kunci**: Gunakan `:` sebagai pemisah hierarki, misalnya `user:1001:profile`; gunakan `Prefix` untuk isolasi namespace di produksi
- **Utamakan batch**: Pilih `GetAll/SetAll` daripada perulangan operasi kunci tunggal; gunakan `AutoPipeline` untuk menggabungkan operasi tulis secara otomatis
- **Ukuran nilai**: Jaga nilai dalam 1–2KB; pecah objek besar / kompres / gunakan Hash untuk penyimpanan per-field
- **Konsumsi andal**: Gunakan `RedisReliableQueue<T>` di produksi alih-alih List sederhana untuk menghindari kehilangan pesan
- **Penyedia cloud**: Pertahankan `AutoDetect = false` di cloud publik untuk menghindari masalah alamat node internal
- **Pemantauan**: Aktifkan statistik `Counter` di produksi; aktifkan `ClientLog` hanya saat debugging untuk menghindari overhead logging di jalur panas
- **SSL**: Aktifkan transport terenkripsi TLS di cloud publik dan lingkungan produksi

</details>

<details>
<summary><b>FAQ</b></summary>

**T: Apakah mendukung sharding Redis Cluster?**
J: Ya. `FullRedis` mendeteksi mode Cluster secara otomatis dengan `AutoDetect=true`. Perutean CRC16 dan pengalihan MOVED/ASK semuanya diimplementasikan. Untuk mode proxy cloud publik, pertahankan `AutoDetect=false` default.

**T: Bagaimana perbandingannya dengan StackExchange.Redis?**
J: NewLife.Redis menggunakan model pool koneksi (dibandingkan dengan multiplexing StackExchange) untuk perilaku koneksi yang lebih intuitif. Pembungkus antrean pesan bawaan (antrean andal / antrean tunda) adalah pembeda utama. Komponen ini juga mendukung .NET Framework 4.5. Lihat [Analisis Kompetitif (中文)](Doc/竞品分析.md).

**T: Bagaimana menangani kueri lambat akibat nilai berukuran besar?**
J: Pecah struktur data (misalnya Hash per-field) + baca/tulis batch + encoder biner + kendalikan `MaxMessageSize` (batas default 1MB).

**T: Bagaimana jika kumpulan koneksi habis?**
J: Maksimum default adalah 100.000 koneksi; beban kerja normal tidak akan menghabiskannya. Pool dapat dikonfigurasi melalui `Redis.PoolConfig` (`RedisPoolConfig`): idle minimum / kapasitas maksimum / waktu pembersihan idle / masa hidup maksimum / waktu tunggu peminjaman. Koneksi yang menganggur melebihi `IdleTime` diperiksa PING secara proaktif saat dipinjam; untuk skenario switch master-slave atau pembaruan proxy bergulir, turunkan `MaxLifetime` agar koneksi didaur ulang lebih cepat. Jika Anda mengalami timeout penantian, periksa kebocoran koneksi (tidak memanggil `Dispose`) atau operasi yang menahan koneksi terlalu lama.

**T: Mengapa koneksi gagal di Alibaba Cloud / Tencent Cloud?**
J: Periksa: ① Apakah `AutoDetect` diatur ke `false` (default yang benar)? ② Apakah format auth benar (Tencent Cloud memerlukan `username=instanceId`)? ③ Apakah security group / whitelist jaringan mengizinkan IP klien? ④ Apakah edisi cluster melarang penggunaan SELECT untuk berpindah basis data?

**T: Apakah Garnet mendukung semua fitur?**
J: Operasi dasar, List/Hash/Set/ZSet/HLL/Geo, dan antrean semuanya didukung. Stream belum didukung dan akan otomatis melempar `NotSupportedException` dengan saran menggunakan `RedisQueue<T>` sebagai alternatif.

</details>

<details>
<summary><b>Peta Jalan</b></summary>

- [x] ~~Dukungan protokol RESP3~~ (Selesai)
- [ ] Redis Functions (FCALL/FUNCTION, menggantikan skrip Lua)
- [ ] LMPOP / ZMPOP (pop batch Redis 7.0)
- [ ] Kunci terdistribusi multi-instans RedLock
- [ ] Operasi Bitmap / Bitfield
- [ ] Implementasi penuh langganan pola PSUBSCRIBE
- [ ] Penghapusan asinkron UNLINK
- [ ] Adapter ekspor metrik Prometheus
- [x] Ekstensi Alibaba Cloud Tair (TairString / TairHash / TairZSet didukung)
- [ ] Adapter pemetaan alamat node edisi cluster Huawei Cloud DCS
- [x] ~~Pub/Sub~~ (Selesai)
- [x] ~~RedisStream multi-grup konsumen~~ (Selesai)
- [x] ~~Deteksi jenis server Garnet~~ (Selesai)

Umpan balik dan permintaan fitur sangat diterima melalui Issue / PR.

</details>

<details>
<summary><b>Perbandingan kompetitif</b></summary>

| Kemampuan | NewLife.Redis | StackExchange.Redis | FreeRedis | Catatan |
|------------|--------------|---------------------|-----------|-------|
| .NET Framework 4.5 | ✅ | ❌ (4.6.1+) | ❌ | Penting untuk sistem legacy industri/pemerintah |
| Model Koneksi | Pool Koneksi | Multiplexing | Pool Koneksi | Masing-masing memiliki kasus penggunaannya |
| Cakupan Perintah | ~98% | ~95% | ~98% | Semua perintah terdokumentasi kecuali yang secara eksplisit tidak direncanakan |
| Pembungkus Antrean Pesan Bawaan | ✅ Lengkap | ❌ | 🔄 Sebagian | Antrean andal/tunda yang unik |
| Serialisasi Bawaan | ✅ | ❌ Manual | ❌ Manual | Mengurangi kode boilerplate |
| Adapter Khusus Penyedia Cloud | ✅ (Alibaba/Tencent/Huawei) | Generik | Generik | Dokumentasi khusus |
| Adapter Eksplisit Garnet | ✅ | ❌ | ❌ | Deteksi jenis + degradasi yang mulus |
| Adapter kvrocks | ✅ | ❌ | ❌ | Deteksi otomatis |
| Deteksi Otomatis Valkey | ✅ | ❌ | ❌ | INFO `server=valkey` / `valkey_version` |
| Tracing APM | ITracer + ActivitySource (net8.0+) | ActivitySource | ❌ | Integrasi OpenTelemetry native |
| RESP3 | ✅ | ✅ | ✅ | Diverifikasi melalui rangkaian uji RESP3 |

Lihat [Dokumen Analisis Kompetitif (中文)](Doc/竞品分析.md) untuk detailnya.

</details>

### Catatan rilis

- [ChangeLog.md](ChangeLog.md): riwayat versi (Tionghoa)
- [ChangeLog.en.md](ChangeLog.en.md): riwayat versi (Inggris)

## Berkontribusi

### Build dan pengujian

```bash
dotnet build NewLife.Redis/NewLife.Redis.csproj -c Release
dotnet test XUnitTest -c Release
```

- Pengujian integrasi memerlukan Redis aktif: atur `REDIS_CONNECTION` atau jalankan di `127.0.0.1:6379`; jika tidak, pengujian yang ditandai `[RedisFact]` / `[RedisTopologyFact]` akan dilewati secara otomatis.
- Smoke NativeAOT: `AotSmoke/`, CI di `.github/workflows/aot.yml`.
- Benchmark: `Samples/Benchmark`.

### Struktur repositori

| Direktori | Deskripsi |
| --- | --- |
| `NewLife.Redis/` | Sumber klien: pool koneksi, codec RESP, struktur data, dan antrean |
| `NewLife.Redis.Extensions/` | Integrasi ASP.NET Core: `IDistributedCache`, DI, dan perlindungan data |
| `NewLife.Extensions.Caching.Redis/` | Paket kompatibilitas ekstensi caching lama |
| `XUnitTest/` | Rangkaian uji xUnit (net11.0) |
| `AotSmoke/` | Proyek smoke NativeAOT |
| `Samples/` | Contoh Benchmark, WebDemo, QueueDemo, RedisSwitch, dan smoke mobile |
| `Doc/` | Kebutuhan, arsitektur, daftar fitur, dan dokumen topik |

### Rilis

Push tag berawalan `v` (misalnya `v7.0.2026.1024`) untuk memicu `.github/workflows/publish.yml`. Alur kerja mengemas `NewLife.Redis` dan `NewLife.Redis.Extensions`, menerbitkannya ke NuGet.org dan GitHub Packages, serta membuat GitHub Release yang catatannya berasal dari bagian `ChangeLog.md` yang sesuai; eksekusi manual hanya menerbitkan paket.

### Umpan balik

1. Sebelum mengirimkan, pastikan `dotnet build` dan pengujian yang relevan lulus, serta ikuti gaya kode dan konvensi commit repositori
2. PR: Jaga perubahan tetap minimal, tambahkan komentar dan deskripsi pengujian yang diperlukan
3. Issue: Sertakan versi, lingkungan runtime, dan skenario reproduksi minimal

Komunitas: Grup QQ 1600800 / 1600838; GitHub Discussions / Issues.

## Tim

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Didirikan pada tahun 2002, tim NewLife telah berkecimpung lebih dari dua dekade di ekosistem .NET dan IoT, memelihara hampir 100 proyek sumber terbuka (44 di antaranya menjadi inti peta ini), dan menghadirkan solusi perangkat lunak serta perangkat keras terintegrasi untuk industri energi, logistik, kesehatan, kendali industri, dan internet. Kami berpegang pada semboyan "belajar tidak mengenal senioritas — penguasaan yang mendatangkan rasa hormat".

Komponen sumber terbuka telah diunduh <!--nuget-total:start-->6.48M<!--nuget-total:end--> kali dari NuGet (seluruh ekosistem, per 2026-10).

Situs web: https://newlifex.com · Organisasi sumber terbuka: https://github.com/NewLifeX

<details>
<summary>Akun Resmi WeChat: 智能大石头 (pindai untuk mengikuti)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Lisensi

Lisensi MIT. Bebas digunakan secara komersial / dimodifikasi / didistribusikan ulang (tanpa otorisasi tambahan). Cukup pertahankan pemberitahuan hak cipta.

> Jika dokumen ini tidak mencakup kasus penggunaan Anda, silakan ajukan Issue — mari tingkatkan dokumentasi bersama!
