# Mimari ve Teknik Tercihler

## Katmanlar

```
Api  ──►  Application  ──►  Domain
  └──►  Infrastructure ──►  Application, Domain
```

| Katman | Sorumluluk |
|---|---|
| **Domain** | Entity'ler (`ImportJob`, `Customer`, `ImportError`) ve enum'lar. Hiçbir pakete bağımlı değil |
| **Application** | İş mantığı: CSV okuma, satır doğrulama, işleme akışı, servisler. Dış dünyayı sadece interface'lerle tanır (`IFileStorage`, `IImportQueue`, `ICustomerBulkWriter`, repository'ler) |
| **Infrastructure** | EF Core/Npgsql, binary COPY, yerel dosya depolama, `Channel` kuyruğu, `BackgroundService` |
| **Api** | Controller, global exception handler, Serilog, OpenAPI/Scalar, açılışta migration |

İş mantığı EF'e veya diske bağlı olmadığı için unit testlerde interface'ler sahte nesneyle değiştirilebiliyor.

## Akış

```
POST /api/imports
  → format/boyut kontrolü → dosya diske (GUID adıyla) → ImportJob(Pending) → kuyruğa jobId → 202

ImportWorker (N paralel tüketici)
  → job'u al → Processing → CSV'yi satır satır oku
  → her satırı doğrula
       geçersiz → import_errors (Validation)
       geçerli  → 5000'lik batch
  → batch dolunca: staging tablosuna COPY → INSERT ... ON CONFLICT DO NOTHING
       eklenmeyenler → import_errors (Duplicate)
  → sayaçlar periyodik güncellenir → Completed / PartiallyCompleted / Failed
```

## Teknik tercihler

| Konu | Tercih | Gerekçe |
|---|---|---|
| Arka plan işleme | `Channel<Guid>` + `BackgroundService` | Yükleme isteği dosyayı işlemeyi beklemeden hemen dönsün ve aynı anda birden fazla dosya işlenebilsin diye bellek içi bir kuyruk ile sürekli çalışan bir worker kullandık. RabbitMQ gibi ayrı bir servis kurmak bu ödev için gereksiz olurdu. Kuyrukta dosya değil sadece iş numarası (Guid) taşınır, işin gerçek durumu veritabanında durduğu için uygulama yeniden başlarsa bekleyen işler tekrar kuyruğa alınır. |
| Eşzamanlı dosya | Ayarlanabilir tüketici sayısı (`Import:MaxConcurrentJobs`) | Her job kendi DI scope'unda, yani kendi `DbContext`'inde çalışır (`DbContext` thread-safe değil) |
| Bellek | `IAsyncEnumerable` ile satır satır okuma, 5000'lik batch | Dosya hiçbir zaman belleğe tümüyle alınmaz |
| Toplu yazma | Npgsql binary `COPY` ile geçici tabloya, oradan `INSERT … SELECT` | EF ile tek tek insert 1M satırda çok yavaş. Staging, mükerrer yönetimini tek SQL'e indirir |
| Mükerrer kontrolü | `NationalId` üzerinde unique index + `ON CONFLICT DO NOTHING` + `RETURNING` | Hem veritabanındaki hem dosya içindeki hem de eşzamanlı işlerdeki mükerrerleri yakalar. Bellekte 1M'lik HashSet gerekmez |
| Deadlock önlemi | Eklemede `ORDER BY national_id, row_no` | Aynı anda çalışan işler kayıtları aynı sırayla kilitler. Aynı kimlikte dosyadaki ilk satır kazanır |
| CSV | CsvHelper | Tırnaklı alan, ayraç algılama, BOM desteği hazır |
| Tarihler | UTC olarak saklanır | Npgsql `timestamptz` için `Kind=Utc` ister |
| Hata raporu | Veritabanından akıtılarak CSV'ye yazılır | Yüz binlerce hata satırı belleğe alınmaz |
| Hata kayıtları | Satır numarası ve ham satır saklanır | Kullanıcı hatayı kaynak dosyada bulabilir |
| Dosya adı | Diskte GUID, orijinal ad sadece veritabanında | Path traversal riskini ortadan kaldırır |
| Hata yönetimi | `IExceptionHandler` + `ProblemDetails` | Tek yerde, tutarlı format. 500'de iç detay istemciye verilmez |
| Dokümantasyon | Yerleşik OpenAPI + Scalar | .NET'te hazır, ek bağımlılık az |

## Veritabanı

Üç tablo: `import_jobs`, `customers`, `import_errors`.

- `customers.NationalId` unique (mükerrer kontrolünün temeli)
- `import_errors (ImportJobId, RowNumber)` birleşik index (hata listesi ve export sorguları için)
- `import_jobs.UploadedAt` index (geçmiş listesi)

Migration dosyaları `backend/src/CustomerImport.Infrastructure/Persistence/Migrations` altındadır ve API açılışında otomatik uygulanır.

## Dayanıklılık

Kuyruk bellekte olduğu için, servis başlarken `ImportWorker` şunu yapar: `Pending` işleri tekrar kuyruğa alır, `Processing`'de kalanları `Failed` yapar (sebep: servis yeniden başladı). Yarım kalan işi sürdürmek yerine bu yolu seçtik çünkü basit ve öngörülebilir. Kullanıcı dosyayı yeniden yükleyebilir. Mükerrer kontrolü sayesinde bu güvenlidir.

## Bilinçli olarak yapılmayanlar

- **Kalıcı kuyruk** (RabbitMQ, Hangfire): şuan için gereksiz karmaşıklık. Ölçeklenecekse ilk değişecek yer burası olur.
- **Yarım işi devam ettirme / checkpoint**
- **Kimlik doğrulama, yetkilendirme**
- **Dosya temizliği:** işlenen dosyalar silinmez
- **`IOptions` ile tipli ayar:** yapılandırma şu an anahtar ile okunuyor
- **`IImportService` arayüzü:** tek implementasyon olduğu ve integration testler gerçek servisi kullandığı için eklenmedi
