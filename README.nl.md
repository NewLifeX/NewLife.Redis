# NewLife.Redis — hoogperformante Redis-clientcomponent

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

`NewLife.Redis` is een **hoogperformante, hoogdoorvoerende en eenvoudig te integreren** .NET Redis-clientcomponent, gebouwd door het NewLife-team. Sinds 2017 draait de component stabiel op meerdere productieplatforms met miljarden records en hoge gelijktijdigheid, en verwerkt hij dagelijks **meer dan 80 miljard** commando-aanroepen.

> 📖 Volledige documentatie: [Vereisten (中文)](Doc/需求文档.md) | [Architectuur (中文)](Doc/架构文档.md) | [Functielijst (中文)](Doc/功能清单.md) | [Concurrentieanalyse (中文)](Doc/竞品分析.md) | [Garnet-compatibiliteit (中文)](Doc/Garnet兼容性.md) | [AOT-compatibiliteit (中文)](Doc/AOT兼容性分析.md)

> ⚠️ Deze vertaling kan verouderd zijn; de [English README](README.md) is de gezaghebbende versie.

**Inhoud**: [Snelstart](#snelstart) · [Hoofdfuncties](#hoofdfuncties) · [Ecosysteemkaart](#ecosysteemkaart) · [Documentatie](#documentatie) · [Bijdragen](#bijdragen) · [Team](#team) · [Licentie](#licentie)

## Snelstart

### Installatie

```bash
# Stable release
dotnet add package NewLife.Redis
# ASP.NET Core extensions
dotnet add package NewLife.Redis.Extensions
# Development release (includes prereleases)
dotnet add package NewLife.Redis --prerelease
```

### Basisgebruik

**Aanbevolen: singleton, thread-safe, gedurende de hele levensduur van de toepassing hergebruiken:**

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

**Modus met verbindingsreeks (aanbevolen voor configuratiecentra):**

```csharp
var rds = FullRedis.Create("server=127.0.0.1:6379;password=pass;db=0;timeout=3000");
```

### Platformondersteuning

| Item | Dekking |
| --- | --- |
| Doelframeworks | Eén pakket: net45, net461, netstandard2.0, netstandard2.1, net8.0; de extensies voegen netcoreapp3.1 → net11 toe |
| Besturingssysteem en architectuur | Windows, Linux, macOS, Android, iOS; x64, arm64, loongarch64, riscv64, s390x |
| NativeAOT | `net8.0` wordt geleverd met `IsAotCompatible`-controles; `AotSmoke/` plus de CI-smokematrix dekken win-x64 / linux-x64 / linux-arm64 / linux-la64 (LA64 via QEMU), terwijl win-arm64, macOS en musl-RID's native worden gecompileerd. linux-x64 en win-x64 zijn de blokkerende poorten, de overige staan onder observatie. Let op: JIT gebruikt System.Text.Json en NativeAOT gebruikt FastJson, waardoor de JSON-tekst van complexe objecten kan verschillen — zie [AOT-compatibiliteit](Doc/AOT兼容性分析.md) |

## Hoofdfuncties

<details>
<summary><b>Kern-engine</b> (7)</summary>

| Functie | Belangrijkste kenmerken |
| --- | --- |
| Bewezen op productieschaal | Meer dan 200 Redis-instanties in productie, met een dagpiek van meer dan 100 miljoen schrijfacties van bedrijfsobjecten en meer dan 80 miljard commando-aanroepen. |
| Lage latentie | Eén Get/Set-roundtrip duurt inclusief netwerk 200–600 µs. |
| Hoge doorvoer | Ingebouwde verbindingspool (tot 100.000 gelijktijdige verbindingen) met een synchrone RESP-parser en optionele automatische pipeline-bundeling. |
| Automatische herhaling en failover over meerdere adressen | Door komma's gescheiden knooppuntlijsten, snelle failover bij netwerkfouten en standaard een afschermingsvenster van 10 seconden. |
| Verwisselbare encoder | Standaard JSON (`RedisJsonEncoder`), via `IPacketEncoder` uitbreidbaar tot binaire serialisatie. |
| APM-tracing | Gedistribueerde tracing met `ITracer` plus prestatiemeters via `PerfCounter`. |
| Geen zware afhankelijkheden | Alleen het NewLife-ecosysteem (logboekregistratie, configuratie, serialisatie, beveiliging) bovenop de BCL. |

</details>

<details>
<summary><b>Gegevensstructuren</b> (10)</summary>

| Structuur | Belangrijkste kenmerken |
| --- | --- |
| String-KV + batch | MGET / MSET / INCR / APPEND / GETRANGE en verwante commando's. |
| List | LPUSH / RPOP / LRANGE / LMOVE. |
| Hash | HGET / HSET / HMGET / HSCAN. |
| Set | SADD / SMEMBERS / SUNION / SDIFF. |
| Sorted Set | ZADD / ZRANGE / ZPOPMIN / ZSCAN. |
| Stack | LIFO-wrapper bovenop List. |
| Stream | Volledig XADD / XREAD / XGROUP / XACK. |
| Geo | GEOADD / GEODIST / GEOSEARCH. |
| HyperLogLog | PFADD / PFCOUNT / PFMERGE. |
| Bitmap / Bitfield | SETBIT / BITCOUNT / BITFIELD (gepland). |

</details>

<details>
<summary><b>Berichtenwachtrijen en pub/sub</b> (7)</summary>

| Type | Belangrijkste kenmerken |
| --- | --- |
| `RedisQueue<T>` | Eenvoudige wachtrij met at-most-once-levering. |
| `RedisReliableQueue<T>` | At-least-once-levering met RPOPLPUSH + Ack-terugdraaiing. |
| `RedisDelayQueue<T>` | Vertraagde levering op basis van een Sorted Set. |
| `RedisStream<T>` | Geordende stream met consumentengroepen en XACK. |
| `MultipleConsumerGroupsQueue<T>` | Broadcast naar meerdere consumentengroepen. |
| `PubSub` + `RedisEventBus` | Realtime publiceren en abonneren. |
| RedLock gedistribueerd slot | Redlock-algoritme over meerdere instanties (in uitvoering). |

</details>

<details>
<summary><b>Clustering en hoge beschikbaarheid</b> (7)</summary>

| Modus | Belangrijkste kenmerken |
| --- | --- |
| Standalone | Directe verbinding met één instantie, met minimale overhead. |
| Master-replica-replicatie | Lees-/schrijfscheiding en failover. |
| Sentinel | Sentinel-detectie met automatische masterswitch. |
| Native Cluster | CRC16-slotroutering met MOVED/ASK-omleiding. |
| kvrocks | Past zich automatisch aan de kvrocks-opslagengine aan. |
| Garnet | Detecteert Microsoft Garnet automatisch en degradeert netjes wanneer een functie ontbreekt. |
| Valkey | Gedetecteerd via de INFO van de server. |

</details>

<details>
<summary><b>Protocol- en servercompatibiliteit</b> (7)</summary>

| Mogelijkheid | Belangrijkste kenmerken |
| --- | --- |
| RESP2 | Simple string, error, integer, bulk string en array volledig geïmplementeerd. |
| RESP3 | Map / Set / Double / Boolean / Null / Blob Error, onderhandeld via de HELLO-handshake (Redis 6.0+). |
| Redis 2.8 – 7.x | Gangbare commando's van elke versie, inclusief COPY / GETDEL / GETEX / GEOSEARCH vanaf 6.2. |
| ACL-authenticatie | Aanmelding met gebruikersnaam plus wachtwoord vanaf Redis 6.0. |
| Transacties | MULTI / EXEC / WATCH. |
| Lua-scripts | EVAL / EVALSHA. |
| Redis Functions | FCALL / FUNCTION (gepland). |

</details>

<details>
<summary><b>Cloud, beveiliging en observeerbaarheid</b> (8)</summary>

| Mogelijkheid | Belangrijkste kenmerken |
| --- | --- |
| Alibaba Cloud KVStore / Tair | Standaardeditie, ACL, SSL en richtlijnen voor de proxy-modus plus Tair-structuren (TairString / TairHash / TairZSet). |
| Tencent Cloud Redis | Gebruikt de instantie-ID als gebruikersnaam (`instanceId:password`). |
| Huawei Cloud DCS | Verschillen tussen master/standby, SSL en clustereditie (geen SELECT in clustermodus). |
| TLS/SSL | Configureerbare protocolversie en wederzijdse TLS met clientcertificaten. |
| Gestructureerde logboekregistratie | Componentlog (`Log`) en log op protocolniveau (`ClientLog`). |
| Prestatiemeters | `PerfCounter` rapporteert bewerkingen per seconde, latentie en foutpercentage. |
| APM-tracing | Overal `ITracer`-spans plus een `ActivitySource` (net8.0+) voor OpenTelemetry. |
| Bescherming van verbindingsreeksen | `ProtectedKey` ontsleutelt wachtwoorden die in verbindingsreeksen zijn opgenomen. |

</details>

<details>
<summary><b>Platform en integratie</b> (5)</summary>

| Mogelijkheid | Belangrijkste kenmerken |
| --- | --- |
| Multi-target | net45 / net461 / netstandard2.0 / netstandard2.1 / net8.0; extensiepakketten dekken netcoreapp3.1 → net11. |
| Sterke naamgeving | Ondertekend met `newlife.snk`, zodat assembly's opnieuw kunnen worden gebouwd en vervangen. |
| NativeAOT | Statische `IsAotCompatible`-controles, het project `AotSmoke/` en een CI-matrix met meerdere RID's. |
| ASP.NET Core-pakket | `NewLife.Redis.Extensions` registreert `IDistributedCache` en `FullRedis` via `AddRedisCaching`. |
| DataProtection | `PersistKeysToRedis` slaat dataprotectiesleutels op in Redis. |

</details>

## Ecosysteemkaart

NewLife is een gelaagd ecosysteem van onafhankelijk geversioneerde open-sourceprojecten. De onderstaande kaart wordt woordelijk gedeeld door elke NewLife-repository; elk project linkt naar zijn repository en zijn primaire NuGet-pakket.

| Project | Wat het doet | Downloads |
| --- | --- | --- |
| **Fundament** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Logboekregistratie, configuratie, caching, netwerken, serialisatie, planning en APM-tracing. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Data-middleware: enkele tabellen op de schaal van tientallen miljarden rijen, automatische sharding, lees-/schrijfsplitsing, meer dan 10 databases. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Hoogperformante netwerkbibliotheek: 1,77 miljoen pps / 14,5 Gbps op één machine (TCP 1KB, 2026-10), 4 miljoen langdurige TCP-verbindingen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Protocolcommunicatie en RPC-framework voor client/server-toepassingen en IoT-apparaten. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Installeert .NET-toepassingen als OS-daemons: Windows-services en Linux-systemd. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | `dotnet new`-projectsjablonen voor console-, web-, API-, service-, data- en IoT-projecten. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Data en messaging** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Redis-client met latentie in microseconden, miljoenen bewerkingen per seconde en ingebouwde berichtenwachtrijen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Volledig beheerde RocketMQ-client voor Apache RocketMQ en Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | MQTT-client en -server, inclusief connectiviteit met Alibaba Cloud IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Hybride database in C#: ingebed of via het netwerk, relationeel, tijdreeksen, berichtenwachtrij en KV in één. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | MySql-stuurprogramma en hulplaag bovenop de NewLife-gegevensstack. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Volledig beheerd TDengine ADO.NET-stuurprogramma met REST-, WebSocket- en native RPC-transport, zonder native afhankelijkheden. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Zuiver C# ADO.NET-stuurprogramma voor Presto/Trino zonder afhankelijkheden van derden, met XCode-ORM-integratie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web en gedistribueerd** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Snel framework voor beheerplatforms: machtigingen, SSO, OAuth-server en CRUD-scaffolding. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Ontkoppeld front-endvoorbeeld voor Cube: WebAPI-backend met Swagger plus React-, Vue- en Blazor-clients. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Gedistribueerd serviceplatform: knooppuntbeheer, APM, configuratiecentrum, registry en releasecentrum. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Platform voor gedistribueerde taken en realtime gegevensplanning met sharding, herhalingen en backfill. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI en vision** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Uniforme client voor 46 LLM-aanbieders plus ChatAI, een direct bruikbare webchattoepassing. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Volledig beheerde imaging-basis: pixelmodel, codec-contracten, tekenen en metadata zonder native afhankelijkheden. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Vision-algoritmen: OCR, barcodes, objectdetectie en gezichtsherkenning bovenop NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Tabelgebaseerd machine learning voor .NET: zet databasetabellen en Excel-bladen om in inzetbare voorspellings- en classificatiemodellen. | — |
| **Industrie en IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | IoT-standaardbibliotheek met protocolcontracten en apparaatabstracties. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Modbus TCP/RTU/ASCII-implementatie bovenop NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Siemens-PLC-protocol bovenop NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Omron-PLC-protocol bovenop NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Mitsubishi Melsec-PLC-protocol bovenop NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Communicatiestuurprogramma voor Schneider-PLC's, gebouwd op Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | OPC-client voor industriële gegevenstoegang. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | BACnet-protocolstack voor gebouwautomatisering. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | LoRaWAN-protocol met laag energieverbruik voor IoT-verbindingen over lange afstand. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Lichtgewicht open-source-IoT-platform met gateway- en apparaatbeheer. | — |
| **Voertuigtelemetrie** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | JT/T 808-protocol voor voertuigpositionering: meer dan 70 berichtlichamen, 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | JT/T 809-platform-naar-platformprotocol voor vervoersautoriteiten. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078-voertuigvideo: RTP-parsing, FLV/fMP4-remuxing en live streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Domeincomponenten** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Eén pakket voor Excel, Word, PPT, PDF en meer dan 15 documentindelingen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Platformonafhankelijke audio: codecs, apparaat-I/O, DSP, containers en streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Videocodecs, containerindelingen, frameverwerking en streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Uniforme interface voor Baidu, AMap, Tencent en Tianditu met geocodering en coördinatenconversie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | IPv4-geolocatie met een offline memory-mapped database en een online-API als terugvaloptie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Bibliotheek voor het herkennen van Chinese feestdagen en compensatiewerkdagen, met ingebouwde jaarlijkse gegevens en ondersteuning voor maanfeesten, volledig offline. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Hulpmiddelen en producten** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Ontwikkelaarstoolbox: netwerk, seriële poort, crypto, regex, Modbus en MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Uitbreidingen voor unit-tests: testbasisklassen, datagestuurde tests en hulpmiddelen voor dependency injection. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Zelf gehost Git-systeem voor broncodebeheer. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Installeert automatisch de juiste .NET-runtime wanneer het vanuit een oudere host wordt gestart. | — |

> Badges tonen het primaire pakket van elk project; thema-, extensie- en satellietpakketten staan op de bijbehorende NuGet-pagina's. De meer dan 30 pakketten die hier niet zijn vermeld (FTP, Office-extensies, protocolstuurprogramma's en meer) zijn beschikbaar binnen de [NewLifeX-organisatie](https://github.com/NewLifeX) en op [newlifex.com](https://newlifex.com).

## Documentatie

**NewLife.Redis** biedt .NET-ontwikkelaars Redis-toegang over de hele levenscyclus:

- **Volledig protocol**: Implementeert RESP2, dekt alle gangbare commando's van Redis 2.8 tot 7.x en ondersteunt alle gegevensstructuren: String / List / Hash / Set / Sorted Set / Stream / Geo / HyperLogLog.
- **Berichtenwachtrijen**: Ingebouwde eenvoudige wachtrij, **betrouwbare wachtrij (RPOPLPUSH + Ack-semantiek)**, vertraagde wachtrij en Stream-wachtrij met meerdere consumentengroepen — direct bruikbaar, geen eigen implementatie nodig.
- **Clustering en hoge beschikbaarheid**: Ondersteunt Standalone / Master-Replica / Sentinel / Native Cluster, met automatische failover.
- **Adapters voor cloudproviders**: Speciale configuratie en aanpassing voor **Alibaba Cloud KVStore / Tencent Cloud Redis / Huawei Cloud DCS**, inclusief proxy-modus, ACL-authenticatie, SSL-versleuteling, speciale authenticatieformaten en andere verschillen.
- **Compatibele implementaties**: Detecteert Microsoft Garnet, kvrocks en andere Redis-compatibele servers automatisch en degradeert netjes met duidelijke alternatieven wanneer een functie niet wordt ondersteund.
- **Brede frameworkondersteuning**: Eén pakket dekt **.NET Framework 4.5 tot .NET 11+**, geschikt voor industriële besturing, overheid, IoT en andere legacy-scenario's.

### Handleidingen

- [Vereisten (中文)](Doc/需求文档.md): visie, doelen en functionele vereisten
- [Architectuur (中文)](Doc/架构文档.md): gelaagdheid, componenten en belangrijke ontwerpbeslissingen
- [Functielijst (中文)](Doc/功能清单.md): implementatie-, test- en commentaarstatus van elke functie
- [Concurrentieanalyse (中文)](Doc/竞品分析.md): vergelijking met gangbare Redis-clients
- [Garnet-compatibiliteit (中文)](Doc/Garnet兼容性.md): ondersteund bereik en nette degradatie
- [AOT-compatibiliteit (中文)](Doc/AOT兼容性分析.md): NativeAOT-bereik en gemeten conclusies
- [Lokalisatie (中文)](Doc/多语言本地化.md): berichtmodel voor uitzonderingen en logboeken
- [RedisSwitch-integratie (中文)](Doc/RedisSwitch项目说明.md): hulpmiddel voor Redis-omschakeling zonder downtime
- [GC-allocatieanalyse (中文)](Doc/dotMemory分析Redis的GC分配.md): dotMemory-metingen
- [Officiële site](https://newlifex.com/core/redis): componentpagina en online documentatie

### Protocol- en versieondersteuning

#### RESP-protocolondersteuning

| Protocol | Status | Beschrijving |
|----------|--------|-------------|
| RESP2 | ✅ Volledig ondersteund | Simple String / Error / Integer / Bulk String / Array |
| RESP3 | ✅ Volledig ondersteund | Map / Set / Double / Boolean / Null / Blob Error-typen, onderhandeld via de HELLO-handshake (Redis 6.0+) |

#### Functieondersteuning per Redis-versie

| Redis-versie | Belangrijkste functies | Status |
|---------------|--------------|--------|
| 2.8 | Basiscommando's, SCAN, HyperLogLog, Pub/Sub | ✅ Volledig ondersteund |
| 3.0 | Native Cluster, CRC16-shardroutering | ✅ Volledig ondersteund |
| 3.2 | GEO-ruimtelijke gegevens | ✅ Volledig ondersteund |
| 4.0 | UNLINK asynchroon verwijderen, MODULE | 🔄 Gedeeltelijk ondersteund |
| 5.0 | Stream-gegevensstructuur (volledige XADD/XREAD/XGROUP/XACK) | ✅ Volledig ondersteund |
| 6.0 | ACL-toegangscontrole, TLS/SSL, LMOVE, RESET | ✅ Volledig ondersteund |
| 6.2 | COPY, GETDEL, GETEX, GEOSEARCH | ✅ Kerncommando's ondersteund |
| 7.0 | Functions (FCALL), LMPOP/ZMPOP, gesharde Pub/Sub | 🔄 Gepland |
| 7.2 | SSUBSCRIBE / SPUBLISH | 🔄 Gepland |

### Architectuur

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

Beschrijving van de kernklassen:

| Klasse | Rol |
|-------|------|
| `Redis` | Kernclient: verbindingspool, failover over meerdere knooppunten, pipeline, configuratiebeheer |
| `FullRedis` | Uitgebreide client: clusterroutering, sleutelprefix, fabrieksmethoden voor gegevensstructuren |
| `RedisClient` | RESP-protocoleenheid: TCP-verbinding, coderen en decoderen van commando's (intern, door de pool beheerd) |
| `RedisList<T>` etc. | Generieke wrappers voor gegevensstructuren met een uniforme coderingsstrategie |
| `RedisReliableQueue<T>` | Betrouwbare berichtenwachtrij (RPOPLPUSH + Ack-bevestiging) |
| `RedisStream<T>` | Stream-wachtrij (Redis 5.0+, modus met consumentengroepen) |
| `IPacketEncoder` | Verwisselbare coderings- en decoderingsstrategie |

### Gebruiksvoorbeelden

Elk voorbeeld hieronder werkt met een actieve `FullRedis`-instantie die in [Snelstart](#snelstart) is aangemaakt.

<details>
<summary><b>Basisbewerkingen</b></summary>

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
<summary><b>Gegevensstructuren</b></summary>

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

> Opmerking: de basis-`Redis`-instantie ondersteunt alleen KV-bewerkingen. Gebruik `FullRedis` voor geavanceerde collecties.

</details>

<details>
<summary><b>Pipeline en automatische batching</b></summary>

Een pipeline vermindert het aantal netwerk-roundtrips (RTT) aanzienlijk en verbetert de doorvoer van bulkbewerkingen:

```csharp
// Explicit pipeline
rds.StartPipeline();
for (var i = 0; i < 1000; i++) rds.Set($"p:{i}", i);
var results = rds.StopPipeline(true);
```

**Automatische modus** (aanbevolen voor productie):

```csharp
rds.AutoPipeline = 100;    // Auto-commit when 100 write operations accumulate
rds.FullPipeline = true;   // Both reads and writes enter the pipeline (throughput-first scenarios)
```

</details>

<details>
<summary><b>Berichtenwachtrijen</b></summary>

#### Eenvoudige wachtrij

```csharp
var queue = rds.GetQueue<OrderMsg>("orders");

// Producer
queue.Add(new OrderMsg { OrderId = "12345", Amount = 99.9m });

// Consumer (blocking wait; timeout=0 means block indefinitely)
var msg = queue.TakeOne(timeout: 30);
```

#### Betrouwbare wachtrij (at-least-once-semantiek)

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

#### Vertraagde wachtrij

```csharp
var delay = rds.GetDelayQueue<OrderMsg>("orders:delay");

// Available for consumption after 60 seconds
delay.Add(new OrderMsg { OrderId = "12345" }, delay: 60);

// Consume (auto-waits for due messages)
var msg = delay.TakeOne(timeout: 5);
```

#### Stream-wachtrij (Redis 5.0+, meerdere consumentengroepen)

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
<summary><b>Publiceren / abonneren</b></summary>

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
<summary><b>Clustering en hoge beschikbaarheid</b></summary>

#### Failover over meerdere adressen

```csharp
// Comma-separated addresses; auto-failover on network errors;
// switches back to the primary node after 60 seconds
var rds = new FullRedis("10.0.0.1:6379,10.0.0.2:6379,10.0.0.3:6379", "pass", 0)
{
    ShieldingTime = 10,   // Shield unavailable nodes for 10 seconds (default)
    Retry = 3,            // Retry count (default)
};
```

#### Automatische detectie van de clustermodus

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
<summary><b>Adapters voor cloudproviders</b></summary>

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

**Algemene opmerkingen voor cloudproviders:**
- Proxy-modus van publieke clouds: houd `AutoDetect = false` (standaard) om automatische detectie van interne knooppunten te voorkomen
- Verbindingsquota: elke cloudprovider en elke instantiegrootte heeft verbindingslimieten; stem de parameter `Max` van de pool daarop af
- TCP-keepalive: Huawei Cloud hanteert standaard een TCP-idle-time-out van 300 seconden; stel `Timeout` onder die waarde in en stuur periodiek een PING

</details>

<details>
<summary><b>Serialisatie en encoders</b></summary>

Standaardencoder: `RedisJsonEncoder` (ingebouwde JSON-host), direct bruikbaar zonder extra configuratie.

```csharp
// Inspect current JSON configuration
var jsonHost = RedisJsonEncoder.GetJsonHost();

// Switch to a custom encoder (e.g., MessagePack)
rds.Encoder = new MyMessagePackEncoder();
```

Primitieve typen (`String` / `Int32` / `Int64` / `Double` / `Boolean`) worden rechtstreeks geserialiseerd zonder door JSON te gaan, voor maximale prestaties.

</details>

<details>
<summary><b>Beveiliging en authenticatie</b></summary>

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
<summary><b>Observeerbaarheid</b></summary>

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
<summary><b>Extensiepakketten</b></summary>

`NewLife.Redis.Extensions` biedt diepe ASP.NET Core-integratie:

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
<summary><b>Garnet-compatibiliteit</b></summary>

NewLife.Redis ondersteunt de hoogperformante Redis-compatibele server [Garnet](https://github.com/microsoft/garnet) van Microsoft volledig, met automatische detectie en nette degradatie.

```csharp
var redis = new FullRedis("127.0.0.1:7000", null, 0);

// Auto-detect server type
if (redis.IsGarnet)
    Console.WriteLine("Connected to Garnet server");

Console.WriteLine($"Server type: {redis.ServerType}");  // Redis / Garnet / Unknown
Console.WriteLine($"Server version: {redis.Version}");
```

| Functie | Garnet-ondersteuningsstatus |
|---------|----------------------|
| String / List / Hash / Set / Sorted Set | ✅ Volledig ondersteund |
| HyperLogLog / Geo | ✅ Volledig ondersteund |
| Pub/Sub / Transacties / Lua-scripts | ✅ Volledig ondersteund |
| Pipeline | ✅ Volledig ondersteund |
| `RedisQueue<T>` / `RedisDelayQueue<T>` | ✅ Volledig ondersteund |
| `RedisReliableQueue<T>` | ✅ Volledig ondersteund |
| `RedisStream<T>` | ❌ Garnet ondersteunt Stream nog niet; er wordt automatisch een `NotSupportedException` met voorgestelde alternatieven gegenereerd |

Zie: [Garnet-compatibiliteitsdocumentatie (中文)](Doc/Garnet兼容性.md)

</details>

### Naslagwerk

<details>
<summary><b>Implementatiestatus van de functies</b></summary>

> Legenda: ✅ Voltooid | 🔄 Gepland | ❌ Expliciet niet gepland

#### Gegevensstructuren

| Structuur | Status | Beschrijving |
|-----------|--------|-------------|
| String-KV + batch | ✅ | MGET/MSET/INCR/APPEND/GETRANGE, enz. |
| List | ✅ | LPUSH/RPOP/LRANGE/LMOVE, enz. |
| Hash | ✅ | HGET/HSET/HMGET/HSCAN, enz. |
| Set | ✅ | SADD/SMEMBERS/SUNION/SDIFF, enz. |
| Sorted Set | ✅ | ZADD/ZRANGE/ZPOPMIN/ZSCAN, enz. |
| Stream | ✅ | Volledige XADD/XREAD/XGROUP/XACK |
| Geo | ✅ | GEOADD/GEODIST/GEOSEARCH, enz. |
| HyperLogLog | ✅ | PFADD/PFCOUNT/PFMERGE |
| Bitmap / Bitfield | 🔄 | SETBIT/BITCOUNT/BITFIELD |

#### Berichtenwachtrijen

| Wachtrijtype | Status | Leveringssemantiek |
|------------|--------|-------------------|
| `RedisQueue<T>` | ✅ | Hoogstens één keer |
| `RedisReliableQueue<T>` | ✅ | Minstens één keer (RPOPLPUSH + Ack) |
| `RedisDelayQueue<T>` | ✅ | Vertraagde levering (Sorted Set) |
| `RedisStream<T>` | ✅ | Geordend + consumentengroep + XACK |
| `MultipleConsumerGroupsQueue<T>` | ✅ | Broadcast naar meerdere consumentengroepen |
| `PubSub` + `RedisEventBus` | ✅ | Realtime push |
| RedLock gedistribueerd slot | 🔄 | Redlock-algoritme over meerdere instanties |

#### Clusterondersteuning

| Modus | Status |
|------|--------|
| Standalone | ✅ |
| Master-replica-replicatie | ✅ |
| Sentinel | ✅ |
| Native Cluster | ✅ |
| kvrocks automatisch aangepast | ✅ |
| Garnet automatische detectie | ✅ |
| Valkey automatische detectie | ✅ |

#### Protocol en geavanceerde functies

| Functie | Status |
|---------|--------|
| RESP2 volledige ondersteuning | ✅ |
| RESP3 | ✅ |
| SSL/TLS | ✅ |
| ACL-authenticatie | ✅ |
| Transacties MULTI/EXEC/WATCH | ✅ |
| Lua-scripts EVAL/EVALSHA | ✅ |
| Redis Functions | 🔄 Gepland |
| Pipeline (expliciet + automatisch) | ✅ |
| Patroonabonnement PSUBSCRIBE | 🔄 |
| UNLINK asynchroon verwijderen | 🔄 |

</details>

<details>
<summary><b>Prestatiebenchmarks</b></summary>

Ingebouwde benchmark in de bron (`Samples/Benchmark`), typische resultaten (40 logische processors, lokale Redis 7.0):

```
Write 400,000 items | 4 threads  | ~576,368 ops/s
Read  800,000 items | 8 threads  | ~647,249 ops/s
Delete 800,000 items | 8 threads | ~1,011,378 ops/s
Batch Write (pipeline) | 4 threads | ~1,800,000 ops/s
```

Handmatige benchmark-trigger:

```csharp
rds.Bench(rand: true, batch: 100);  // Random keys + batch optimization
```

> De werkelijke prestaties zijn afhankelijk van netwerk-RTT, waardeformaat en complexiteit van de serialisatie. Het wordt aanbevolen om afzonderlijke waarden tussen 1–1,4 KB te houden.

</details>

<details>
<summary><b>Best practices</b></summary>

- **Singleton-hergebruik**: `FullRedis` heeft een interne verbindingspool; gebruik bij voorkeur één instantie voor de hele levensduur van de toepassing — maak niet elke keer een `new`
- **Sleutelontwerp**: Gebruik `:` als hiërarchisch scheidingsteken, bijvoorbeeld `user:1001:profile`; gebruik `Prefix` voor naamruimte-isolatie in productie
- **Eerst batchen**: Geef de voorkeur aan `GetAll/SetAll` boven lussen met bewerkingen per sleutel; gebruik `AutoPipeline` om schrijfbewerkingen automatisch samen te voegen
- **Waardeformaat**: Houd waarden binnen 1–2 KB; splits grote objecten, comprimeer ze of gebruik Hash voor opslag per veld
- **Betrouwbaar consumeren**: Gebruik in productie `RedisReliableQueue<T>` in plaats van een eenvoudige List om berichtverlies te voorkomen
- **Cloudproviders**: Houd `AutoDetect = false` op publieke clouds om problemen met interne knooppuntadressen te voorkomen
- **Monitoring**: Schakel in productie `Counter`-statistieken in; schakel `ClientLog` alleen in bij foutopsporing om overhead van logboekregistratie op het hete pad te voorkomen
- **SSL**: Schakel TLS-versleuteld transport in op publieke clouds en in productieomgevingen

</details>

<details>
<summary><b>FAQ</b></summary>

**V: Wordt sharding van Redis Cluster ondersteund?**
A: Ja. `FullRedis` detecteert de clustermodus automatisch met `AutoDetect=true`. CRC16-routering en MOVED/ASK-omleidingen zijn volledig geïmplementeerd. Behoud voor de proxy-modus van publieke clouds de standaardwaarde `AutoDetect=false`.

**V: Hoe verhoudt het zich tot StackExchange.Redis?**
A: NewLife.Redis gebruikt een verbindingspoolmodel (in plaats van multiplexing bij StackExchange) voor intuïtiever verbindingsgedrag. De ingebouwde wrappers voor berichtenwachtrijen (betrouwbare wachtrij / vertraagde wachtrij) zijn een belangrijk onderscheidend kenmerk. Ook .NET Framework 4.5 wordt ondersteund. Zie [Concurrentieanalyse (中文)](Doc/竞品分析.md).

**V: Hoe ga je om met trage query's door grote waarden?**
A: Splits gegevensstructuren (bijvoorbeeld Hash per veld) + batchgewijs lezen/schrijven + binaire encoder + begrens `MaxMessageSize` (standaardlimiet 1 MB).

**V: Wat als de verbindingspool uitgeput raakt?**
A: Het standaardmaximum is 100.000 verbindingen; normale werkbelastingen bereiken dat niet. De pool is configureerbaar via `Redis.PoolConfig` (`RedisPoolConfig`): minimale inactieve verbindingen / maximale capaciteit / opruimtijd voor inactieve verbindingen / maximale levensduur / wachttijd bij uitlenen. Verbindingen die langer dan `IdleTime` inactief zijn, worden bij het uitlenen proactief met een PING gecontroleerd; verlaag voor master-slave-wisselingen of rolling proxy-updates `MaxLifetime` om verbindingen sneller te recyclen. Bij wachttijd-time-outs controleer je op verbindingslekken (ontbrekende `Dispose`) of bewerkingen die verbindingen buitensporig lang vasthouden.

**V: Waarom mislukken verbindingen bij Alibaba Cloud / Tencent Cloud?**
A: Controleer: ① Staat `AutoDetect` op `false` (de juiste standaardwaarde)? ② Is het authenticatieformaat correct (Tencent Cloud vereist `username=instanceId`)? ③ Staan de netwerkbeveiligingsgroep / whitelist de client-IP toe? ④ Verbiedt de clustereditie het gebruik van SELECT om van database te wisselen?

**V: Ondersteunt Garnet alle functies?**
A: Basisbewerkingen, List/Hash/Set/ZSet/HLL/Geo en wachtrijen worden allemaal ondersteund. Stream wordt nog niet ondersteund en genereert automatisch een `NotSupportedException` met de suggestie om `RedisQueue<T>` als alternatief te gebruiken.

</details>

<details>
<summary><b>Routekaart</b></summary>

- [x] ~~RESP3-protocolondersteuning~~ (voltooid)
- [ ] Redis Functions (FCALL/FUNCTION als vervanging van Lua-scripts)
- [ ] LMPOP / ZMPOP (batch-pop vanaf Redis 7.0)
- [ ] Gedistribueerd RedLock-slot over meerdere instanties
- [ ] Bitmap-/Bitfield-bewerkingen
- [ ] Volledige implementatie van patroonabonnement PSUBSCRIBE
- [ ] UNLINK asynchroon verwijderen
- [ ] Adapter voor Prometheus-metriekexport
- [x] Alibaba Cloud Tair-extensie (TairString / TairHash / TairZSet ondersteund)
- [ ] Adapter voor knooppuntadrestoewijzing van de Huawei Cloud DCS-clustereditie
- [x] ~~Pub/Sub~~ (voltooid)
- [x] ~~RedisStream met meerdere consumentengroepen~~ (voltooid)
- [x] ~~Detectie van het Garnet-servertype~~ (voltooid)

Feedback en functieverzoeken zijn welkom via Issue / PR.

</details>

<details>
<summary><b>Vergelijking met concurrenten</b></summary>

| Mogelijkheid | NewLife.Redis | StackExchange.Redis | FreeRedis | Opmerkingen |
|------------|--------------|---------------------|-----------|-------|
| .NET Framework 4.5 | ✅ | ❌ (4.6.1+) | ❌ | Cruciaal voor legacy-systemen in industrie en overheid |
| Verbindingsmodel | Verbindingspool | Multiplexing | Verbindingspool | Elk model heeft zijn eigen toepassingsgebied |
| Commando-dekking | ~98% | ~95% | ~98% | Alle gedocumenteerde commando's behalve de expliciet niet-geplande |
| Ingebouwde wrappers voor berichtenwachtrijen | ✅ Compleet | ❌ | 🔄 Gedeeltelijk | Unieke betrouwbare en vertraagde wachtrijen |
| Ingebouwde serialisatie | ✅ | ❌ Handmatig | ❌ Handmatig | Vermindert boilerplate-code |
| Gespecialiseerde adapters voor cloudproviders | ✅ (Alibaba/Tencent/Huawei) | Generiek | Generiek | Eigen documentatie |
| Expliciete Garnet-adapter | ✅ | ❌ | ❌ | Typedetectie + nette degradatie |
| kvrocks-adapter | ✅ | ❌ | ❌ | Automatische detectie |
| Valkey automatische detectie | ✅ | ❌ | ❌ | INFO `server=valkey` / `valkey_version` |
| APM-tracing | ITracer + ActivitySource (net8.0+) | ActivitySource | ❌ | Native OpenTelemetry-integratie |
| RESP3 | ✅ | ✅ | ✅ | Geverifieerd met de RESP3-testsuite |

Zie het [document met de concurrentieanalyse (中文)](Doc/竞品分析.md) voor details.

</details>

### Releaseopmerkingen

- [ChangeLog.md](ChangeLog.md): versiegeschiedenis (Chinees)
- [ChangeLog.en.md](ChangeLog.en.md): versiegeschiedenis (Engels)

## Bijdragen

### Bouwen en testen

```bash
dotnet build NewLife.Redis/NewLife.Redis.csproj -c Release
dotnet test XUnitTest -c Release
```

- Integratietests vereisen een draaiende Redis: stel `REDIS_CONNECTION` in of start er een op `127.0.0.1:6379`; anders worden tests met `[RedisFact]` / `[RedisTopologyFact]` automatisch overgeslagen.
- NativeAOT-smoke: `AotSmoke/`, CI in `.github/workflows/aot.yml`.
- Benchmarks: `Samples/Benchmark`.

### Repository-indeling

| Map | Beschrijving |
| --- | --- |
| `NewLife.Redis/` | Clientbronnen: verbindingspool, RESP-codec, gegevensstructuren en wachtrijen |
| `NewLife.Redis.Extensions/` | ASP.NET Core-integratie: `IDistributedCache`, DI en gegevensbescherming |
| `NewLife.Extensions.Caching.Redis/` | Compatibiliteitspakket voor de oudere caching-extensie |
| `XUnitTest/` | xUnit-testsuite (net11.0) |
| `AotSmoke/` | NativeAOT-smokeproject |
| `Samples/` | Voorbeelden voor benchmark, WebDemo, QueueDemo, RedisSwitch en mobiele smoke |
| `Doc/` | Vereisten, architectuur, functielijst en themadocumenten |

### Release

Push een tag met het voorvoegsel `v` (bijvoorbeeld `v7.0.2026.1024`) om `.github/workflows/publish.yml` te starten. De workflow pakt `NewLife.Redis` en `NewLife.Redis.Extensions`, publiceert ze naar NuGet.org en GitHub Packages en maakt een GitHub Release waarvan de opmerkingen uit het bijbehorende gedeelte van `ChangeLog.md` komen; een handmatige uitvoering publiceert alleen de pakketten.

### Feedback

1. Controleer vóór het indienen dat `dotnet build` en de relevante tests slagen, en volg de codestijl en commitconventies van de repository
2. PR's: houd wijzigingen minimaal en voeg noodzakelijke opmerkingen en testbeschrijvingen toe
3. Issues: geef de versie, de runtimeomgeving en een minimaal reproductiescenario op

Community: QQ-groepen 1600800 / 1600838; GitHub Discussions / Issues.

## Team

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Het NewLife-team is opgericht in 2002 en werkt al meer dan twee decennia aan het .NET- en IoT-ecosysteem. Het onderhoudt bijna 100 open-sourceprojecten (waarvan 44 kernprojecten in deze kaart) en levert geïntegreerde software- en hardwareoplossingen voor de energie-, logistiek-, gezondheidszorg-, industriële automatiserings- en internetsector. Ons motto is “leren kent geen anciënniteit — beheersing verdient respect”.

De open-sourcecomponenten zijn <!--nuget-total:start-->6.48M<!--nuget-total:end--> keer gedownload van NuGet (ecosysteembreed, stand 2026-10).

Website: https://newlifex.com · Open-sourceorganisatie: https://github.com/NewLifeX

<details>
<summary>WeChat-officieel account: 智能大石头 (scan om te volgen)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Licentie

MIT-licentie. Vrij voor commercieel gebruik / wijzigen / herdistribueren (geen extra autorisatie nodig). Behoud alleen de auteursrechtvermelding.

> Als dit document je gebruiksscenario niet dekt, dien dan gerust een Issue in — laten we de documentatie samen verbeteren!
