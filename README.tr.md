# NewLife.Redis — Yüksek Performanslı Redis İstemci Bileşeni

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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

`NewLife.Redis`, NewLife ekibi tarafından geliştirilen, **yüksek performanslı / yüksek işlem hacimli / kolay entegre edilebilen** bir .NET Redis istemci bileşenidir. 2017'den bu yana milyarlarca kaydı ve yüksek eşzamanlılığı işleyen çok sayıda üretim platformunda kararlı biçimde çalışmakta ve günde **80 milyardan fazla** komut çağrısı işlemektedir.

> 📖 Tam Belgeler: [Gereksinimler (中文)](Doc/需求文档.md) | [Mimari (中文)](Doc/架构文档.md) | [Özellik Listesi (中文)](Doc/功能清单.md) | [Rekabet Analizi (中文)](Doc/竞品分析.md) | [Garnet Uyumluluğu (中文)](Doc/Garnet兼容性.md) | [AOT Uyumluluğu (中文)](Doc/AOT兼容性分析.md)

> ⚠️ Bu çeviri geride kalabilir; geçerli olan [İngilizce README](README.md) sürümüdür.

**İçindekiler**: [Hızlı Başlangıç](#hızlı-başlangıç) · [Temel Özellikler](#temel-özellikler) · [Ekosistem Haritası](#ekosistem-haritası) · [Belgeler](#belgeler) · [Katkıda Bulunma](#katkıda-bulunma) · [Ekip](#ekip) · [Lisans](#lisans)

## Hızlı Başlangıç

### Kurulum

```bash
# Stable release
dotnet add package NewLife.Redis
# ASP.NET Core extensions
dotnet add package NewLife.Redis.Extensions
# Development release (includes prereleases)
dotnet add package NewLife.Redis --prerelease
```

### Temel Kullanım

**Önerilen: tek örnek (singleton), iş parçacığı güvenli, uygulamanın tüm yaşam döngüsü boyunca yeniden kullanın:**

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

**Bağlantı dizesi modu (yapılandırma merkezleri için önerilir):**

```csharp
var rds = FullRedis.Create("server=127.0.0.1:6379;password=pass;db=0;timeout=3000");
```

### Platform Desteği

| Öğe | Kapsam |
| --- | --- |
| Hedef çerçeveler | Tek paket: net45, net461, netstandard2.0, netstandard2.1, net8.0; uzantılar netcoreapp3.1 → net11 ekler |
| İşletim sistemi ve mimari | Windows, Linux, macOS, Android, iOS; x64, arm64, loongarch64, riscv64, s390x |
| NativeAOT | `net8.0` sürümü `IsAotCompatible` denetimleriyle gelir; `AotSmoke/` ve CI duman matrisi win-x64 / linux-x64 / linux-arm64 / linux-la64 (LA64, QEMU üzerinden) kapsar; win-arm64, macOS ve musl RID'leri yerel olarak derlenir. linux-x64 ve win-x64 engelleyici kapılardır, diğerleri gözlem altındadır. Not: JIT System.Text.Json, NativeAOT ise FastJson kullanır; bu nedenle karmaşık nesnelerin JSON metni farklı olabilir — bkz. [AOT Uyumluluğu](Doc/AOT兼容性分析.md) |

## Temel Özellikler

<details>
<summary><b>Çekirdek Motor</b> (7)</summary>

| Özellik | Temel Özellikler |
| --- | --- |
| Ölçekte kanıtlanmış | Üretimde 200'den fazla Redis örneği; günlük zirvede 100M+ iş nesnesi yazımı ve 80B+ komut çağrısı. |
| Düşük gecikme | Tek bir Get/Set gidiş-dönüşü, ağ dahil 200–600µs sürer. |
| Yüksek işlem hacmi | 100.000'e kadar eşzamanlı bağlantı sunan yerleşik bağlantı havuzu, eşzamanlı RESP ayrıştırıcı ve isteğe bağlı otomatik pipeline toplu işleme. |
| Otomatik yeniden deneme ve çok adresli yük devretme | Virgülle ayrılmış düğüm listeleri, ağ hatalarında hızlı yük devretme ve varsayılan 10 saniyelik koruma penceresi. |
| Takılabilir kodlayıcı | Varsayılan olarak JSON (`RedisJsonEncoder`); `IPacketEncoder` ile ikili serileştirmeye genişletilebilir. |
| APM izleme | `ITracer` dağıtık izleme ve `PerfCounter` performans sayaçları. |
| Ağır bağımlılık yok | BCL üzerinde yalnızca NewLife ekosistemi (günlük kaydı, yapılandırma, serileştirme, güvenlik). |

</details>

<details>
<summary><b>Veri Yapıları</b> (10)</summary>

| Yapı | Temel Özellikler |
| --- | --- |
| String KV + toplu işlem | MGET / MSET / INCR / APPEND / GETRANGE ve benzerleri. |
| List | LPUSH / RPOP / LRANGE / LMOVE. |
| Hash | HGET / HSET / HMGET / HSCAN. |
| Set | SADD / SMEMBERS / SUNION / SDIFF. |
| Sorted Set | ZADD / ZRANGE / ZPOPMIN / ZSCAN. |
| Stack | List üzerine kurulu LIFO sarmalayıcı. |
| Stream | Tam XADD / XREAD / XGROUP / XACK. |
| Geo | GEOADD / GEODIST / GEOSEARCH. |
| HyperLogLog | PFADD / PFCOUNT / PFMERGE. |
| Bitmap / Bitfield | SETBIT / BITCOUNT / BITFIELD (planlanıyor). |

</details>

<details>
<summary><b>İleti Kuyrukları ve Pub/Sub</b> (7)</summary>

| Tür | Temel Özellikler |
| --- | --- |
| `RedisQueue<T>` | En fazla bir kez teslimat sunan basit kuyruk. |
| `RedisReliableQueue<T>` | RPOPLPUSH + Ack geri alma ile en az bir kez teslimat. |
| `RedisDelayQueue<T>` | Sorted Set ile desteklenen gecikmeli teslimat. |
| `RedisStream<T>` | Tüketici grupları ve XACK ile sıralı akış. |
| `MultipleConsumerGroupsQueue<T>` | Birden çok tüketici grubuna yayın. |
| `PubSub` + `RedisEventBus` | Gerçek zamanlı yayınlama/abone olma. |
| RedLock dağıtık kilidi | Çok örnekli Redlock algoritması (devam ediyor). |

</details>

<details>
<summary><b>Kümeleme ve Yüksek Kullanılabilirlik</b> (7)</summary>

| Mod | Temel Özellikler |
| --- | --- |
| Standalone | En küçük ayak iziyle doğrudan tek örnek bağlantısı. |
| Master-Replica çoğaltma | Okuma/yazma ayrımı ve yük devretme. |
| Sentinel | Otomatik ana düğüm değişimiyle Sentinel keşfi. |
| Yerel Cluster | MOVED / ASK yönlendirmesiyle CRC16 yuva yönlendirmesi. |
| kvrocks | kvrocks depolama motoruna otomatik uyum sağlar. |
| Garnet | Microsoft Garnet'i otomatik algılar ve bir özellik eksik olduğunda zarifçe geriler. |
| Valkey | Sunucu INFO bilgisinden algılanır. |

</details>

<details>
<summary><b>Protokol ve Sunucu Uyumluluğu</b> (7)</summary>

| Yetenek | Temel Özellikler |
| --- | --- |
| RESP2 | Basit dize, hata, tamsayı, toplu dize ve dizi tamamen uygulandı. |
| RESP3 | Map / Set / Double / Boolean / Null / Blob Error; HELLO el sıkışmasıyla anlaşılır (Redis 6.0+). |
| Redis 2.8 – 7.x | Her sürümün yaygın komutları; 6.2'den itibaren COPY / GETDEL / GETEX / GEOSEARCH dahil. |
| ACL kimlik doğrulama | Redis 6.0+ kullanıcı adı ve parola kimlik doğrulaması. |
| İşlemler | MULTI / EXEC / WATCH. |
| Lua betikleri | EVAL / EVALSHA. |
| Redis Functions | FCALL / FUNCTION (planlanıyor). |

</details>

<details>
<summary><b>Bulut, Güvenlik ve Gözlemlenebilirlik</b> (8)</summary>

| Yetenek | Temel Özellikler |
| --- | --- |
| Alibaba Cloud KVStore / Tair | Standart sürüm, ACL, SSL ve proxy modu yönlendirmesinin yanı sıra Tair yapıları (TairString / TairHash / TairZSet). |
| Tencent Cloud Redis | Örnek kimliğini kullanıcı adı olarak kullanır (`instanceId:password`). |
| Huawei Cloud DCS | Ana/yedek, SSL ve küme sürümü farklılıkları (küme modunda SELECT yok). |
| TLS/SSL | Yapılandırılabilir protokol sürümü ve istemci sertifikalarıyla karşılıklı TLS. |
| Yapılandırılmış günlük kaydı | Bileşen günlüğü (`Log`) ve protokol düzeyi günlük (`ClientLog`). |
| Performans sayaçları | `PerfCounter` işlem/s, gecikme ve hata oranını raporlar. |
| APM izleme | Her yerde `ITracer` span'leri ve OpenTelemetry için bir `ActivitySource` (net8.0+). |
| Bağlantı dizesi koruması | `ProtectedKey`, bağlantı dizelerine gömülü parolaların şifresini çözer. |

</details>

<details>
<summary><b>Platform ve Entegrasyon</b> (5)</summary>

| Yetenek | Temel Özellikler |
| --- | --- |
| Çoklu hedef | net45 / net461 / netstandard2.0 / netstandard2.1 / net8.0; uzantı paketleri netcoreapp3.1 → net11 kapsar. |
| Güçlü adlandırma | Derlemelerin yeniden derlenip değiştirilebilmesi için `newlife.snk` ile imzalanmıştır. |
| NativeAOT | `IsAotCompatible` statik denetimleri, `AotSmoke/` projesi ve çoklu RID CI matrisi. |
| ASP.NET Core paketi | `NewLife.Redis.Extensions`, `AddRedisCaching` aracılığıyla `IDistributedCache` ve `FullRedis` kaydeder. |
| DataProtection | `PersistKeysToRedis`, veri koruma anahtarlarını Redis'te saklar. |

</details>

## Ekosistem Haritası

NewLife, bağımsız olarak sürümlenen açık kaynak projelerden oluşan katmanlı bir ekosistemdir. Aşağıdaki harita her NewLife deposunda birebir paylaşılır; her proje kendi deposuna ve birincil NuGet paketine bağlantı verir.

| Proje | Ne yapar | İndirmeler |
| --- | --- | --- |
| **Temel** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Günlük kaydı, yapılandırma, önbellek, ağ, serileştirme, zamanlama ve APM izleme. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Veri ara yazılımı: on milyarlar ölçeğinde tek tablolar, otomatik parçalama, okuma-yazma ayrımı, 10'dan fazla veritabanı. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Yüksek performanslı ağ kitaplığı: tek makinede 1,77M pps / 14,5 Gbps (TCP 1KB, 2026-10), 4M uzun ömürlü TCP bağlantısı. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | İstemci/sunucu uygulamaları ve IoT cihazları için protokol iletişimi ve RPC çerçevesi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | .NET uygulamalarını işletim sistemi artalan süreçleri olarak yükler: Windows hizmetleri ve Linux systemd. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Konsol, web, API, hizmet, veri ve IoT projeleri için `dotnet new` proje şablonları. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Veri ve Mesajlaşma** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Mikrosaniye gecikmeli, saniyede milyonlarca işlem ve yerleşik ileti kuyrukları sunan Redis istemcisi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Apache RocketMQ ve Alibaba Cloud Message Queue için tamamen yönetilen RocketMQ istemcisi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Alibaba Cloud IoT bağlantısı dahil MQTT istemcisi ve sunucusu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | C# ile karma veritabanı: gömülü veya ağ üzerinden, ilişkisel, zaman serisi, ileti kuyruğu ve KV bir arada. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | NewLife veri yığını üzerine kurulu MySql sürücüsü ve yardımcı katmanı. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | REST, WebSocket ve yerel RPC aktarımları sunan, yerel bağımlılığı olmayan tamamen yönetilen TDengine ADO.NET sürücüsü. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Üçüncü taraf bağımlılığı olmayan saf C# Presto/Trino ADO.NET sürücüsü ve XCode ORM entegrasyonu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web ve Dağıtık** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Hızlı yönetim platformu çerçevesi: izinler, SSO, OAuth sunucusu ve CRUD iskeleti. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Cube için ayrıştırılmış ön uç örneği: Swagger'lı WebAPI arka ucu ile React, Vue ve Blazor istemcileri. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Dağıtık hizmet platformu: düğüm yönetimi, APM, yapılandırma merkezi, kayıt defteri ve sürüm merkezi. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Parçalama, yeniden deneme ve geri doldurma ile dağıtık görev ve gerçek zamanlı veri zamanlama platformu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **Yapay Zeka ve Görü** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | 46 LLM sağlayıcısı için birleşik istemci ve kullanıma hazır bir web sohbet uygulaması olan ChatAI. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Tamamen yönetilen görüntüleme temeli: piksel modeli, kodek sözleşmeleri, çizim ve meta veriler, sıfır yerel bağımlılıkla. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Görü algoritmaları: NewLife.Imaging üzerinde OCR, barkodlar, nesne algılama ve yüz tanıma. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | .NET için tablosal makine öğrenmesi: veritabanı tablolarını ve Excel sayfalarını dağıtılabilir tahmin ve sınıflandırma modellerine dönüştürün. | — |
| **Endüstriyel ve IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Protokol sözleşmelerini ve cihaz soyutlamalarını tanımlayan IoT standart kitaplığı. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | NewLife.IoT üzerinde Modbus TCP/RTU/ASCII uygulaması. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | NewLife.IoT üzerinde Siemens PLC protokolü. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | NewLife.IoT üzerinde Omron PLC protokolü. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | NewLife.IoT üzerinde Mitsubishi Melsec PLC protokolü. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Modbus TCP üzerine kurulu Schneider PLC iletişim sürücüsü. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Endüstriyel veri erişimi için OPC istemcisi. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | BACnet bina otomasyonu protokol yığını. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Uzun menzilli IoT bağlantısı için LoRaWAN düşük güçlü geniş alan protokolü. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Ağ geçidi ve cihaz yönetimi sunan hafif açık kaynak IoT platformu. | — |
| **Araç Telematiği** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | JT/T 808 araç konumlandırma protokolü: 70'ten fazla ileti gövdesi, 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Ulaştırma yetkilileri için JT/T 809 platformlar arası protokol. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078 araç içi video: RTP ayrıştırma, FLV/fMP4 yeniden çoğullama ve canlı akış. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Alan Bileşenleri** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Excel, Word, PPT, PDF ve 15'ten fazla belge biçimi için tek paket. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Platformlar arası ses: kodekler, aygıt G/Ç, DSP, kapsayıcılar ve akış. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Video kodekleri, kapsayıcı biçimleri, çerçeve işleme ve akış. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Geokodlama ve koordinat dönüşümü ile Baidu, AMap, Tencent ve Tianditu üzerinde birleşik arabirim. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Çevrimdışı bellek eşlemeli veritabanı ve çevrimiçi API yedeği ile IPv4 coğrafi konumlandırma. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Yerleşik yıllık veriler ve ay festivali desteğiyle tamamen çevrimdışı çalışan Çin tatilleri ve telafi iş günleri tanımlama kitaplığı. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Araçlar ve Ürünler** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Geliştirici araç kutusu: ağ, seri bağlantı noktası, şifreleme, regex, Modbus ve MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Birim testi uzantıları: test temel sınıfları, veri odaklı testler ve bağımlılık enjeksiyonu yardımcıları. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Kendi barındırılan Git kaynak kodu yönetim sistemi. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Daha eski bir ana bilgisayardan başlatıldığında eşleşen .NET çalışma zamanını otomatik olarak yükler. | — |

> Rozetler her projenin birincil paketini gösterir; tema, uzantı ve uydu paketleri ilgili NuGet sayfalarında listelenir. Burada listelenmeyen 30'dan fazla paket (FTP, Office uzantıları, protokol sürücüleri ve daha fazlası) [NewLifeX kuruluşunda](https://github.com/NewLifeX) ve [newlifex.com](https://newlifex.com) adresinde mevcuttur.

## Belgeler

**NewLife.Redis**, .NET geliştiricilerine tam yaşam döngüsü boyunca Redis erişimi sunar:

- **Tam Protokol**: RESP2'yi uygular, Redis 2.8'den 7.x'e kadar tüm yaygın komutları kapsar ve tüm veri yapılarını destekler: String / List / Hash / Set / Sorted Set / Stream / Geo / HyperLogLog.
- **İleti Kuyrukları**: Yerleşik basit kuyruk, **güvenilir kuyruk (RPOPLPUSH + Ack semantiği)**, gecikmeli kuyruk ve Stream çok tüketici gruplu kuyruk — kullanıma hazır, tekerleği yeniden icat etmeye gerek yok.
- **Kümeleme ve Yüksek Kullanılabilirlik**: Standalone / Master-Replica / Sentinel / Yerel Cluster desteklenir ve otomatik yük devretme sunulur.
- **Bulut Sağlayıcı Bağdaştırıcıları**: **Alibaba Cloud KVStore / Tencent Cloud Redis / Huawei Cloud DCS** için proxy modu, ACL kimlik doğrulaması, SSL şifreleme, özel kimlik doğrulama biçimleri ve diğer farklılıkları kapsayan özel yapılandırma ve uyarlama.
- **Uyumlu Uygulamalar**: Microsoft Garnet, kvrocks ve diğer Redis uyumlu sunucuları otomatik algılar; özellikler desteklenmediğinde açık alternatiflerle zarifçe geriler.
- **Geniş Çerçeve Desteği**: Tek paket **.NET Framework 4.5'ten .NET 11+'a** kadar kapsar; endüstriyel kontrol, kamu, IoT ve diğer eski senaryolar için uygundur.

### Kılavuzlar

- [Gereksinimler (中文)](Doc/需求文档.md): vizyon, hedefler ve işlevsel gereksinimler
- [Mimari (中文)](Doc/架构文档.md): katmanlama, bileşenler ve temel tasarım kararları
- [Özellik listesi (中文)](Doc/功能清单.md): her özelliğin uygulama, test ve açıklama durumu
- [Rekabet analizi (中文)](Doc/竞品分析.md): önde gelen Redis istemcileriyle karşılaştırma
- [Garnet uyumluluğu (中文)](Doc/Garnet兼容性.md): desteklenen kapsam ve zarif gerileme
- [AOT uyumluluğu (中文)](Doc/AOT兼容性分析.md): NativeAOT kapsamı ve ölçülen sonuçlar
- [Yerelleştirme (中文)](Doc/多语言本地化.md): istisnalar ve günlükler için ileti modeli
- [RedisSwitch entegrasyonu (中文)](Doc/RedisSwitch项目说明.md): kesintisiz Redis geçiş aracı
- [GC ayırma analizi (中文)](Doc/dotMemory分析Redis的GC分配.md): dotMemory ölçümleri
- [Resmi site](https://newlifex.com/core/redis): bileşen sayfası ve çevrimiçi belgeler

### Protokol ve Sürüm Desteği

#### RESP Protokol Desteği

| Protokol | Durum | Açıklama |
|----------|--------|-------------|
| RESP2 | ✅ Tamamen destekleniyor | Simple String / Error / Integer / Bulk String / Array |
| RESP3 | ✅ Tamamen destekleniyor | Map / Set / Double / Boolean / Null / Blob Error türleri; HELLO el sıkışmasıyla anlaşılır (Redis 6.0+) |

#### Redis Sürüm Özellik Desteği

| Redis Sürümü | Temel Özellikler | Durum |
|---------------|--------------|--------|
| 2.8 | Temel komutlar, SCAN, HyperLogLog, Pub/Sub | ✅ Tamamen destekleniyor |
| 3.0 | Yerel Cluster, CRC16 parça yönlendirmesi | ✅ Tamamen destekleniyor |
| 3.2 | GEO uzamsal veriler | ✅ Tamamen destekleniyor |
| 4.0 | UNLINK eşzamansız silme, MODULE | 🔄 Kısmi destek |
| 5.0 | Stream veri yapısı (tam XADD/XREAD/XGROUP/XACK) | ✅ Tamamen destekleniyor |
| 6.0 | ACL erişim denetimi, TLS/SSL, LMOVE, RESET | ✅ Tamamen destekleniyor |
| 6.2 | COPY, GETDEL, GETEX, GEOSEARCH | ✅ Temel komutlar destekleniyor |
| 7.0 | Functions (FCALL), LMPOP/ZMPOP, parçalı Pub/Sub | 🔄 Planlanıyor |
| 7.2 | SSUBSCRIBE / SPUBLISH | 🔄 Planlanıyor |

### Mimari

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

Temel sınıf açıklamaları:

| Sınıf | Rolü |
|-------|------|
| `Redis` | Çekirdek istemci: bağlantı havuzu, çok düğümlü yük devretme, pipeline, yapılandırma yönetimi |
| `FullRedis` | Gelişmiş istemci: küme yönlendirmesi, anahtar öneki, veri yapısı fabrika yöntemleri |
| `RedisClient` | RESP protokol birimi: TCP bağlantısı, komut kodlama/kod çözme (dahili, havuz tarafından yönetilir) |
| `RedisList<T>` vb. | Birleşik kodlama stratejisiyle genel veri yapısı sarmalayıcıları |
| `RedisReliableQueue<T>` | Güvenilir ileti kuyruğu (RPOPLPUSH + Ack onayı) |
| `RedisStream<T>` | Akış kuyruğu (Redis 5.0+, tüketici grubu modu) |
| `IPacketEncoder` | Takılabilir kodlama/kod çözme stratejisi |

### Kullanım Örnekleri

Aşağıdaki her örnek, [Hızlı Başlangıç](#hızlı-başlangıç) bölümünde oluşturulan canlı bir `FullRedis` örneği üzerinde çalışır.

<details>
<summary><b>Temel İşlemler</b></summary>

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
<summary><b>Veri Yapıları</b></summary>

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

> Not: Temel `Redis` örneği yalnızca KV işlemlerini destekler. Gelişmiş koleksiyonlar için `FullRedis` kullanın.

</details>

<details>
<summary><b>Pipeline ve Otomatik Toplu İşleme</b></summary>

Pipeline, ağ gidiş-dönüşlerini (RTT) önemli ölçüde azaltır ve toplu işlem hacmini artırır:

```csharp
// Explicit pipeline
rds.StartPipeline();
for (var i = 0; i < 1000; i++) rds.Set($"p:{i}", i);
var results = rds.StopPipeline(true);
```

**Otomatik mod** (üretim için önerilir):

```csharp
rds.AutoPipeline = 100;    // Auto-commit when 100 write operations accumulate
rds.FullPipeline = true;   // Both reads and writes enter the pipeline (throughput-first scenarios)
```

</details>

<details>
<summary><b>İleti Kuyrukları</b></summary>

#### Basit Kuyruk

```csharp
var queue = rds.GetQueue<OrderMsg>("orders");

// Producer
queue.Add(new OrderMsg { OrderId = "12345", Amount = 99.9m });

// Consumer (blocking wait; timeout=0 means block indefinitely)
var msg = queue.TakeOne(timeout: 30);
```

#### Güvenilir Kuyruk (En Az Bir Kez Semantiği)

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

#### Gecikmeli Kuyruk

```csharp
var delay = rds.GetDelayQueue<OrderMsg>("orders:delay");

// Available for consumption after 60 seconds
delay.Add(new OrderMsg { OrderId = "12345" }, delay: 60);

// Consume (auto-waits for due messages)
var msg = delay.TakeOne(timeout: 5);
```

#### Stream Kuyruğu (Redis 5.0+, Çok Tüketici Gruplu)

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
<summary><b>Yayınlama / Abone Olma</b></summary>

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
<summary><b>Kümeleme ve Yüksek Kullanılabilirlik</b></summary>

#### Çok Adresli Otomatik Yük Devretme

```csharp
// Comma-separated addresses; auto-failover on network errors;
// switches back to the primary node after 60 seconds
var rds = new FullRedis("10.0.0.1:6379,10.0.0.2:6379,10.0.0.3:6379", "pass", 0)
{
    ShieldingTime = 10,   // Shield unavailable nodes for 10 seconds (default)
    Retry = 3,            // Retry count (default)
};
```

#### Otomatik Küme Modu Algılama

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
<summary><b>Bulut Sağlayıcı Bağdaştırıcıları</b></summary>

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

**Genel Bulut Sağlayıcı Notları:**
- Genel bulut proxy modu: İç düğümlerin otomatik algılanmasını önlemek için `AutoDetect = false` (varsayılan) olarak bırakın
- Bağlantı kotası: Her bulut sağlayıcısının ve örnek boyutunun bağlantı sınırları vardır; havuzun `Max` parametresini buna göre ayarlayın
- TCP keepalive: Huawei Cloud varsayılan olarak 300 saniyelik TCP boşta kalma zaman aşımı kullanır; `Timeout` değerini bunun altına ayarlayın ve düzenli olarak PING gönderin

</details>

<details>
<summary><b>Serileştirme ve Kodlayıcılar</b></summary>

Varsayılan kodlayıcı: `RedisJsonEncoder` (yerleşik JSON ana bilgisayarı), kutudan çıktığı gibi kullanıma hazır.

```csharp
// Inspect current JSON configuration
var jsonHost = RedisJsonEncoder.GetJsonHost();

// Switch to a custom encoder (e.g., MessagePack)
rds.Encoder = new MyMessagePackEncoder();
```

İlkel türler (`String` / `Int32` / `Int64` / `Double` / `Boolean`) maksimum performans için JSON'a uğramadan doğrudan serileştirilir.

</details>

<details>
<summary><b>Güvenlik ve Kimlik Doğrulama</b></summary>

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
<summary><b>Gözlemlenebilirlik</b></summary>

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
<summary><b>Uzantı Paketleri</b></summary>

`NewLife.Redis.Extensions` derin ASP.NET Core entegrasyonu sunar:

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
<summary><b>Garnet Uyumluluğu</b></summary>

NewLife.Redis, Microsoft'un yüksek performanslı Redis uyumlu sunucusu [Garnet](https://github.com/microsoft/garnet) ürününü otomatik algılama ve zarif gerileme ile tamamen destekler.

```csharp
var redis = new FullRedis("127.0.0.1:7000", null, 0);

// Auto-detect server type
if (redis.IsGarnet)
    Console.WriteLine("Connected to Garnet server");

Console.WriteLine($"Server type: {redis.ServerType}");  // Redis / Garnet / Unknown
Console.WriteLine($"Server version: {redis.Version}");
```

| Özellik | Garnet Destek Durumu |
|---------|----------------------|
| String / List / Hash / Set / Sorted Set | ✅ Tamamen destekleniyor |
| HyperLogLog / Geo | ✅ Tamamen destekleniyor |
| Pub/Sub / Transactions / Lua Scripts | ✅ Tamamen destekleniyor |
| Pipeline | ✅ Tamamen destekleniyor |
| `RedisQueue<T>` / `RedisDelayQueue<T>` | ✅ Tamamen destekleniyor |
| `RedisReliableQueue<T>` | ✅ Tamamen destekleniyor |
| `RedisStream<T>` | ❌ Garnet, Stream'i henüz desteklemiyor; önerilen alternatiflerle birlikte otomatik olarak `NotSupportedException` fırlatır |

Bkz.: [Garnet Uyumluluk Belgeleri (中文)](Doc/Garnet兼容性.md)

</details>

### Başvuru

<details>
<summary><b>Özellik Tamamlanma Durumu</b></summary>

> Açıklama: ✅ Tamamlandı | 🔄 Planlanıyor | ❌ Açıkça Planlanmıyor

#### Veri Yapıları

| Yapı | Durum | Açıklama |
|-----------|--------|-------------|
| String KV + Toplu | ✅ | MGET/MSET/INCR/APPEND/GETRANGE vb. |
| List | ✅ | LPUSH/RPOP/LRANGE/LMOVE vb. |
| Hash | ✅ | HGET/HSET/HMGET/HSCAN vb. |
| Set | ✅ | SADD/SMEMBERS/SUNION/SDIFF vb. |
| Sorted Set | ✅ | ZADD/ZRANGE/ZPOPMIN/ZSCAN vb. |
| Stream | ✅ | Tam XADD/XREAD/XGROUP/XACK |
| Geo | ✅ | GEOADD/GEODIST/GEOSEARCH vb. |
| HyperLogLog | ✅ | PFADD/PFCOUNT/PFMERGE |
| Bitmap / Bitfield | 🔄 | SETBIT/BITCOUNT/BITFIELD |

#### İleti Kuyrukları

| Kuyruk Türü | Durum | Teslimat Semantiği |
|------------|--------|-------------------|
| `RedisQueue<T>` | ✅ | En fazla bir kez |
| `RedisReliableQueue<T>` | ✅ | En az bir kez (RPOPLPUSH + Ack) |
| `RedisDelayQueue<T>` | ✅ | Gecikmeli teslimat (Sorted Set) |
| `RedisStream<T>` | ✅ | Sıralı + Tüketici Grubu + XACK |
| `MultipleConsumerGroupsQueue<T>` | ✅ | Çok tüketici gruplu yayın |
| `PubSub` + `RedisEventBus` | ✅ | Gerçek zamanlı itme |
| RedLock Dağıtık Kilidi | 🔄 | Çok örnekli Redlock algoritması |

#### Küme Desteği

| Mod | Durum |
|------|--------|
| Standalone | ✅ |
| Master-Replica Çoğaltma | ✅ |
| Sentinel | ✅ |
| Yerel Cluster | ✅ |
| kvrocks Otomatik Uyum | ✅ |
| Garnet Otomatik Algılama | ✅ |
| Valkey Otomatik Algılama | ✅ |

#### Protokol ve Gelişmiş Özellikler

| Özellik | Durum |
|---------|--------|
| RESP2 Tam Destek | ✅ |
| RESP3 | ✅ |
| SSL/TLS | ✅ |
| ACL Kimlik Doğrulama | ✅ |
| İşlemler MULTI/EXEC/WATCH | ✅ |
| Lua Betikleri EVAL/EVALSHA | ✅ |
| Redis Functions | 🔄 Planlanıyor |
| Pipeline (Açık + Otomatik) | ✅ |
| Desen Aboneliği PSUBSCRIBE | 🔄 |
| UNLINK Eşzamansız Silme | 🔄 |

</details>

<details>
<summary><b>Performans Ölçümleri</b></summary>

Kaynakta yerleşik ölçüm (`Samples/Benchmark`), tipik sonuçlar (40 mantıksal işlemci, yerel Redis 7.0):

```
Write 400,000 items | 4 threads  | ~576,368 ops/s
Read  800,000 items | 8 threads  | ~647,249 ops/s
Delete 800,000 items | 8 threads | ~1,011,378 ops/s
Batch Write (pipeline) | 4 threads | ~1,800,000 ops/s
```

Manuel ölçüm tetikleme:

```csharp
rds.Bench(rand: true, batch: 100);  // Random keys + batch optimization
```

> Gerçek performans ağ RTT'si / değer boyutu / serileştirme karmaşıklığından etkilenir. Tekil değerlerin 1–1.4KB aralığında tutulması önerilir.

</details>

<details>
<summary><b>En İyi Uygulamalar</b></summary>

- **Tek örnek yeniden kullanımı**: `FullRedis` dahili bir bağlantı havuzuna sahiptir; uygulamanın tüm yaşam döngüsü boyunca tek bir örnek kullanılması kesinlikle önerilir — her seferinde `new` yapmayın
- **Anahtar tasarımı**: Hiyerarşik ayırıcı olarak `:` kullanın, ör. `user:1001:profile`; üretimde ad alanı yalıtımı için `Prefix` kullanın
- **Önce toplu işlem**: Tek anahtarlı işlemleri döngüye almak yerine `GetAll/SetAll` tercih edin; yazma işlemlerini otomatik birleştirmek için `AutoPipeline` kullanın
- **Değer boyutu**: Değerleri 1–2KB içinde tutun; büyük nesneleri bölün / sıkıştırın / alan düzeyinde depolama için Hash kullanın
- **Güvenilir tüketim**: İleti kaybını önlemek için üretimde basit List yerine `RedisReliableQueue<T>` kullanın
- **Bulut sağlayıcıları**: İç düğüm adresi sorunlarını önlemek için genel bulutlarda `AutoDetect = false` olarak bırakın
- **İzleme**: Üretimde `Counter` istatistiklerini etkinleştirin; sıcak yol günlük kaydı yükünden kaçınmak için `ClientLog` yalnızca hata ayıklarken açık olsun
- **SSL**: Genel bulutlarda ve üretim ortamlarında TLS şifreli aktarımı etkinleştirin

</details>

<details>
<summary><b>SSS</b></summary>

**S: Redis Cluster parçalamayı destekliyor mu?**
C: Evet. `FullRedis`, `AutoDetect=true` ile Cluster modunu otomatik algılar. CRC16 yönlendirme ve MOVED/ASK yönlendirmeleri uygulanmıştır. Genel bulut proxy modunda varsayılan `AutoDetect=false` değerini koruyun.

**S: StackExchange.Redis ile nasıl karşılaştırılır?**
C: NewLife.Redis, daha sezgisel bağlantı davranışı için bağlantı havuzu modeli kullanır (StackExchange'in çoklama modelinin aksine). Yerleşik ileti kuyruğu sarmalayıcıları (güvenilir kuyruk / gecikmeli kuyruk) temel farklılaştırıcıdır. Ayrıca .NET Framework 4.5'i destekler. Bkz. [Rekabet Analizi (中文)](Doc/竞品分析.md).

**S: Büyük değerlerin neden olduğu yavaş sorgular nasıl ele alınır?**
C: Veri yapılarını bölün (ör. alan başına Hash) + toplu okuma/yazma + ikili kodlayıcı + `MaxMessageSize` denetimi (varsayılan 1MB sınırı).

**S: Bağlantı havuzu tükenirse ne olur?**
C: Varsayılan üst sınır 100.000 bağlantıdır; normal iş yükleri bunu tüketmez. Havuz `Redis.PoolConfig` (`RedisPoolConfig`) ile yapılandırılabilir: en az boşta / en fazla kapasite / boşta temizleme süresi / en fazla yaşam süresi / ödünç alma bekleme zaman aşımı. `IdleTime` süresini aşan boşta bağlantılar ödünç verilirken proaktif olarak PING ile denetlenir; ana-yedek geçişi veya kademeli proxy güncelleme senaryolarında bağlantıları daha hızlı geri dönüştürmek için `MaxLifetime` değerini düşürün. Bekleme zaman aşımı görürseniz bağlantı sızıntılarını (eksik `Dispose`) veya bağlantıları aşırı uzun süre tutan işlemleri kontrol edin.

**S: Alibaba Cloud / Tencent Cloud üzerinde bağlantılar neden başarısız oluyor?**
C: Kontrol edin: ① `AutoDetect` `false` olarak ayarlı mı (doğru varsayılan)? ② Kimlik doğrulama biçimi doğru mu (Tencent Cloud `username=instanceId` gerektirir)? ③ Ağ güvenlik grubu / beyaz liste istemci IP'sine izin veriyor mu? ④ Küme sürümü veritabanı değiştirmek için SELECT kullanımını yasaklıyor mu?

**S: Garnet tüm özellikleri destekliyor mu?**
C: Temel işlemler, List/Hash/Set/ZSet/HLL/Geo ve kuyruklar desteklenir. Stream henüz desteklenmiyor ve alternatif olarak `RedisQueue<T>` kullanılması önerisiyle otomatik olarak `NotSupportedException` fırlatılır.

</details>

<details>
<summary><b>Yol Haritası</b></summary>

- [x] ~~RESP3 protokol desteği~~ (Tamamlandı)
- [ ] Redis Functions (FCALL/FUNCTION, Lua betiklerinin yerine)
- [ ] LMPOP / ZMPOP (Redis 7.0 toplu çıkarma)
- [ ] RedLock çok örnekli dağıtık kilit
- [ ] Bitmap / Bitfield işlemleri
- [ ] Desen aboneliği PSUBSCRIBE tam uygulaması
- [ ] UNLINK eşzamansız silme
- [ ] Prometheus metrik dışa aktarma bağdaştırıcısı
- [x] Alibaba Cloud Tair Uzantısı (TairString / TairHash / TairZSet desteklenir)
- [ ] Huawei Cloud DCS küme sürümü düğüm adresi eşleme bağdaştırıcısı
- [x] ~~Pub/Sub~~ (Tamamlandı)
- [x] ~~RedisStream çok tüketici grubu~~ (Tamamlandı)
- [x] ~~Garnet sunucu türü algılama~~ (Tamamlandı)

Geri bildirim ve özellik istekleri Issue / PR yoluyla memnuniyetle karşılanır.

</details>

<details>
<summary><b>Rekabet Karşılaştırması</b></summary>

| Yetenek | NewLife.Redis | StackExchange.Redis | FreeRedis | Notlar |
|------------|--------------|---------------------|-----------|-------|
| .NET Framework 4.5 | ✅ | ❌ (4.6.1+) | ❌ | Endüstriyel/kamu eski sistemleri için kritik |
| Bağlantı Modeli | Bağlantı Havuzu | Çoklama | Bağlantı Havuzu | Her birinin kendi kullanım senaryoları vardır |
| Komut Kapsamı | ~98% | ~95% | ~98% | Açıkça planlanmayanlar dışındaki tüm belgelenmiş komutlar |
| Yerleşik İleti Kuyruğu Sarmalayıcıları | ✅ Eksiksiz | ❌ | 🔄 Kısmi | Benzersiz güvenilir/gecikmeli kuyruklar |
| Yerleşik Serileştirme | ✅ | ❌ Elle | ❌ Elle | Ortak kod miktarını azaltır |
| Bulut Sağlayıcı Özel Bağdaştırıcıları | ✅ (Alibaba/Tencent/Huawei) | Genel | Genel | Özel belgeler |
| Garnet Açık Bağdaştırıcı | ✅ | ❌ | ❌ | Tür algılama + zarif gerileme |
| kvrocks Bağdaştırıcısı | ✅ | ❌ | ❌ | Otomatik algılama |
| Valkey Otomatik Algılama | ✅ | ❌ | ❌ | INFO `server=valkey` / `valkey_version` |
| APM İzleme | ITracer + ActivitySource (net8.0+) | ActivitySource | ❌ | Yerel OpenTelemetry entegrasyonu |
| RESP3 | ✅ | ✅ | ✅ | RESP3 test paketiyle doğrulandı |

Ayrıntılar için [Rekabet Analizi Belgesi (中文)](Doc/竞品分析.md) bakın.

</details>

### Sürüm Notları

- [ChangeLog.md](ChangeLog.md): sürüm geçmişi (Çince)
- [ChangeLog.en.md](ChangeLog.en.md): sürüm geçmişi (İngilizce)

## Katkıda Bulunma

### Derleme ve Test

```bash
dotnet build NewLife.Redis/NewLife.Redis.csproj -c Release
dotnet test XUnitTest -c Release
```

- Entegrasyon testleri çalışan bir Redis gerektirir: `REDIS_CONNECTION` ayarlayın veya `127.0.0.1:6379` üzerinde bir tane başlatın; aksi halde `[RedisFact]` / `[RedisTopologyFact]` ile işaretlenen testler otomatik olarak atlanır.
- NativeAOT duman testi: `AotSmoke/`, CI `.github/workflows/aot.yml` içinde.
- Kıyaslamalar: `Samples/Benchmark`.

### Depo Düzeni

| Dizin | Açıklama |
| --- | --- |
| `NewLife.Redis/` | İstemci kaynakları: bağlantı havuzu, RESP kodek, veri yapıları ve kuyruklar |
| `NewLife.Redis.Extensions/` | ASP.NET Core entegrasyonu: `IDistributedCache`, DI ve veri koruma |
| `NewLife.Extensions.Caching.Redis/` | Eski önbellek uzantısı uyumluluk paketi |
| `XUnitTest/` | xUnit test paketi (net11.0) |
| `AotSmoke/` | NativeAOT duman testi projesi |
| `Samples/` | Benchmark, WebDemo, QueueDemo, RedisSwitch ve mobil duman testi örnekleri |
| `Doc/` | Gereksinimler, mimari, özellik listesi ve konu belgeleri |

### Sürüm

`.github/workflows/publish.yml` iş akışını tetiklemek için `v` önekli bir etiket (örneğin `v7.0.2026.1024`) gönderin. İş akışı `NewLife.Redis` ve `NewLife.Redis.Extensions` paketlerini paketleyip NuGet.org ve GitHub Packages'a yayımlar ve notları eşleşen `ChangeLog.md` bölümünden alınan bir GitHub Release oluşturur; manuel çalıştırma yalnızca paketleri yayımlar.

### Geri Bildirim

1. Göndermeden önce `dotnet build` ve ilgili testlerin geçtiğinden emin olun; depo kod stiline ve commit kurallarına uyun
2. PR'lar: Değişiklikleri en aza indirin, gerekli açıklamaları ve test açıklamalarını ekleyin
3. Issue'lar: Sürümü, çalışma zamanı ortamını ve en küçük yeniden üretim senaryosunu belirtin

Topluluk: QQ grupları 1600800 / 1600838; GitHub Discussions / Issues.

## Ekip

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

2002 yılında kurulan NewLife ekibi, yirmi yılı aşkın süredir .NET ve IoT ekosistemi üzerinde çalışıyor, yaklaşık 100 açık kaynak projeyi (bunlardan 44'ü bu haritanın çekirdeğindedir) sürdürüyor ve enerji, lojistik, sağlık, endüstriyel kontrol ile internet sektörlerine yazılım ve donanım entegre çözümler sunuyor. “Öğrenmenin kıdemi olmaz — ustalık saygı kazandırır” sözüyle yaşıyoruz.

Açık kaynak bileşenleri NuGet'ten <!--nuget-total:start-->6.48M<!--nuget-total:end--> kez indirildi (ekosistem genelinde, 2026-10 itibarıyla).

Web sitesi: https://newlifex.com · Açık kaynak kuruluşu: https://github.com/NewLifeX

<details>
<summary>WeChat Resmi Hesabı: 智能大石头 (takip etmek için tarayın)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Lisans

MIT Lisansı. Ticari kullanım / değiştirme / yeniden dağıtma serbesttir (ek yetkilendirme gerekmez). Yalnızca telif hakkı bildirimini korumanız yeterlidir.

> Bu belge kullanım senaryonuzu kapsamıyorsa, bir Issue açmaktan çekinmeyin — belgeleri birlikte iyileştirelim!
