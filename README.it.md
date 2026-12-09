# NewLife.Redis — componente client Redis ad alte prestazioni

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

`NewLife.Redis` è un componente client Redis per .NET **ad alte prestazioni, ad alto throughput e facile da integrare**, sviluppato dal team NewLife. Dal 2017 funziona stabilmente su più piattaforme di produzione che gestiscono miliardi di record e un'elevata concorrenza, elaborando **oltre 80 miliardi** di chiamate a comando al giorno.

> 📖 Documentazione completa: [Requisiti (中文)](Doc/需求文档.md) | [Architettura (中文)](Doc/架构文档.md) | [Elenco delle funzionalità (中文)](Doc/功能清单.md) | [Analisi competitiva (中文)](Doc/竞品分析.md) | [Compatibilità con Garnet (中文)](Doc/Garnet兼容性.md) | [Compatibilità con AOT (中文)](Doc/AOT兼容性分析.md)

> ⚠️ Questa traduzione può essere meno aggiornata; il [README in inglese](README.md) è la versione di riferimento.

**Indice**: [Avvio rapido](#avvio-rapido) · [Funzionalità principali](#funzionalità-principali) · [Mappa dell'ecosistema](#mappa-dellecosistema) · [Documentazione](#documentazione) · [Contribuire](#contribuire) · [Team](#team) · [Licenza](#licenza)

## Avvio rapido

### Installazione

```bash
# Stable release
dotnet add package NewLife.Redis
# ASP.NET Core extensions
dotnet add package NewLife.Redis.Extensions
# Development release (includes prereleases)
dotnet add package NewLife.Redis --prerelease
```

### Utilizzo di base

**Consigliato: singleton, thread-safe, riutilizzato per tutta la durata dell'applicazione:**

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

**Modalità con stringa di connessione (consigliata per i centri di configurazione):**

```csharp
var rds = FullRedis.Create("server=127.0.0.1:6379;password=pass;db=0;timeout=3000");
```

### Supporto delle piattaforme

| Elemento | Copertura |
| --- | --- |
| Framework di destinazione | Un unico pacchetto: net45, net461, netstandard2.0, netstandard2.1, net8.0; le estensioni aggiungono netcoreapp3.1 → net11 |
| Sistema operativo e architettura | Windows, Linux, macOS, Android, iOS; x64, arm64, loongarch64, riscv64, s390x |
| NativeAOT | `net8.0` viene distribuito con i controlli `IsAotCompatible`; `AotSmoke/` e la matrice smoke della CI coprono win-x64 / linux-x64 / linux-arm64 / linux-la64 (LA64 tramite QEMU), mentre win-arm64, macOS e i RID musl vengono compilati nativamente. linux-x64 e win-x64 sono i gate bloccanti, gli altri sono sotto osservazione. Nota: il JIT usa System.Text.Json e NativeAOT usa FastJson, quindi il testo JSON degli oggetti complessi può differire — vedi [Compatibilità AOT](Doc/AOT兼容性分析.md) |

## Funzionalità principali

<details>
<summary><b>Motore principale</b> (7)</summary>

| Funzionalità | Caratteristiche principali |
| --- | --- |
| Collaudato su larga scala | Oltre 200 istanze Redis in produzione, con un picco giornaliero di oltre 100 milioni di scritture di oggetti di business e oltre 80 miliardi di chiamate a comando. |
| Bassa latenza | Un singolo round trip Get/Set richiede 200–600 µs, rete inclusa. |
| Alto throughput | Pool di connessioni integrato (fino a 100.000 connessioni simultanee), parser RESP sincrono e batching automatico opzionale tramite pipeline. |
| Nuovi tentativi automatici e failover su più indirizzi | Elenchi di nodi separati da virgole, failover rapido in caso di errori di rete e finestra di protezione predefinita di 10 secondi. |
| Encoder sostituibile | JSON per impostazione predefinita (`RedisJsonEncoder`), estendibile alla serializzazione binaria tramite `IPacketEncoder`. |
| Tracciamento APM | Tracciamento distribuito con `ITracer` e contatori di prestazioni `PerfCounter`. |
| Nessuna dipendenza pesante | Solo l'ecosistema NewLife (logging, configurazione, serializzazione, sicurezza) oltre alla BCL. |

</details>

<details>
<summary><b>Strutture dati</b> (10)</summary>

| Struttura | Caratteristiche principali |
| --- | --- |
| String KV + batch | MGET / MSET / INCR / APPEND / GETRANGE e affini. |
| List | LPUSH / RPOP / LRANGE / LMOVE. |
| Hash | HGET / HSET / HMGET / HSCAN. |
| Set | SADD / SMEMBERS / SUNION / SDIFF. |
| Sorted Set | ZADD / ZRANGE / ZPOPMIN / ZSCAN. |
| Stack | Wrapper LIFO basato su List. |
| Stream | XADD / XREAD / XGROUP / XACK completi. |
| Geo | GEOADD / GEODIST / GEOSEARCH. |
| HyperLogLog | PFADD / PFCOUNT / PFMERGE. |
| Bitmap / Bitfield | SETBIT / BITCOUNT / BITFIELD (pianificato). |

</details>

<details>
<summary><b>Code di messaggi e Pub/Sub</b> (7)</summary>

| Tipo | Caratteristiche principali |
| --- | --- |
| `RedisQueue<T>` | Coda semplice con consegna at-most-once. |
| `RedisReliableQueue<T>` | Consegna at-least-once con RPOPLPUSH + rollback tramite Ack. |
| `RedisDelayQueue<T>` | Consegna ritardata basata su un Sorted Set. |
| `RedisStream<T>` | Stream ordinato con gruppi di consumer e XACK. |
| `MultipleConsumerGroupsQueue<T>` | Broadcast verso più gruppi di consumer. |
| `PubSub` + `RedisEventBus` | Publish/subscribe in tempo reale. |
| Blocco distribuito RedLock | Algoritmo Redlock su più istanze (in corso). |

</details>

<details>
<summary><b>Clustering e alta disponibilità</b> (7)</summary>

| Modalità | Caratteristiche principali |
| --- | --- |
| Standalone | Connessione diretta a una singola istanza con il minor consumo di risorse. |
| Replica Master-Replica | Separazione tra lettura e scrittura e failover. |
| Sentinel | Individuazione tramite Sentinel con cambio automatico del master. |
| Cluster nativo | Routing degli slot tramite CRC16 con reindirizzamento MOVED / ASK. |
| kvrocks | Si adatta automaticamente al motore di archiviazione kvrocks. |
| Garnet | Rileva automaticamente Microsoft Garnet e degrada in modo controllato quando una funzionalità manca. |
| Valkey | Rilevato dalle informazioni INFO del server. |

</details>

<details>
<summary><b>Compatibilità di protocollo e server</b> (7)</summary>

| Capacità | Caratteristiche principali |
| --- | --- |
| RESP2 | Simple string, error, integer, bulk string e array completamente implementati. |
| RESP3 | Map / Set / Double / Boolean / Null / Blob Error, negoziati tramite handshake HELLO (Redis 6.0+). |
| Redis 2.8 – 7.x | I comandi principali di ogni versione, inclusi COPY / GETDEL / GETEX / GEOSEARCH dalla 6.2. |
| Autenticazione ACL | Autenticazione con nome utente e password da Redis 6.0+. |
| Transazioni | MULTI / EXEC / WATCH. |
| Script Lua | EVAL / EVALSHA. |
| Redis Functions | FCALL / FUNCTION (pianificato). |

</details>

<details>
<summary><b>Cloud, sicurezza e osservabilità</b> (8)</summary>

| Capacità | Caratteristiche principali |
| --- | --- |
| Alibaba Cloud KVStore / Tair | Edizione standard, ACL, SSL e indicazioni sulla modalità proxy, oltre alle strutture Tair (TairString / TairHash / TairZSet). |
| Tencent Cloud Redis | Usa l'ID dell'istanza come nome utente (`instanceId:password`). |
| Huawei Cloud DCS | Differenze tra edizione master/standby, SSL e cluster (nessun SELECT in modalità cluster). |
| TLS/SSL | Versione del protocollo configurabile e TLS mutuo con certificati client. |
| Logging strutturato | Log del componente (`Log`) e log a livello di protocollo (`ClientLog`). |
| Contatori di prestazioni | `PerfCounter` riporta operazioni al secondo, latenza e tasso di errori. |
| Tracciamento APM | Span `ITracer` ovunque, più un `ActivitySource` (net8.0+) per OpenTelemetry. |
| Protezione delle stringhe di connessione | `ProtectedKey` decifra le password incorporate nelle stringhe di connessione. |

</details>

<details>
<summary><b>Piattaforma e integrazione</b> (5)</summary>

| Capacità | Caratteristiche principali |
| --- | --- |
| Più framework di destinazione | net45 / net461 / netstandard2.0 / netstandard2.1 / net8.0; i pacchetti di estensione coprono netcoreapp3.1 → net11. |
| Nome forte | Firmato con `newlife.snk`, così le assembly possono essere ricompilate e sostituite. |
| NativeAOT | Controlli statici `IsAotCompatible`, progetto `AotSmoke/` e matrice CI su più RID. |
| Pacchetto ASP.NET Core | `NewLife.Redis.Extensions` registra `IDistributedCache` e `FullRedis` tramite `AddRedisCaching`. |
| DataProtection | `PersistKeysToRedis` salva le chiavi di protezione dei dati in Redis. |

</details>

## Mappa dell'ecosistema

NewLife è un ecosistema a livelli di progetti open source con versioni indipendenti. La mappa seguente è condivisa testualmente da ogni repository NewLife; ogni progetto rimanda al proprio repository e al pacchetto NuGet principale.

| Progetto | Funzione | Download |
| --- | --- | --- |
| **Fondamenta** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Logging, configurazione, caching, rete, serializzazione, pianificazione e tracciamento APM. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Middleware dati: tabelle singole su scala di decine di miliardi di righe, sharding automatico, separazione lettura/scrittura, oltre 10 database. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Libreria di rete ad alte prestazioni: 1,77 M pps / 14,5 Gbps su una singola macchina (TCP 1KB, 2026-10), 4 M connessioni TCP persistenti. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Comunicazione di protocollo e framework RPC per applicazioni client/server e dispositivi IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Installa applicazioni .NET come servizi di sistema operativo: servizi Windows e systemd di Linux. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Modelli di progetto `dotnet new` per console, web, API, servizi, dati e IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Dati e messaggistica** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Client Redis con latenza in microsecondi, milioni di operazioni al secondo e code di messaggi integrate. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Client RocketMQ interamente gestito per Apache RocketMQ e Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Client e server MQTT, inclusa la connettività IoT di Alibaba Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Database ibrido in C#: embedded o in rete, relazionale, serie temporali, coda di messaggi e KV in un unico prodotto. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Driver MySql e livello di supporto basati sullo stack dati NewLife. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Driver ADO.NET TDengine interamente gestito con trasporti REST, WebSocket e RPC nativo, senza dipendenze native. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Driver ADO.NET Presto/Trino in puro C# senza dipendenze di terze parti e con integrazione dell'ORM XCode. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web e distribuzione** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Framework rapido per piattaforme di amministrazione: permessi, SSO, server OAuth e scaffolding CRUD. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Esempio front-end disaccoppiato per Cube: back-end WebAPI con Swagger e client React, Vue e Blazor. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Piattaforma di servizi distribuiti: gestione dei nodi, APM, centro di configurazione, registry e centro di rilascio. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Piattaforma di scheduling per attività distribuite e dati in tempo reale con sharding, nuovi tentativi e backfill. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **IA e visione** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Client unificato per 46 provider LLM, più ChatAI, un'applicazione web di chat pronta all'uso. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Base di imaging interamente gestita: modello di pixel, contratti dei codec, disegno e metadati senza alcuna dipendenza nativa. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Algoritmi di visione: OCR, codici a barre, rilevamento di oggetti e riconoscimento facciale su NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Machine learning tabellare per .NET: trasforma tabelle di database e fogli Excel in modelli di previsione e classificazione distribuibili. | — |
| **Industriale e IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Libreria standard IoT che definisce contratti di protocollo e astrazioni dei dispositivi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Implementazione Modbus TCP/RTU/ASCII su NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Protocollo per PLC Siemens su NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Protocollo per PLC Omron su NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Protocollo per PLC Mitsubishi Melsec su NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Driver di comunicazione per PLC Schneider basato su Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Client OPC per l'accesso ai dati industriali. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Stack del protocollo BACnet per l'automazione degli edifici. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Protocollo LoRaWAN a basso consumo per connettività IoT a lungo raggio. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Piattaforma IoT open source leggera con gestione di gateway e dispositivi. | — |
| **Telematica veicolare** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Protocollo di posizionamento veicolare JT/T 808: oltre 70 corpi di messaggio, 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Protocollo piattaforma-piattaforma JT/T 809 per le autorità dei trasporti. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Video a bordo veicolo JT/T 1078: parsing RTP, remuxing FLV/fMP4 e streaming live. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Componenti di dominio** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Un unico pacchetto per Excel, Word, PPT, PDF e oltre 15 formati di documento. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Audio multipiattaforma: codec, I/O dei dispositivi, DSP, container e streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Codec video, formati di container, elaborazione dei frame e streaming. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Interfaccia unificata per Baidu, AMap, Tencent e Tianditu con geocodifica e conversione di coordinate. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Geolocalizzazione IPv4 con database offline mappato in memoria e fallback su API online. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Libreria per l'identificazione delle festività cinesi e dei giorni lavorativi compensati, con dati annuali integrati e supporto alle festività lunari, completamente offline. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Strumenti e prodotti** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Cassetta degli attrezzi per sviluppatori: rete, porta seriale, crittografia, regex, Modbus e MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Estensioni per gli unit test: classi base di test, test basati su dati e supporto alla dependency injection. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Sistema di gestione del codice sorgente Git ospitato autonomamente. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Installa automaticamente il runtime .NET corrispondente quando viene avviato da un host meno recente. | — |

> I badge mostrano il pacchetto principale di ogni progetto; i pacchetti di tema, estensione e satellite sono elencati nelle rispettive pagine NuGet. Gli oltre 30 pacchetti non elencati qui (FTP, estensioni Office, driver di protocollo e altro) sono disponibili nell'[organizzazione NewLifeX](https://github.com/NewLifeX) e su [newlifex.com](https://newlifex.com).

## Documentazione

**NewLife.Redis** offre agli sviluppatori .NET un accesso a Redis per l'intero ciclo di vita:

- **Protocollo completo**: implementa RESP2, copre tutti i comandi principali da Redis 2.8 a 7.x e supporta tutte le strutture dati: String / List / Hash / Set / Sorted Set / Stream / Geo / HyperLogLog.
- **Code di messaggi**: coda semplice, **coda affidabile (RPOPLPUSH + semantica Ack)**, coda ritardata e coda Stream con più gruppi di consumer integrate — pronte all'uso, senza reinventare la ruota.
- **Clustering e alta disponibilità**: supporta Standalone / Master-Replica / Sentinel / Cluster nativo, con failover automatico.
- **Adattatori per provider cloud**: configurazione e adattamento specifici per **Alibaba Cloud KVStore / Tencent Cloud Redis / Huawei Cloud DCS**, inclusi modalità proxy, autenticazione ACL, crittografia SSL, formati di autenticazione speciali e altre differenze.
- **Implementazioni compatibili**: rileva automaticamente Microsoft Garnet, kvrocks e altri server compatibili con Redis, con degradazione controllata e alternative chiare quando una funzionalità non è supportata.
- **Ampio supporto dei framework**: un unico pacchetto copre **da .NET Framework 4.5 a .NET 11+**, adatto a scenari legacy di controllo industriale, pubblica amministrazione, IoT e altri contesti.

### Guide

- [Requisiti (中文)](Doc/需求文档.md): visione, obiettivi e requisiti funzionali
- [Architettura (中文)](Doc/架构文档.md): livelli, componenti e decisioni di progettazione chiave
- [Elenco delle funzionalità (中文)](Doc/功能清单.md): stato di implementazione, test e commenti di ogni funzionalità
- [Analisi competitiva (中文)](Doc/竞品分析.md): confronto con i client Redis più diffusi
- [Compatibilità con Garnet (中文)](Doc/Garnet兼容性.md): ambito supportato e degradazione controllata
- [Compatibilità con AOT (中文)](Doc/AOT兼容性分析.md): ambito NativeAOT e conclusioni misurate
- [Localizzazione (中文)](Doc/多语言本地化.md): modello dei messaggi per eccezioni e log
- [Integrazione con RedisSwitch (中文)](Doc/RedisSwitch项目说明.md): strumento di commutazione Redis senza tempi di inattività
- [Analisi dell'allocazione GC (中文)](Doc/dotMemory分析Redis的GC分配.md): misurazioni con dotMemory
- [Sito ufficiale](https://newlifex.com/core/redis): pagina del componente e documentazione online

### Supporto dei protocolli e delle versioni

#### Supporto del protocollo RESP

| Protocollo | Stato | Descrizione |
|----------|--------|-------------|
| RESP2 | ✅ Supporto completo | Simple String / Error / Integer / Bulk String / Array |
| RESP3 | ✅ Supporto completo | Tipi Map / Set / Double / Boolean / Null / Blob Error, negoziati tramite handshake HELLO (Redis 6.0+) |

#### Supporto delle funzionalità per versione di Redis

| Versione di Redis | Funzionalità principali | Stato |
|---------------|--------------|--------|
| 2.8 | Comandi di base, SCAN, HyperLogLog, Pub/Sub | ✅ Supporto completo |
| 3.0 | Cluster nativo, routing degli shard con CRC16 | ✅ Supporto completo |
| 3.2 | Dati spaziali GEO | ✅ Supporto completo |
| 4.0 | Eliminazione asincrona UNLINK, MODULE | 🔄 Supporto parziale |
| 5.0 | Struttura dati Stream (XADD/XREAD/XGROUP/XACK completi) | ✅ Supporto completo |
| 6.0 | Controllo degli accessi ACL, TLS/SSL, LMOVE, RESET | ✅ Supporto completo |
| 6.2 | COPY, GETDEL, GETEX, GEOSEARCH | ✅ Comandi principali supportati |
| 7.0 | Functions (FCALL), LMPOP/ZMPOP, Pub/Sub con sharding | 🔄 Pianificato |
| 7.2 | SSUBSCRIBE / SPUBLISH | 🔄 Pianificato |

### Architettura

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

Descrizione delle classi principali:

| Classe | Ruolo |
|-------|------|
| `Redis` | Client principale: pool di connessioni, failover su più nodi, pipeline e gestione della configurazione |
| `FullRedis` | Client avanzato: routing del cluster, prefisso delle chiavi e metodi factory per le strutture dati |
| `RedisClient` | Unità del protocollo RESP: connessione TCP, codifica/decodifica dei comandi (interno, gestito dal pool) |
| `RedisList<T>` ecc. | Wrapper generici per le strutture dati con strategia di codifica unificata |
| `RedisReliableQueue<T>` | Coda di messaggi affidabile (RPOPLPUSH + conferma Ack) |
| `RedisStream<T>` | Coda Stream (Redis 5.0+, modalità gruppi di consumer) |
| `IPacketEncoder` | Strategia di codifica/decodifica sostituibile |

### Esempi di utilizzo

Ogni esempio seguente viene eseguito su un'istanza `FullRedis` attiva creata in [Avvio rapido](#avvio-rapido).

<details>
<summary><b>Operazioni di base</b></summary>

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
<summary><b>Strutture dati</b></summary>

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

> Nota: l'istanza di base `Redis` supporta solo operazioni KV. Per le collezioni avanzate usare `FullRedis`.

</details>

<details>
<summary><b>Pipeline e batching automatico</b></summary>

La pipeline riduce sensibilmente i round trip di rete (RTT) e migliora il throughput delle operazioni in blocco:

```csharp
// Explicit pipeline
rds.StartPipeline();
for (var i = 0; i < 1000; i++) rds.Set($"p:{i}", i);
var results = rds.StopPipeline(true);
```

**Modalità automatica** (consigliata in produzione):

```csharp
rds.AutoPipeline = 100;    // Auto-commit when 100 write operations accumulate
rds.FullPipeline = true;   // Both reads and writes enter the pipeline (throughput-first scenarios)
```

</details>

<details>
<summary><b>Code di messaggi</b></summary>

#### Coda semplice

```csharp
var queue = rds.GetQueue<OrderMsg>("orders");

// Producer
queue.Add(new OrderMsg { OrderId = "12345", Amount = 99.9m });

// Consumer (blocking wait; timeout=0 means block indefinitely)
var msg = queue.TakeOne(timeout: 30);
```

#### Coda affidabile (semantica at-least-once)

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

#### Coda ritardata

```csharp
var delay = rds.GetDelayQueue<OrderMsg>("orders:delay");

// Available for consumption after 60 seconds
delay.Add(new OrderMsg { OrderId = "12345" }, delay: 60);

// Consume (auto-waits for due messages)
var msg = delay.TakeOne(timeout: 5);
```

#### Coda Stream (Redis 5.0+, più gruppi di consumer)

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
<summary><b>Clustering e alta disponibilità</b></summary>

#### Failover automatico su più indirizzi

```csharp
// Comma-separated addresses; auto-failover on network errors;
// switches back to the primary node after 60 seconds
var rds = new FullRedis("10.0.0.1:6379,10.0.0.2:6379,10.0.0.3:6379", "pass", 0)
{
    ShieldingTime = 10,   // Shield unavailable nodes for 10 seconds (default)
    Retry = 3,            // Retry count (default)
};
```

#### Rilevamento automatico della modalità cluster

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
<summary><b>Adattatori per provider cloud</b></summary>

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

**Note generali sui provider cloud:**
- Modalità proxy dei cloud pubblici: mantenere `AutoDetect = false` (impostazione predefinita) per evitare il rilevamento automatico dei nodi interni
- Limite di connessioni: ogni provider cloud e ogni dimensione di istanza ha limiti di connessione; impostare di conseguenza il parametro `Max` del pool
- Keepalive TCP: Huawei Cloud applica per impostazione predefinita un timeout di inattività TCP di 300 secondi; impostare `Timeout` al di sotto di tale valore ed eseguire periodicamente PING

</details>

<details>
<summary><b>Serializzazione e encoder</b></summary>

Encoder predefinito: `RedisJsonEncoder` (host JSON integrato), pronto all'uso.

```csharp
// Inspect current JSON configuration
var jsonHost = RedisJsonEncoder.GetJsonHost();

// Switch to a custom encoder (e.g., MessagePack)
rds.Encoder = new MyMessagePackEncoder();
```

I tipi primitivi (`String` / `Int32` / `Int64` / `Double` / `Boolean`) vengono serializzati direttamente, senza passare per JSON, per ottenere le massime prestazioni.

</details>

<details>
<summary><b>Sicurezza e autenticazione</b></summary>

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
<summary><b>Osservabilità</b></summary>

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
<summary><b>Pacchetti di estensione</b></summary>

`NewLife.Redis.Extensions` offre un'integrazione profonda con ASP.NET Core:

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
<summary><b>Compatibilità con Garnet</b></summary>

NewLife.Redis supporta pienamente il server [Garnet](https://github.com/microsoft/garnet) ad alte prestazioni e compatibile con Redis di Microsoft, con rilevamento automatico e degradazione controllata.

```csharp
var redis = new FullRedis("127.0.0.1:7000", null, 0);

// Auto-detect server type
if (redis.IsGarnet)
    Console.WriteLine("Connected to Garnet server");

Console.WriteLine($"Server type: {redis.ServerType}");  // Redis / Garnet / Unknown
Console.WriteLine($"Server version: {redis.Version}");
```

| Funzionalità | Stato del supporto su Garnet |
|---------|----------------------|
| String / List / Hash / Set / Sorted Set | ✅ Supporto completo |
| HyperLogLog / Geo | ✅ Supporto completo |
| Pub/Sub / Transazioni / Script Lua | ✅ Supporto completo |
| Pipeline | ✅ Supporto completo |
| `RedisQueue<T>` / `RedisDelayQueue<T>` | ✅ Supporto completo |
| `RedisReliableQueue<T>` | ✅ Supporto completo |
| `RedisStream<T>` | ❌ Garnet non supporta ancora Stream; viene generata automaticamente una `NotSupportedException` con alternative suggerite |

Vedi: [Documentazione sulla compatibilità con Garnet (中文)](Doc/Garnet兼容性.md)

</details>

### Riferimento

<details>
<summary><b>Stato di completamento delle funzionalità</b></summary>

> Legenda: ✅ Completato | 🔄 Pianificato | ❌ Esplicitamente non pianificato

#### Strutture dati

| Struttura | Stato | Descrizione |
|-----------|--------|-------------|
| String KV + batch | ✅ | MGET/MSET/INCR/APPEND/GETRANGE ecc. |
| List | ✅ | LPUSH/RPOP/LRANGE/LMOVE ecc. |
| Hash | ✅ | HGET/HSET/HMGET/HSCAN ecc. |
| Set | ✅ | SADD/SMEMBERS/SUNION/SDIFF ecc. |
| Sorted Set | ✅ | ZADD/ZRANGE/ZPOPMIN/ZSCAN ecc. |
| Stream | ✅ | XADD/XREAD/XGROUP/XACK completi |
| Geo | ✅ | GEOADD/GEODIST/GEOSEARCH ecc. |
| HyperLogLog | ✅ | PFADD/PFCOUNT/PFMERGE |
| Bitmap / Bitfield | 🔄 | SETBIT/BITCOUNT/BITFIELD |

#### Code di messaggi

| Tipo di coda | Stato | Semantica di consegna |
|------------|--------|-------------------|
| `RedisQueue<T>` | ✅ | Al massimo una volta |
| `RedisReliableQueue<T>` | ✅ | Almeno una volta (RPOPLPUSH + Ack) |
| `RedisDelayQueue<T>` | ✅ | Consegna ritardata (Sorted Set) |
| `RedisStream<T>` | ✅ | Ordinato + gruppo di consumer + XACK |
| `MultipleConsumerGroupsQueue<T>` | ✅ | Broadcast verso più gruppi di consumer |
| `PubSub` + `RedisEventBus` | ✅ | Push in tempo reale |
| Blocco distribuito RedLock | 🔄 | Algoritmo Redlock su più istanze |

#### Supporto del cluster

| Modalità | Stato |
|------|--------|
| Standalone | ✅ |
| Replica Master-Replica | ✅ |
| Sentinel | ✅ |
| Cluster nativo | ✅ |
| Adattamento automatico a kvrocks | ✅ |
| Rilevamento automatico di Garnet | ✅ |
| Rilevamento automatico di Valkey | ✅ |

#### Protocollo e funzionalità avanzate

| Funzionalità | Stato |
|---------|--------|
| Supporto completo RESP2 | ✅ |
| RESP3 | ✅ |
| SSL/TLS | ✅ |
| Autenticazione ACL | ✅ |
| Transazioni MULTI/EXEC/WATCH | ✅ |
| Script Lua EVAL/EVALSHA | ✅ |
| Redis Functions | 🔄 Pianificato |
| Pipeline (esplicita + automatica) | ✅ |
| Sottoscrizione per pattern PSUBSCRIBE | 🔄 |
| Eliminazione asincrona UNLINK | 🔄 |

</details>

<details>
<summary><b>Benchmark delle prestazioni</b></summary>

Benchmark integrato nel codice sorgente (`Samples/Benchmark`), risultati tipici (40 processori logici, Redis 7.0 locale):

```
Write 400,000 items | 4 threads  | ~576,368 ops/s
Read  800,000 items | 8 threads  | ~647,249 ops/s
Delete 800,000 items | 8 threads | ~1,011,378 ops/s
Batch Write (pipeline) | 4 threads | ~1,800,000 ops/s
```

Attivazione manuale del benchmark:

```csharp
rds.Bench(rand: true, batch: 100);  // Random keys + batch optimization
```

> Le prestazioni effettive dipendono dal RTT di rete, dalla dimensione dei valori e dalla complessità della serializzazione. Si consiglia di mantenere i singoli valori tra 1 e 1,4 KB.

</details>

<details>
<summary><b>Best practice</b></summary>

- **Riutilizzo singleton**: `FullRedis` dispone di un pool di connessioni interno; si raccomanda vivamente di usare un'unica istanza per l'intero ciclo di vita dell'applicazione — non creare un `new` ogni volta
- **Progettazione delle chiavi**: usare `:` come separatore gerarchico, ad esempio `user:1001:profile`; in produzione usare `Prefix` per isolare i namespace
- **Prima il batching**: preferire `GetAll/SetAll` ai cicli di operazioni su singole chiavi; usare `AutoPipeline` per unire automaticamente le operazioni di scrittura
- **Dimensione dei valori**: mantenere i valori entro 1–2 KB; suddividere gli oggetti grandi / comprimere / usare Hash per l'archiviazione per campo
- **Consumo affidabile**: in produzione usare `RedisReliableQueue<T>` invece di una semplice List per evitare la perdita di messaggi
- **Provider cloud**: sui cloud pubblici mantenere `AutoDetect = false` per evitare problemi con gli indirizzi dei nodi interni
- **Monitoraggio**: abilitare le statistiche `Counter` in produzione; abilitare `ClientLog` solo durante il debug per evitare il costo del logging sul percorso critico
- **SSL**: abilitare il trasporto crittografato TLS sui cloud pubblici e negli ambienti di produzione

</details>

<details>
<summary><b>FAQ</b></summary>

**D: È supportato lo sharding di Redis Cluster?**
R: Sì. `FullRedis` rileva automaticamente la modalità Cluster con `AutoDetect=true`. Il routing CRC16 e i reindirizzamenti MOVED/ASK sono tutti implementati. Per la modalità proxy dei cloud pubblici, mantenere l'impostazione predefinita `AutoDetect=false`.

**D: Come si confronta con StackExchange.Redis?**
R: NewLife.Redis usa un modello a pool di connessioni (rispetto al multiplexing di StackExchange) per un comportamento delle connessioni più intuitivo. I wrapper integrati per le code di messaggi (coda affidabile / coda ritardata) sono un elemento distintivo importante. Supporta inoltre .NET Framework 4.5. Vedi [Analisi competitiva (中文)](Doc/竞品分析.md).

**D: Come gestire le query lente causate da valori di grandi dimensioni?**
R: Suddividere le strutture dati (ad esempio Hash per campo) + letture/scritture in batch + encoder binario + controllo di `MaxMessageSize` (limite predefinito 1 MB).

**D: Cosa succede se il pool di connessioni si esaurisce?**
R: Il massimo predefinito è 100.000 connessioni; i carichi di lavoro normali non lo esauriscono. Il pool è configurabile tramite `Redis.PoolConfig` (`RedisPoolConfig`): connessioni minime inattive / capacità massima / tempo di pulizia delle connessioni inattive / durata massima / timeout di attesa per il prestito. Le connessioni inattive oltre `IdleTime` vengono verificate proattivamente con PING al momento del prestito; per scenari di cambio master-slave o aggiornamento progressivo del proxy, ridurre `MaxLifetime` per riciclare più rapidamente le connessioni. Se si verificano timeout di attesa, controllare perdite di connessioni (`Dispose` mancante) o operazioni che trattengono le connessioni per periodi eccessivamente lunghi.

**D: Perché le connessioni falliscono su Alibaba Cloud / Tencent Cloud?**
R: Verificare: ① `AutoDetect` è impostato su `false` (impostazione predefinita corretta)? ② Il formato di autenticazione è corretto (Tencent Cloud richiede `username=instanceId`)? ③ Il gruppo di sicurezza / la whitelist di rete consentono l'IP del client? ④ L'edizione cluster vieta l'uso di SELECT per cambiare database?

**D: Garnet supporta tutte le funzionalità?**
R: Le operazioni di base, List/Hash/Set/ZSet/HLL/Geo e le code sono tutte supportate. Stream non è ancora supportato e verrà generata automaticamente una `NotSupportedException` con il suggerimento di usare `RedisQueue<T>` come alternativa.

</details>

<details>
<summary><b>Roadmap</b></summary>

- [x] ~~Supporto del protocollo RESP3~~ (Completato)
- [ ] Redis Functions (FCALL/FUNCTION, in sostituzione degli script Lua)
- [ ] LMPOP / ZMPOP (pop in batch di Redis 7.0)
- [ ] Blocco distribuito RedLock su più istanze
- [ ] Operazioni Bitmap / Bitfield
- [ ] Implementazione completa della sottoscrizione per pattern PSUBSCRIBE
- [ ] Eliminazione asincrona UNLINK
- [ ] Adattatore per l'esportazione delle metriche Prometheus
- [x] Estensione Alibaba Cloud Tair (TairString / TairHash / TairZSet supportati)
- [ ] Adattatore per la mappatura degli indirizzi dei nodi dell'edizione cluster di Huawei Cloud DCS
- [x] ~~Pub/Sub~~ (Completato)
- [x] ~~RedisStream con più gruppi di consumer~~ (Completato)
- [x] ~~Rilevamento del tipo di server Garnet~~ (Completato)

Feedback e richieste di funzionalità sono benvenuti tramite Issue / PR.

</details>

<details>
<summary><b>Confronto competitivo</b></summary>

| Capacità | NewLife.Redis | StackExchange.Redis | FreeRedis | Note |
|------------|--------------|---------------------|-----------|-------|
| .NET Framework 4.5 | ✅ | ❌ (4.6.1+) | ❌ | Fondamentale per i sistemi legacy industriali e della pubblica amministrazione |
| Modello di connessione | Pool di connessioni | Multiplexing | Pool di connessioni | Ogni modello ha i propri casi d'uso |
| Copertura dei comandi | ~98% | ~95% | ~98% | Tutti i comandi documentati, tranne quelli esplicitamente non pianificati |
| Wrapper integrati per le code di messaggi | ✅ Completi | ❌ | 🔄 Parziali | Code affidabili/ritardate uniche |
| Serializzazione integrata | ✅ | ❌ Manuale | ❌ Manuale | Riduce il codice ripetitivo |
| Adattatori dedicati ai provider cloud | ✅ (Alibaba/Tencent/Huawei) | Generici | Generici | Documentazione dedicata |
| Adattatore esplicito per Garnet | ✅ | ❌ | ❌ | Rilevamento del tipo + degradazione controllata |
| Adattatore per kvrocks | ✅ | ❌ | ❌ | Rilevamento automatico |
| Rilevamento automatico di Valkey | ✅ | ❌ | ❌ | INFO `server=valkey` / `valkey_version` |
| Tracciamento APM | ITracer + ActivitySource (net8.0+) | ActivitySource | ❌ | Integrazione nativa con OpenTelemetry |
| RESP3 | ✅ | ✅ | ✅ | Verificato tramite la suite di test RESP3 |

Vedi il [documento di analisi competitiva (中文)](Doc/竞品分析.md) per i dettagli.

</details>

### Note di rilascio

- [ChangeLog.md](ChangeLog.md): cronologia delle versioni (cinese)
- [ChangeLog.en.md](ChangeLog.en.md): cronologia delle versioni (inglese)

## Contribuire

### Compilazione e test

```bash
dotnet build NewLife.Redis/NewLife.Redis.csproj -c Release
dotnet test XUnitTest -c Release
```

- I test di integrazione richiedono un Redis attivo: impostare `REDIS_CONNECTION` o avviarne uno su `127.0.0.1:6379`; in caso contrario i test contrassegnati con `[RedisFact]` / `[RedisTopologyFact]` vengono saltati automaticamente.
- Smoke test NativeAOT: `AotSmoke/`, CI in `.github/workflows/aot.yml`.
- Benchmark: `Samples/Benchmark`.

### Struttura del repository

| Directory | Descrizione |
| --- | --- |
| `NewLife.Redis/` | Sorgenti del client: pool di connessioni, codec RESP, strutture dati e code |
| `NewLife.Redis.Extensions/` | Integrazione ASP.NET Core: `IDistributedCache`, DI e protezione dei dati |
| `NewLife.Extensions.Caching.Redis/` | Pacchetto di compatibilità per la vecchia estensione di caching |
| `XUnitTest/` | Suite di test xUnit (net11.0) |
| `AotSmoke/` | Progetto smoke test NativeAOT |
| `Samples/` | Esempi Benchmark, WebDemo, QueueDemo, RedisSwitch e smoke test mobile |
| `Doc/` | Documenti di requisiti, architettura, elenco delle funzionalità e documenti tematici |

### Rilascio

Il push di un tag con prefisso `v` (ad esempio `v7.0.2026.1024`) attiva `.github/workflows/publish.yml`. Il workflow crea i pacchetti `NewLife.Redis` e `NewLife.Redis.Extensions`, li pubblica su NuGet.org e GitHub Packages e crea una GitHub Release con le note tratte dalla sezione corrispondente di `ChangeLog.md`; un'esecuzione manuale pubblica solo i pacchetti.

### Feedback

1. Prima dell'invio, verificare che `dotnet build` e i test pertinenti abbiano esito positivo e rispettare lo stile del codice e le convenzioni dei commit del repository
2. PR: mantenere le modifiche minime, aggiungere i commenti necessari e le descrizioni dei test
3. Issue: indicare versione, ambiente di runtime e uno scenario di riproduzione minimo

Community: gruppi QQ 1600800 / 1600838; GitHub Discussions / Issues.

## Team

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Fondato nel 2002, il team NewLife si occupa da più di due decenni dell'ecosistema .NET e IoT, mantiene quasi 100 progetti open source (44 dei quali sono il nucleo di questa mappa) e offre soluzioni integrate hardware e software per i settori energia, logistica, sanità, controllo industriale e internet. Il nostro motto è "l'apprendimento non ha anzianità — la padronanza conquista il rispetto".

I componenti open source sono stati scaricati <!--nuget-total:start-->6.48M<!--nuget-total:end--> volte da NuGet (a livello di ecosistema, al 2026-10).

Sito web: https://newlifex.com · Organizzazione open source: https://github.com/NewLifeX

<details>
<summary>Account ufficiale WeChat: 智能大石头 (scansiona per seguire)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Licenza

Licenza MIT. Libera per uso commerciale / modifica / ridistribuzione (nessuna autorizzazione aggiuntiva necessaria). È sufficiente mantenere l'avviso di copyright.

> Se questo documento non copre il tuo caso d'uso, non esitare a inviare un'Issue — miglioriamo insieme la documentazione!
