<<<<<<< HEAD
# Müşteri Aktarım Sistemi 
=======
# Müşteri Aktarım Sistemi (AI ile üretildi, kontrol edildi)
>>>>>>> 8cbc8afa2e6e8d8914b4f258d7ce1ecefb02af60

CSV dosyalarıyla gelen müşteri kayıtlarını doğrulayıp PostgreSQL'e aktaran, arka planda çalışan bir sistem. Tek dosyada 1 milyon satıra kadar denenmiştir. .NET backend ve Angular arayüzden oluşur.

## Özellikler

- CSV yükleme (sadece `.csv`, en fazla 200 MB), her dosya için benzersiz işlem numarası (GUID)
- Arka planda işleme, aynı anda birden fazla dosya (varsayılan 2)
- Satır satır okuma ve doğrulama: zorunlu alanlar, e-posta, T.C. kimlik algoritması, telefon, tarih
- Mükerrer tespiti (veritabanında olanlar ve dosya içinde tekrar edenler)
- Toplu yazma: 5000'lik gruplar, PostgreSQL binary `COPY`
- İşlem takibi: durum, ilerleme yüzdesi, sayaçlar, başlangıç/bitiş zamanı
- Hata listesi (sayfalı, türe göre filtreli) ve CSV olarak dışa aktarma
- Serilog ile konsol ve dosya loglama, merkezi hata yönetimi (`ProblemDetails`)

## Gereksinimler

- .NET SDK (proje `net11.0` hedefler)
- Docker Desktop (PostgreSQL için)
- Node.js ve npm (sadece arayüz için)

## Çalıştırma (önerilen: lokal)

```powershell
# 1. Veritabanı
docker compose up -d db

# 2. API (http://localhost:5000)
cd backend
dotnet run --project src/CustomerImport.Api --urls http://localhost:5000

# 3. Arayüz (başka bir terminalde, http://localhost:4200)
cd frontend
npm install
npm start
```

Tablolar API ilk açıldığında otomatik oluşturulur (EF Core migration). API dokümantasyonu için: `http://localhost:5000/scalar/v1` (Development ortamında).

## Docker ile çalıştırma (tek komut)

```powershell
docker compose --profile full up --build
```

- Arayüz: http://localhost:4200
- API ve dokümantasyon: http://localhost:5000/scalar/v1

Üç servis ayağa kalkar: `db` (PostgreSQL), `api` (.NET), `web` (Angular, nginx ile). Tablolar API açılışında otomatik oluşur.

**Not:** Bu yol geliştirme sırasında denenmedi, geliştirme lokalde yapıldı. Backend imajları `sdk:11.0` / `aspnet:11.0` etiketlerini kullanır. Bulunamazsa `11.0-preview` veya `10.0` kullanın.

## Örnek veri

`samples/sample-10000.csv` (10.000 satır) repoda hazırdır. Farklı boyutta üretmek için:

```powershell
dotnet run samples\GenerateSample.cs -- 1000000 samples\sample-1000000.csv
```

Üretici bilerek hatalı e-posta, hatalı T.C. kimlik ve mükerrer satırlar karıştırır. 10.000 satırlık dosya temiz bir veritabanına yüklenince beklenen sonuç: 9.734 başarılı, 179 hatalı, 87 mükerrer (`PartiallyCompleted`).

**Not:** Aynı dosyayı ikinci kez yüklerseniz geçerli satırların hepsi mükerrer sayılır ve işlem `Failed` olur. Bu beklenen davranıştır, mükerrer kontrolü çalışıyor demektir.

## Beklenen CSV formatı

Başlık satırı zorunludur. Kolon adlarında büyük/küçük harf, boşluk ve `_` farkı önemsizdir (`Customer ID`, `customer_id` aynıdır). Ayraç otomatik algılanır.

| Alan | Kural |
|---|---|
| Customer ID | Zorunlu, en fazla 50 karakter |
| First Name, Last Name | Zorunlu, en fazla 100 karakter |
| National ID | 11 hane, T.C. kimlik algoritmasına uygun |
| Email | Zorunlu, geçerli format, en fazla 200 karakter |
| Phone | 10 haneli Türkiye numarası (`0`, `+90`, boşluk ve parantez temizlenir) |
| Birth Date | `yyyy-MM-dd`, `dd.MM.yyyy` veya `dd/MM/yyyy`; 1900'den önce ve gelecek olamaz |
| Created Date | Aynı formatlar; gelecekte olamaz |

## API

Ayrıntılı ve denenebilir doküman: `/scalar/v1`. Makine okunabilir hali: `docs/openapi.json`.

| Metot | Yol | Açıklama |
|---|---|---|
| POST | `/api/imports` | CSV yükler (`multipart/form-data`, alan adı `file`). 202 döner, `Location` header'ı işlem adresidir |
| GET | `/api/imports?page=1&pageSize=20` | Yüklenen dosyaların geçmişi (en yeni önce, `pageSize` en fazla 100) |
| GET | `/api/imports/{id}` | İşlem durumu ve sayaçlar |
| GET | `/api/imports/{id}/errors?type=&page=1&pageSize=50` | Hatalı/mükerrer kayıtlar. `type`: `Validation` veya `Duplicate` |
| GET | `/api/imports/{id}/errors/export` | Hata raporunu CSV olarak indirir |

Hatalar `ProblemDetails` (RFC 7807) formatında döner. İşlem durumları: `Pending`, `Processing`, `Completed`, `Failed`, `PartiallyCompleted`.

Durum kuralı: hiç başarılı kayıt yoksa `Failed`; hata veya mükerrer varsa `PartiallyCompleted`; hepsi başarılıysa `Completed`.

## Performans (1.000.000 satır)

Tek çalıştırma, Release modu, yerel makine, PostgreSQL Docker'da:

| Ölçüm | Değer |
|---|---|
| Dosya | 1.000.000 satır, yaklaşık 110 MB |
| Süre | 55 sn (yaklaşık 18.000 satır/sn) |
| API peak bellek (working set) | 244 MB |
| Sonuç | 973.446 başarılı, 17.864 hatalı, 8.690 mükerrer |

Sonuçlar makineye göre değişir. Bellek sabit kalır çünkü dosya satır satır okunur, kayıtlar 5000'lik gruplar halinde yazılır ve hata kayıtları kaydedilince takipten çıkarılır.

## Testler

```powershell
docker compose up -d db
cd backend
dotnet test
```

- **Unit testler:** T.C. kimlik algoritması, satır doğrulama, CSV okuyucu, hata raporu yazıcı, yükleme servisi
- **Integration testler:** Gerçek PostgreSQL'e karşı, ayrı `customerimport_test` veritabanında (geliştirme verisi etkilenmez). Uçtan uca yükleme, hata satır numaraları, mükerrerler, **aynı dosyanın eşzamanlı yüklenmesinde tutarlılık**, CSV export

Test veritabanı bağlantısı `TEST_DB_CONNECTION` ortam değişkeniyle değiştirilebilir.

## Bilinen sınırlar

- Kuyruk bellekte tutulur. Servis yeniden başlarsa `Pending` işler tekrar kuyruğa alınır, `Processing`'de yarım kalanlar `Failed` yapılır (yeniden denenmez).
- Kimlik doğrulama yoktur.
- Veritabanı şifresi geliştirme içindir. Gerçek ortamda environment variable veya secret manager ile verilmelidir.
- Yüklenen dosyalar yerel diskte (`uploads/`) tutulur ve işlem sonrası silinmez.

Mimari ve teknik tercihler için: [docs/architecture.md](docs/architecture.md)