# NewLife.Redis — wysokowydajny komponent klienta Redis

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

`NewLife.Redis` to **wysokowydajny / wysokoprzepustowy / łatwy w integracji** komponent klienta Redis dla .NET, stworzony przez zespół NewLife. Od 2017 roku działa stabilnie na wielu platformach produkcyjnych obsługujących miliardy rekordów i wysoką współbieżność, przetwarzając codziennie **ponad 80 miliardów** wywołań poleceń.

> 📖 Pełna dokumentacja: [Wymagania (中文)](Doc/需求文档.md) | [Architektura (中文)](Doc/架构文档.md) | [Lista funkcji (中文)](Doc/功能清单.md) | [Analiza konkurencji (中文)](Doc/竞品分析.md) | [Zgodność z Garnet (中文)](Doc/Garnet兼容性.md) | [Zgodność z AOT (中文)](Doc/AOT兼容性分析.md)

> ⚠️ To tłumaczenie może być nieaktualne; wiążąca jest [wersja angielska README](README.md).

**Spis treści**: [Szybki start](#szybki-start) · [Główne funkcje](#główne-funkcje) · [Mapa ekosystemu](#mapa-ekosystemu) · [Dokumentacja](#dokumentacja) · [Współtworzenie](#współtworzenie) · [Zespół](#zespół) · [Licencja](#licencja)

## Szybki start

### Instalacja

```bash
# Stable release
dotnet add package NewLife.Redis
# ASP.NET Core extensions
dotnet add package NewLife.Redis.Extensions
# Development release (includes prereleases)
dotnet add package NewLife.Redis --prerelease
```

### Podstawowe użycie

**Zalecane: pojedyncza instancja (singleton), bezpieczna wątkowo, używana przez cały czas życia aplikacji:**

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

**Tryb ciągu połączenia (zalecany w przypadku centrów konfiguracji):**

```csharp
var rds = FullRedis.Create("server=127.0.0.1:6379;password=pass;db=0;timeout=3000");
```

### Obsługa platform

| Element | Zakres |
| --- | --- |
| Docelowe platformy .NET | Jeden pakiet: net45, net461, netstandard2.0, netstandard2.1, net8.0; rozszerzenia dodają netcoreapp3.1 → net11 |
| System operacyjny i architektura | Windows, Linux, macOS, Android, iOS; x64, arm64, loongarch64, riscv64, s390x |
| NativeAOT | `net8.0` jest dostarczany z kontrolami `IsAotCompatible`; `AotSmoke/` oraz macierz testów dymnych CI obejmują win-x64 / linux-x64 / linux-arm64 / linux-la64 (LA64 przez QEMU), a win-arm64, macOS i RID musl są kompilowane natywnie. linux-x64 i win-x64 są bramami blokującymi, pozostałe są pod obserwacją. Uwaga: JIT używa System.Text.Json, a NativeAOT używa FastJson, więc tekst JSON złożonych obiektów może się różnić — zobacz [Zgodność z AOT](Doc/AOT兼容性分析.md) |

## Główne funkcje

<details>
<summary><b>Silnik rdzenia</b> (7)</summary>

| Cecha | Najważniejsze właściwości |
| --- | --- |
| Sprawdzony w dużej skali | Ponad 200 instancji Redis w produkcji, ze szczytem dziennym ponad 100 mln zapisów obiektów biznesowych i ponad 80 mld wywołań poleceń. |
| Niska latencja | Pojedyncza podróż w obie strony Get/Set zajmuje 200–600 µs łącznie z siecią. |
| Wysoka przepustowość | Wbudowana pula połączeń (do 100 000 równoczesnych) z synchronicznym parserem RESP i opcjonalnym automatycznym grupowaniem w potok. |
| Automatyczne ponawianie i przełączanie awaryjne między adresami | Listy węzłów oddzielone przecinkami, szybkie przełączanie awaryjne przy błędach sieci i domyślnie 10-sekundowe okno wyłączania. |
| Wymienny koder | Domyślnie JSON (`RedisJsonEncoder`), rozszerzalny do serializacji binarnej przez `IPacketEncoder`. |
| Śledzenie APM | Rozproszone śledzenie `ITracer` oraz liczniki wydajności `PerfCounter`. |
| Brak ciężkich zależności | Tylko ekosystem NewLife (logowanie, konfiguracja, serializacja, bezpieczeństwo) na bazie BCL. |

</details>

<details>
<summary><b>Struktury danych</b> (10)</summary>

| Struktura | Najważniejsze właściwości |
| --- | --- |
| String KV + wsad zbiorczy | MGET / MSET / INCR / APPEND / GETRANGE i podobne. |
| List | LPUSH / RPOP / LRANGE / LMOVE. |
| Hash | HGET / HSET / HMGET / HSCAN. |
| Set | SADD / SMEMBERS / SUNION / SDIFF. |
| Sorted Set | ZADD / ZRANGE / ZPOPMIN / ZSCAN. |
| Stos | Nakładka LIFO na List. |
| Stream | Pełne XADD / XREAD / XGROUP / XACK. |
| Geo | GEOADD / GEODIST / GEOSEARCH. |
| HyperLogLog | PFADD / PFCOUNT / PFMERGE. |
| Bitmap / Bitfield | SETBIT / BITCOUNT / BITFIELD (planowane). |

</details>

<details>
<summary><b>Kolejki komunikatów i Pub/Sub</b> (7)</summary>

| Typ | Najważniejsze właściwości |
| --- | --- |
| `RedisQueue<T>` | Prosta kolejka z dostarczaniem co najwyżej raz. |
| `RedisReliableQueue<T>` | Dostarczanie co najmniej raz z RPOPLPUSH + wycofywaniem potwierdzeń. |
| `RedisDelayQueue<T>` | Opóźnione dostarczanie oparte na Sorted Set. |
| `RedisStream<T>` | Uporządkowany strumień z grupami konsumentów i XACK. |
| `MultipleConsumerGroupsQueue<T>` | Rozgłaszanie do wielu grup konsumentów. |
| `PubSub` + `RedisEventBus` | Publikowanie/subskrypcja w czasie rzeczywistym. |
| Rozproszona blokada RedLock | Algorytm Redlock dla wielu instancji (w trakcie realizacji). |

</details>

<details>
<summary><b>Klastrowanie i wysoka dostępność</b> (7)</summary>

| Tryb | Najważniejsze właściwości |
| --- | --- |
| Samodzielny (standalone) | Bezpośrednie połączenie z jedną instancją o najmniejszym narzucie. |
| Replikacja master-replica | Rozdzielenie odczytu i zapisu oraz przełączanie awaryjne. |
| Sentinel | Wykrywanie Sentinel z automatycznym przełączaniem master. |
| Natywny klaster | Routing slotów CRC16 z przekierowaniami MOVED / ASK. |
| kvrocks | Automatycznie dostosowuje się do silnika pamięci kvrocks. |
| Garnet | Automatycznie wykrywa Microsoft Garnet i płynnie degraduje, gdy brakuje funkcji. |
| Valkey | Wykrywany na podstawie INFO serwera. |

</details>

<details>
<summary><b>Protokół i zgodność z serwerami</b> (7)</summary>

| Możliwość | Najważniejsze właściwości |
| --- | --- |
| RESP2 | Prosty ciąg, błąd, liczba całkowita, ciąg zbiorczy i tablica w pełni zaimplementowane. |
| RESP3 | Typy Map / Set / Double / Boolean / Null / Blob Error, negocjowane przez uzgadnianie HELLO (Redis 6.0+). |
| Redis 2.8 – 7.x | Główne polecenia każdej wersji, w tym COPY / GETDEL / GETEX / GEOSEARCH od 6.2. |
| Uwierzytelnianie ACL | Uwierzytelnianie nazwą użytkownika i hasłem w Redis 6.0+. |
| Transakcje | MULTI / EXEC / WATCH. |
| Skrypty Lua | EVAL / EVALSHA. |
| Redis Functions | FCALL / FUNCTION (planowane). |

</details>

<details>
<summary><b>Chmura, bezpieczeństwo i obserwowalność</b> (8)</summary>

| Możliwość | Najważniejsze właściwości |
| --- | --- |
| Alibaba Cloud KVStore / Tair | Wersja standardowa, ACL, SSL i wskazówki dotyczące trybu proxy oraz struktury Tair (TairString / TairHash / TairZSet). |
| Tencent Cloud Redis | Używa identyfikatora instancji jako nazwy użytkownika (`instanceId:password`). |
| Huawei Cloud DCS | Różnice między wersją master/standby, SSL i klastrową (brak SELECT w trybie klastra). |
| TLS/SSL | Konfigurowalna wersja protokołu i wzajemny TLS z certyfikatami klienta. |
| Strukturalne logowanie | Dziennik komponentu (`Log`) i dziennik na poziomie protokołu (`ClientLog`). |
| Liczniki wydajności | `PerfCounter` raportuje ops/s, latencję i współczynnik błędów. |
| Śledzenie APM | Spany `ITracer` w kluczowych miejscach oraz `ActivitySource` (net8.0+) dla OpenTelemetry. |
| Ochrona ciągów połączeń | `ProtectedKey` odszyfrowuje hasła osadzone w ciągach połączeń. |

</details>

<details>
<summary><b>Platforma i integracja</b> (5)</summary>

| Możliwość | Najważniejsze właściwości |
| --- | --- |
| Wiele platform docelowych | net45 / net461 / netstandard2.0 / netstandard2.1 / net8.0; pakiety rozszerzeń obejmują netcoreapp3.1 → net11. |
| Silne nazewnictwo | Podpisane kluczem `newlife.snk`, dzięki czemu zestawy można przebudować i wymienić. |
| NativeAOT | Statyczne kontrole `IsAotCompatible`, projekt `AotSmoke/` i macierz CI dla wielu RID. |
| Pakiet ASP.NET Core | `NewLife.Redis.Extensions` rejestruje `IDistributedCache` i `FullRedis` przez `AddRedisCaching`. |
| DataProtection | `PersistKeysToRedis` przechowuje klucze ochrony danych w Redis. |

</details>

## Mapa ekosystemu

NewLife to warstwowy ekosystem niezależnie wersjonowanych projektów open source. Poniższa mapa jest udostępniana dosłownie w każdym repozytorium NewLife; każdy projekt zawiera link do swojego repozytorium i głównego pakietu NuGet.

| Projekt | Co robi | Pobrania |
| --- | --- | --- |
| **Fundament** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Rejestrowanie logów, konfiguracja, pamięć podręczna, obsługa sieci, serializacja, harmonogram zadań i śledzenie APM. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Oprogramowanie pośredniczące do danych: pojedyncze tabele w skali dziesiątek miliardów wierszy, automatyczne fragmentowanie, rozdzielenie odczytu i zapisu, ponad 10 baz danych. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Wydajna biblioteka sieciowa: 1,77 mln pps / 14,5 Gbps na jednej maszynie (TCP 1KB, 2026-10), 4 mln długotrwałych połączeń TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Komunikacja protokołami i framework RPC dla aplikacji klient/serwer oraz urządzeń IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Instaluje aplikacje .NET jako demony systemowe: usługi Windows i systemd w Linuksie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Szablony projektów `dotnet new` dla projektów konsolowych, web, API, usług, danych i IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Dane i komunikacja** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Klient Redis z opóźnieniem w mikrosekundach, milionami operacji na sekundę i wbudowanymi kolejkami komunikatów. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | W pełni zarządzany klient RocketMQ dla Apache RocketMQ i Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Klient i serwer MQTT, w tym łączność z Alibaba Cloud IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Hybrydowa baza danych w C#: wbudowana lub sieciowa, relacyjna, szeregów czasowych, kolejka komunikatów i KV w jednym. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Sterownik MySql i warstwa pomocnicza zbudowana na stosie danych NewLife. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | W pełni zarządzany sterownik ADO.NET do TDengine z transportem REST, WebSocket i natywnym RPC, bez zależności natywnych. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Czysty sterownik ADO.NET Presto/Trino w C# bez zależności innych firm, z integracją z ORM XCode. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web i systemy rozproszone** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Framework do szybkiego budowania platform administracyjnych: uprawnienia, SSO, serwer OAuth i szkielet CRUD. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Rozdzielony przykład frontendu dla Cube: backend WebAPI z dokumentacją Swagger oraz klienci React, Vue i Blazor. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Rozproszona platforma usług: zarządzanie węzłami, APM, centrum konfiguracji, rejestr usług i centrum wydań. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Platforma do rozproszonych zadań i planowania danych w czasie rzeczywistym z fragmentowaniem, ponowieniami i uzupełnianiem zaległości. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI i wizja** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Ujednolicony klient dla 46 dostawców LLM oraz ChatAI — gotowa do uruchomienia aplikacja czatu webowego. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | W pełni zarządzany fundament przetwarzania obrazu: model pikseli, kontrakty kodeków, rysowanie i metadane bez zależności natywnych. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Algorytmy wizji komputerowej: OCR, kody kreskowe, wykrywanie obiektów i rozpoznawanie twarzy na bazie NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Uczenie maszynowe na danych tabelarycznych dla .NET: zamień tabele baz danych i arkusze Excel w gotowe do wdrożenia modele prognozowania i klasyfikacji. | — |
| **Przemysł i IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Standardowa biblioteka IoT definiująca kontrakty protokołów i abstrakcje urządzeń. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Implementacja Modbus TCP/RTU/ASCII na bazie NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Protokół sterowników Siemens PLC na bazie NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Protokół sterowników Omron PLC na bazie NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Protokół sterowników Mitsubishi Melsec PLC na bazie NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Sterownik komunikacji ze sterownikami Schneider zbudowany na Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Klient OPC do dostępu do danych przemysłowych. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Stos protokołów automatyki budynkowej BACnet. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Protokół LoRaWAN o małym zużyciu energii do łączności IoT na duże odległości. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Lekka platforma IoT open source z zarządzaniem bramami i urządzeniami. | — |
| **Telematyka pojazdów** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Protokół pozycjonowania pojazdów JT/T 808: ponad 70 typów treści komunikatów, wersje 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Protokół platforma-platforma JT/T 809 dla organów transportu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Wideo pokładowe JT/T 1078: parsowanie RTP, remuksowanie do FLV/fMP4 i transmisja strumieniowa na żywo. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Komponenty domenowe** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Jeden pakiet dla Excel, Word, PPT, PDF i ponad 15 formatów dokumentów. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Wieloplatformowe audio: kodeki, wejście/wyjście urządzeń, DSP, kontenery i strumieniowanie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Kodeki wideo, formaty kontenerów, przetwarzanie klatek i strumieniowanie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Ujednolicony interfejs dla Baidu, AMap, Tencent i Tianditu z geokodowaniem i konwersją współrzędnych. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Geolokalizacja IPv4 z bazą danych offline mapowaną w pamięci i zapasowym interfejsem API online. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Biblioteka rozpoznawania chińskich świąt i dni roboczych wyrównawczych z wbudowanymi danymi rocznymi i obsługą świąt księżycowych, w pełni offline. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Narzędzia i produkty** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Zestaw narzędzi dla programistów: sieć, port szeregowy, kryptografia, wyrażenia regularne, Modbus i MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Rozszerzenia testów jednostkowych: klasy bazowe testów, testy sterowane danymi i pomocniki wstrzykiwania zależności. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Samodzielnie hostowany system zarządzania kodem źródłowym Git. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Automatycznie instaluje pasujące środowisko uruchomieniowe .NET, gdy zostanie uruchomiony ze starszego hosta. | — |

> Odznaki pokazują główny pakiet każdego projektu; pakiety motywów, rozszerzeń i satelitarne są wymienione na ich stronach NuGet. Ponad 30 pakietów niewymienionych tutaj (FTP, rozszerzenia Office, sterowniki protokołów i inne) jest dostępnych w [organizacji NewLifeX](https://github.com/NewLifeX) i na [newlifex.com](https://newlifex.com).

## Dokumentacja

**NewLife.Redis** zapewnia programistom .NET pełny cykl dostępu do Redis:

- **Kompletny protokół**: Implementuje RESP2, obejmuje wszystkie główne polecenia od Redis 2.8 do 7.x, obsługuje wszystkie struktury danych: String / List / Hash / Set / Sorted Set / Stream / Geo / HyperLogLog.
- **Kolejki komunikatów**: Wbudowana prosta kolejka, **kolejka niezawodna (RPOPLPUSH + semantyka Ack)**, kolejka opóźniona oraz kolejka Stream z wieloma grupami konsumentów — gotowe do użycia, bez wyważania otwartych drzwi.
- **Klastrowanie i wysoka dostępność**: Obsługa Standalone / Master-Replica / Sentinel / Native Cluster z automatycznym przełączaniem awaryjnym.
- **Adaptery dostawców chmury**: Dedykowana konfiguracja i dostosowanie dla **Alibaba Cloud KVStore / Tencent Cloud Redis / Huawei Cloud DCS**, obejmujące tryb proxy, uwierzytelnianie ACL, szyfrowanie SSL, specjalne formaty uwierzytelniania i inne różnice.
- **Zgodne implementacje**: Automatycznie wykrywa Microsoft Garnet, kvrocks i inne serwery zgodne z Redis, a gdy funkcje nie są obsługiwane, płynnie degraduje z jasnymi alternatywami.
- **Szerokie wsparcie frameworków**: Jeden pakiet obejmuje **.NET Framework 4.5 do .NET 11+**, odpowiedni dla sterowania przemysłowego, administracji publicznej, IoT i innych scenariuszy legacy.

### Przewodniki

- [Wymagania (中文)](Doc/需求文档.md): wizja, cele i wymagania funkcjonalne
- [Architektura (中文)](Doc/架构文档.md): warstwy, komponenty i kluczowe decyzje projektowe
- [Lista funkcji (中文)](Doc/功能清单.md): status implementacji, testów i komentarzy każdej funkcji
- [Analiza konkurencji (中文)](Doc/竞品分析.md): porównanie z popularnymi klientami Redis
- [Zgodność z Garnet (中文)](Doc/Garnet兼容性.md): obsługiwany zakres i płynna degradacja
- [Zgodność z AOT (中文)](Doc/AOT兼容性分析.md): zakres NativeAOT i zmierzone wnioski
- [Lokalizacja (中文)](Doc/多语言本地化.md): model komunikatów wyjątków i logów
- [Integracja z RedisSwitch (中文)](Doc/RedisSwitch项目说明.md): narzędzie do przełączania Redis bez przestojów
- [Analiza alokacji GC (中文)](Doc/dotMemory分析Redis的GC分配.md): pomiary dotMemory
- [Oficjalna strona](https://newlifex.com/core/redis): strona komponentu i dokumentacja online

### Obsługa protokołów i wersji

#### Obsługa protokołu RESP

| Protokół | Status | Opis |
|----------|--------|-------------|
| RESP2 | ✅ Pełne wsparcie | Simple String / Error / Integer / Bulk String / Array |
| RESP3 | ✅ Pełne wsparcie | Typy Map / Set / Double / Boolean / Null / Blob Error, negocjowane przez uzgadnianie HELLO (Redis 6.0+) |

#### Obsługa funkcji według wersji Redis

| Wersja Redis | Kluczowe funkcje | Status |
|---------------|--------------|--------|
| 2.8 | Podstawowe polecenia, SCAN, HyperLogLog, Pub/Sub | ✅ Pełne wsparcie |
| 3.0 | Natywny klaster, routing fragmentów CRC16 | ✅ Pełne wsparcie |
| 3.2 | Dane przestrzenne GEO | ✅ Pełne wsparcie |
| 4.0 | Asynchroniczne usuwanie UNLINK, MODULE | 🔄 Częściowe wsparcie |
| 5.0 | Struktura danych Stream (pełne XADD/XREAD/XGROUP/XACK) | ✅ Pełne wsparcie |
| 6.0 | Kontrola dostępu ACL, TLS/SSL, LMOVE, RESET | ✅ Pełne wsparcie |
| 6.2 | COPY, GETDEL, GETEX, GEOSEARCH | ✅ Obsługa głównych poleceń |
| 7.0 | Functions (FCALL), LMPOP/ZMPOP, podzielony Pub/Sub | 🔄 Planowane |
| 7.2 | SSUBSCRIBE / SPUBLISH | 🔄 Planowane |

### Architektura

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

Opis kluczowych klas:

| Klasa | Rola |
|-------|------|
| `Redis` | Klient rdzeniowy: pula połączeń, przełączanie awaryjne między wieloma węzłami, potok, zarządzanie konfiguracją |
| `FullRedis` | Rozszerzony klient: routing klastra, prefiks kluczy, metody fabryczne struktur danych |
| `RedisClient` | Jednostka protokołu RESP: połączenie TCP, kodowanie/dekodowanie poleceń (wewnętrzna, zarządzana przez pulę) |
| `RedisList<T>` itd. | Generyczne nakładki na struktury danych z jednolitą strategią kodowania |
| `RedisReliableQueue<T>` | Niezawodna kolejka komunikatów (RPOPLPUSH + potwierdzenie Ack) |
| `RedisStream<T>` | Kolejka Stream (Redis 5.0+, tryb grup konsumentów) |
| `IPacketEncoder` | Wymienna strategia kodowania/dekodowania |

### Przykłady użycia

Każdy z poniższych przykładów działa na aktywnej instancji `FullRedis` utworzonej w sekcji [Szybki start](#szybki-start).

<details>
<summary><b>Podstawowe operacje</b></summary>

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
<summary><b>Struktury danych</b></summary>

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

> Uwaga: Bazowa instancja `Redis` obsługuje tylko operacje KV. Do zaawansowanych kolekcji używaj `FullRedis`.

</details>

<details>
<summary><b>Potok i automatyczne grupowanie</b></summary>

Potok znacznie zmniejsza liczbę podróży w obie strony sieci (RTT) i zwiększa przepustowość operacji zbiorczych:

```csharp
// Explicit pipeline
rds.StartPipeline();
for (var i = 0; i < 1000; i++) rds.Set($"p:{i}", i);
var results = rds.StopPipeline(true);
```

**Tryb automatyczny** (zalecany w produkcji):

```csharp
rds.AutoPipeline = 100;    // Auto-commit when 100 write operations accumulate
rds.FullPipeline = true;   // Both reads and writes enter the pipeline (throughput-first scenarios)
```

</details>

<details>
<summary><b>Kolejki komunikatów</b></summary>

#### Prosta kolejka

```csharp
var queue = rds.GetQueue<OrderMsg>("orders");

// Producer
queue.Add(new OrderMsg { OrderId = "12345", Amount = 99.9m });

// Consumer (blocking wait; timeout=0 means block indefinitely)
var msg = queue.TakeOne(timeout: 30);
```

#### Kolejka niezawodna (semantyka co najmniej raz)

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

#### Kolejka opóźniona

```csharp
var delay = rds.GetDelayQueue<OrderMsg>("orders:delay");

// Available for consumption after 60 seconds
delay.Add(new OrderMsg { OrderId = "12345" }, delay: 60);

// Consume (auto-waits for due messages)
var msg = delay.TakeOne(timeout: 5);
```

#### Kolejka Stream (Redis 5.0+, wiele grup konsumentów)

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
<summary><b>Publikowanie / subskrypcja</b></summary>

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
<summary><b>Klastrowanie i wysoka dostępność</b></summary>

#### Automatyczne przełączanie awaryjne między wieloma adresami

```csharp
// Comma-separated addresses; auto-failover on network errors;
// switches back to the primary node after 60 seconds
var rds = new FullRedis("10.0.0.1:6379,10.0.0.2:6379,10.0.0.3:6379", "pass", 0)
{
    ShieldingTime = 10,   // Shield unavailable nodes for 10 seconds (default)
    Retry = 3,            // Retry count (default)
};
```

#### Automatyczne wykrywanie trybu klastra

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
<summary><b>Adaptery dostawców chmury</b></summary>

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

**Ogólne uwagi dotyczące dostawców chmury:**
- Tryb proxy chmur publicznych: pozostaw `AutoDetect = false` (domyślnie), aby zapobiec automatycznemu wykrywaniu wewnętrznych węzłów
- Limit połączeń: każdy dostawca chmury i rozmiar instancji ma limity połączeń; odpowiednio ustaw parametr `Max` puli
- Keepalive TCP: Huawei Cloud domyślnie stosuje 300-sekundowy limit bezczynności TCP; ustaw `Timeout` poniżej tej wartości i okresowo wysyłaj PING

</details>

<details>
<summary><b>Serializacja i kodery</b></summary>

Domyślny koder: `RedisJsonEncoder` (wbudowany host JSON), gotowy do użycia od razu.

```csharp
// Inspect current JSON configuration
var jsonHost = RedisJsonEncoder.GetJsonHost();

// Switch to a custom encoder (e.g., MessagePack)
rds.Encoder = new MyMessagePackEncoder();
```

Typy pierwotne (`String` / `Int32` / `Int64` / `Double` / `Boolean`) są serializowane bezpośrednio, z pominięciem JSON, dla maksymalnej wydajności.

</details>

<details>
<summary><b>Bezpieczeństwo i uwierzytelnianie</b></summary>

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
<summary><b>Obserwowalność</b></summary>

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
<summary><b>Pakiety rozszerzeń</b></summary>

`NewLife.Redis.Extensions` zapewnia głęboką integrację z ASP.NET Core:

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
<summary><b>Zgodność z Garnet</b></summary>

NewLife.Redis w pełni obsługuje wysokowydajny serwer [Garnet](https://github.com/microsoft/garnet) firmy Microsoft zgodny z Redis, z automatycznym wykrywaniem i płynną degradacją.

```csharp
var redis = new FullRedis("127.0.0.1:7000", null, 0);

// Auto-detect server type
if (redis.IsGarnet)
    Console.WriteLine("Connected to Garnet server");

Console.WriteLine($"Server type: {redis.ServerType}");  // Redis / Garnet / Unknown
Console.WriteLine($"Server version: {redis.Version}");
```

| Funkcja | Status wsparcia w Garnet |
|---------|----------------------|
| String / List / Hash / Set / Sorted Set | ✅ Pełne wsparcie |
| HyperLogLog / Geo | ✅ Pełne wsparcie |
| Pub/Sub / Transakcje / Skrypty Lua | ✅ Pełne wsparcie |
| Pipeline | ✅ Pełne wsparcie |
| `RedisQueue<T>` / `RedisDelayQueue<T>` | ✅ Pełne wsparcie |
| `RedisReliableQueue<T>` | ✅ Pełne wsparcie |
| `RedisStream<T>` | ❌ Garnet nie obsługuje jeszcze Stream; automatycznie zgłasza `NotSupportedException` z sugerowanymi alternatywami |

Zobacz: [Dokumentacja zgodności z Garnet (中文)](Doc/Garnet兼容性.md)

</details>

### Dokumentacja referencyjna

<details>
<summary><b>Status realizacji funkcji</b></summary>

> Legenda: ✅ Ukończone | 🔄 Planowane | ❌ Świadomie nieplanowane

#### Struktury danych

| Struktura | Status | Opis |
|-----------|--------|-------------|
| String KV + wsad zbiorczy | ✅ | MGET/MSET/INCR/APPEND/GETRANGE itd. |
| List | ✅ | LPUSH/RPOP/LRANGE/LMOVE itd. |
| Hash | ✅ | HGET/HSET/HMGET/HSCAN itd. |
| Set | ✅ | SADD/SMEMBERS/SUNION/SDIFF itd. |
| Sorted Set | ✅ | ZADD/ZRANGE/ZPOPMIN/ZSCAN itd. |
| Stream | ✅ | Pełne XADD/XREAD/XGROUP/XACK |
| Geo | ✅ | GEOADD/GEODIST/GEOSEARCH itd. |
| HyperLogLog | ✅ | PFADD/PFCOUNT/PFMERGE |
| Bitmap / Bitfield | 🔄 | SETBIT/BITCOUNT/BITFIELD |

#### Kolejki komunikatów

| Typ kolejki | Status | Semantyka dostarczania |
|------------|--------|-------------------|
| `RedisQueue<T>` | ✅ | Co najwyżej raz |
| `RedisReliableQueue<T>` | ✅ | Co najmniej raz (RPOPLPUSH + Ack) |
| `RedisDelayQueue<T>` | ✅ | Opóźnione dostarczanie (Sorted Set) |
| `RedisStream<T>` | ✅ | Uporządkowanie + grupa konsumentów + XACK |
| `MultipleConsumerGroupsQueue<T>` | ✅ | Rozgłaszanie do wielu grup konsumentów |
| `PubSub` + `RedisEventBus` | ✅ | Push w czasie rzeczywistym |
| Rozproszona blokada RedLock | 🔄 | Algorytm Redlock dla wielu instancji |

#### Obsługa klastrów

| Tryb | Status |
|------|--------|
| Standalone | ✅ |
| Replikacja master-replica | ✅ |
| Sentinel | ✅ |
| Natywny klaster | ✅ |
| Automatyczne dostosowanie kvrocks | ✅ |
| Automatyczne wykrywanie Garnet | ✅ |
| Automatyczne wykrywanie Valkey | ✅ |

#### Protokół i funkcje zaawansowane

| Funkcja | Status |
|---------|--------|
| Pełne wsparcie RESP2 | ✅ |
| RESP3 | ✅ |
| SSL/TLS | ✅ |
| Uwierzytelnianie ACL | ✅ |
| Transakcje MULTI/EXEC/WATCH | ✅ |
| Skrypty Lua EVAL/EVALSHA | ✅ |
| Redis Functions | 🔄 Planowane |
| Pipeline (jawny + automatyczny) | ✅ |
| Subskrypcja wzorców PSUBSCRIBE | 🔄 |
| Asynchroniczne usuwanie UNLINK | 🔄 |

</details>

<details>
<summary><b>Benchmarki wydajności</b></summary>

Wbudowany benchmark w kodzie źródłowym (`Samples/Benchmark`), typowe wyniki (40 procesorów logicznych, lokalny Redis 7.0):

```
Write 400,000 items | 4 threads  | ~576,368 ops/s
Read  800,000 items | 8 threads  | ~647,249 ops/s
Delete 800,000 items | 8 threads | ~1,011,378 ops/s
Batch Write (pipeline) | 4 threads | ~1,800,000 ops/s
```

Ręczne uruchomienie benchmarku:

```csharp
rds.Bench(rand: true, batch: 100);  // Random keys + batch optimization
```

> Rzeczywista wydajność zależy od RTT sieci / rozmiaru wartości / złożoności serializacji. Zaleca się utrzymywanie pojedynczych wartości w przedziale 1–1,4 KB.

</details>

<details>
<summary><b>Najlepsze praktyki</b></summary>

- **Ponowne użycie singletona**: `FullRedis` ma wewnętrzną pulę połączeń; zdecydowanie zaleca się używanie jednej instancji przez cały czas życia aplikacji — nie twórz `new` za każdym razem
- **Projektowanie kluczy**: Używaj `:` jako separatora hierarchii, np. `user:1001:profile`; w produkcji używaj `Prefix` do izolacji przestrzeni nazw
- **Najpierw operacje zbiorcze**: Preferuj `GetAll/SetAll` zamiast pętli z operacjami na pojedynczych kluczach; używaj `AutoPipeline` do automatycznego łączenia operacji zapisu
- **Rozmiar wartości**: Utrzymuj wartości w przedziale 1–2 KB; duże obiekty dziel / kompresuj / używaj Hash do przechowywania na poziomie pól
- **Niezawodne przetwarzanie**: W produkcji używaj `RedisReliableQueue<T>` zamiast prostej List, aby uniknąć utraty komunikatów
- **Dostawcy chmury**: W chmurach publicznych pozostaw `AutoDetect = false`, aby uniknąć problemów z adresami wewnętrznych węzłów
- **Monitorowanie**: W produkcji włącz statystyki `Counter`; `ClientLog` włączaj tylko podczas debugowania, aby uniknąć narzutu logowania na ścieżce krytycznej
- **SSL**: Włącz szyfrowany transport TLS w chmurach publicznych i środowiskach produkcyjnych

</details>

<details>
<summary><b>FAQ</b></summary>

**P: Czy obsługiwane jest fragmentowanie Redis Cluster?**
O: Tak. `FullRedis` automatycznie wykrywa tryb klastra z `AutoDetect=true`. Routing CRC16 oraz przekierowania MOVED/ASK są w pełni zaimplementowane. W trybie proxy chmur publicznych pozostaw domyślne `AutoDetect=false`.

**P: Jak wypada w porównaniu ze StackExchange.Redis?**
O: NewLife.Redis używa modelu puli połączeń (w przeciwieństwie do multipleksowania w StackExchange) dla bardziej intuicyjnego zachowania połączeń. Wbudowane nakładki kolejek komunikatów (kolejka niezawodna / kolejka opóźniona) to kluczowy wyróżnik. Obsługuje także .NET Framework 4.5. Zobacz [Analiza konkurencji (中文)](Doc/竞品分析.md).

**P: Jak radzić sobie z wolnymi zapytaniami powodowanymi dużymi wartościami?**
O: Dziel struktury danych (np. Hash na pola) + odczyt/zapis zbiorczy + koder binarny + kontrola `MaxMessageSize` (domyślny limit 1 MB).

**P: Co zrobić, gdy pula połączeń się wyczerpie?**
O: Domyślne maksimum to 100 000 połączeń; normalne obciążenia go nie wyczerpią. Pulę można skonfigurować przez `Redis.PoolConfig` (`RedisPoolConfig`): minimalna liczba bezczynnych / maksymalna pojemność / czas czyszczenia bezczynnych / maksymalny czas życia / limit oczekiwania na wypożyczenie. Połączenia bezczynne dłużej niż `IdleTime` są aktywnie sprawdzane poleceniem PING przy wypożyczeniu; w scenariuszach przełączania master-slave lub aktualizacji proxy obniż `MaxLifetime`, aby szybciej odzyskiwać połączenia. Jeśli występują przekroczenia limitu czasu oczekiwania, sprawdź, czy nie ma wycieków połączeń (brak `Dispose`) lub operacji zbyt długo trzymających połączenia.

**P: Dlaczego połączenia zawodzą w Alibaba Cloud / Tencent Cloud?**
O: Sprawdź: ① Czy `AutoDetect` jest ustawione na `false` (poprawna wartość domyślna)? ② Czy format uwierzytelniania jest poprawny (Tencent Cloud wymaga `username=instanceId`)? ③ Czy grupa zabezpieczeń sieci / biała lista zezwalają na adres IP klienta? ④ Czy wersja klastrowa zabrania używania SELECT do przełączania baz danych?

**P: Czy Garnet obsługuje wszystkie funkcje?**
O: Podstawowe operacje, List/Hash/Set/ZSet/HLL/Geo oraz kolejki są obsługiwane. Stream nie jest jeszcze obsługiwany i automatycznie zgłosi `NotSupportedException` z sugestią użycia `RedisQueue<T>` jako alternatywy.

</details>

<details>
<summary><b>Plan rozwoju</b></summary>

- [x] ~~Obsługa protokołu RESP3~~ (Ukończone)
- [ ] Redis Functions (FCALL/FUNCTION, zastępujące skrypty Lua)
- [ ] LMPOP / ZMPOP (zbiorcze pobieranie w Redis 7.0)
- [ ] Rozproszona blokada RedLock dla wielu instancji
- [ ] Operacje Bitmap / Bitfield
- [ ] Pełna implementacja subskrypcji wzorców PSUBSCRIBE
- [ ] Asynchroniczne usuwanie UNLINK
- [ ] Adapter eksportu metryk Prometheus
- [x] Rozszerzenie Alibaba Cloud Tair (obsługa TairString / TairHash / TairZSet)
- [ ] Adapter mapowania adresów węzłów klastra Huawei Cloud DCS
- [x] ~~Pub/Sub~~ (Ukończone)
- [x] ~~RedisStream z wieloma grupami konsumentów~~ (Ukończone)
- [x] ~~Wykrywanie typu serwera Garnet~~ (Ukończone)

Opinie i propozycje funkcji są mile widziane przez Issue / PR.

</details>

<details>
<summary><b>Porównanie konkurencyjne</b></summary>

| Możliwość | NewLife.Redis | StackExchange.Redis | FreeRedis | Uwagi |
|------------|--------------|---------------------|-----------|-------|
| .NET Framework 4.5 | ✅ | ❌ (4.6.1+) | ❌ | Kluczowe dla systemów legacy w przemyśle i administracji |
| Model połączeń | Pula połączeń | Multipleksowanie | Pula połączeń | Każdy model ma swoje zastosowania |
| Pokrycie poleceń | ~98% | ~95% | ~98% | Wszystkie udokumentowane polecenia poza jawnie nieplanowanymi |
| Wbudowane nakładki kolejek komunikatów | ✅ Kompletne | ❌ | 🔄 Częściowe | Unikalne kolejki niezawodne / opóźnione |
| Wbudowana serializacja | ✅ | ❌ Ręczna | ❌ Ręczna | Zmniejsza ilość kodu szablonowego |
| Wyspecjalizowane adaptery dostawców chmury | ✅ (Alibaba/Tencent/Huawei) | Ogólne | Ogólne | Dedykowana dokumentacja |
| Dedykowany adapter Garnet | ✅ | ❌ | ❌ | Wykrywanie typu + płynna degradacja |
| Adapter kvrocks | ✅ | ❌ | ❌ | Automatyczne wykrywanie |
| Automatyczne wykrywanie Valkey | ✅ | ❌ | ❌ | INFO `server=valkey` / `valkey_version` |
| Śledzenie APM | ITracer + ActivitySource (net8.0+) | ActivitySource | ❌ | Natywna integracja z OpenTelemetry |
| RESP3 | ✅ | ✅ | ✅ | Zweryfikowane przez zestaw testów RESP3 |

Szczegóły znajdziesz w [dokumencie analizy konkurencji (中文)](Doc/竞品分析.md).

</details>

### Informacje o wersjach

- [ChangeLog.md](ChangeLog.md): historia wersji (chiński)
- [ChangeLog.en.md](ChangeLog.en.md): historia wersji (angielski)

## Współtworzenie

### Kompilacja i testy

```bash
dotnet build NewLife.Redis/NewLife.Redis.csproj -c Release
dotnet test XUnitTest -c Release
```

- Testy integracyjne wymagają działającego Redis: ustaw `REDIS_CONNECTION` lub uruchom go na `127.0.0.1:6379`; w przeciwnym razie testy oznaczone `[RedisFact]` / `[RedisTopologyFact]` są automatycznie pomijane.
- Smoke test NativeAOT: `AotSmoke/`, CI w `.github/workflows/aot.yml`.
- Benchmarki: `Samples/Benchmark`.

### Struktura repozytorium

| Katalog | Opis |
| --- | --- |
| `NewLife.Redis/` | Źródła klienta: pula połączeń, kodek RESP, struktury danych i kolejki |
| `NewLife.Redis.Extensions/` | Integracja z ASP.NET Core: `IDistributedCache`, DI i ochrona danych |
| `NewLife.Extensions.Caching.Redis/` | Pakiet zgodności dla starszego rozszerzenia pamięci podręcznej |
| `XUnitTest/` | Zestaw testów xUnit (net11.0) |
| `AotSmoke/` | Projekt smoke testów NativeAOT |
| `Samples/` | Przykłady benchmark, WebDemo, QueueDemo, RedisSwitch i smoke mobilny |
| `Doc/` | Wymagania, architektura, lista funkcji i dokumenty tematyczne |

### Wydanie

Wypchnij tag z prefiksem `v` (na przykład `v7.0.2026.1024`), aby uruchomić `.github/workflows/publish.yml`. Workflow pakuje `NewLife.Redis` i `NewLife.Redis.Extensions`, publikuje je w NuGet.org i GitHub Packages oraz tworzy GitHub Release, którego notatki pochodzą z odpowiedniej sekcji `ChangeLog.md`; ręczne uruchomienie tylko publikuje pakiety.

### Opinie

1. Przed zgłoszeniem upewnij się, że `dotnet build` i odpowiednie testy przechodzą, oraz przestrzegaj stylu kodu i konwencji commitów repozytorium
2. PR: Utrzymuj minimalny zakres zmian, dodawaj niezbędne komentarze i opisy testów
3. Issues: Podaj wersję, środowisko uruchomieniowe i minimalny scenariusz reprodukcji

Społeczność: grupy QQ 1600800 / 1600838; GitHub Discussions / Issues.

## Zespół

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Zespół NewLife, założony w 2002 roku, od ponad dwóch dekad działa w ekosystemie .NET i IoT, utrzymuje blisko 100 projektów open source (44 z nich to projekty kluczowe dla tej mapy) i dostarcza zintegrowane rozwiązania sprzętowo-programowe dla branż energetycznej, logistycznej, ochrony zdrowia, sterowania przemysłowego i internetowej. Kierujemy się motto „nauka nie ma starszeństwa — mistrzostwo budzi szacunek”.

Komponenty open source zostały pobrane z NuGet <!--nuget-total:start-->6.48M<!--nuget-total:end--> razy (w całym ekosystemie, stan na 2026-10).

Strona internetowa: https://newlifex.com · Organizacja open source: https://github.com/NewLifeX

<details>
<summary>Oficjalne konto WeChat: 智能大石头 (zeskanuj, aby obserwować)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Licencja

Licencja MIT. Darmowe użycie komercyjne / modyfikacja / redystrybucja (bez dodatkowej autoryzacji). Wystarczy zachować informację o prawach autorskich.

> Jeśli ten dokument nie obejmuje Twojego przypadku użycia, śmiało zgłoś Issue — ulepszmy dokumentację razem!
