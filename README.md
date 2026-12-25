# Ekskava — Hafriyat ve iş makinesi takip

Hafriyat firması sahibinin operatörlerini, makinelerini, yakıtını, masraflarını ve ödemelerini takip ettiği çok kiracılı (multi-tenant) web uygulaması. Operatörler telefondan puantaj/yakıt/masraf girer, patron onaylar, düzeltir ve raporlar.

## Mimari

ProjectBase şablonundan türetildi (.NET 10, Clean Architecture):

| Proje | İçerik |
|---|---|
| `Domain` | Aggregate'ler (Company, User, CompanyMember, Driver+DriverRate, Machine, Site, Customer, WorkLog, FuelEntry, Expense, DriverPayment, MaintenanceRecord, AlertRule, Alert, RecordRevision), value object'ler (PaySnapshot, FieldChange), domain event'ler, `WorkPayCalculator` |
| `Application` | CQRS (MediatR), FluentValidation, AutoMapper, sayfalama, olay işleyiciler (uyarı kuralları, sayaç güncelleme, revizyon yazma, SignalR bildirimleri), Hangfire günlük kontrol işi, raporlar |
| `Infrastructure` | EF Core 10 + PostgreSQL, adlandırılmış sorgu filtreleri (`SoftDelete`, `Tenant`), sorgu repository'leri (projeksiyonlu okuma) |
| `Integration` | JWT, şifre hash, oturumdaki kullanıcı |
| `WebApi` | Controller'lar, SignalR hub (`/notification-hub`), global hata middleware'i, Hangfire, rate limit |
| `WebUI` | React 19 + Vite + TypeScript + Tailwind v4, React Query, SignalR istemcisi — mobil öncelikli, PWA manifest'li |

## Hesaplar ve giriş

- **Patron / yönetici:** e-posta ve şifre ile girer. E-posta sistem genelinde benzersizdir.
- **Operatör:** hesabını patronu açar; yalnızca kullanıcı adı ve şifre ile girer. E-posta gönderilmez, hesabı tanımak için tutulur.
- Hesap (`User`) şirketten bağımsızdır; şirketteki rolü ve operatör kartı `CompanyMember` ile bağlanır. Aynı e-postayı ikinci bir patron eklerse yeni hesap açılmaz, mevcut hesap bağlanır ve şifre belirlenemez. Operatör üst menüden şirket değiştirir.
- Birden fazla şirkete bağlı hesabın şifresi, e-postası ve kullanıcı adı patronlar tarafından değiştirilemez.

## Hesaplama ve ödeme kuralları

- **Birim:** kamyona sefer, m³ ve kg fiyatı ayrı ayrı girilir, puantajda hangisine göre hesaplanacağı seçilir; diğer makineler saatle hesaplanır. Fiyat ve birim puantaja kayıt anında kopyalanır; tarife sonradan değişse de eski kayıt değişmez. Şantiyede sefer fiyatı varsa seferle çalışan kamyonun fiyatının yerine geçer.
- **Özel tutar:** yönetici puantajda müşteri ve/veya operatör için farklı bir toplam girebilir. Hesaplarda bu tutar geçerlidir; birim fiyat ve tarife değişmez, normal tutar `NormalBillingAmount` / `NormalDriverCost` alanlarında saklanır ve yöneticinin raporlarında "Özel tutar (normali …)" diye gösterilir. Müşteri dökümünde yalnızca "Özel tutar" yazar, birim fiyat boş kalır.
- **Operatör ödemesi:** avans/hakediş ödemesi puantajlara dağıtılabilir (`WorkLogPayment`), puantaj kısmen ödenebilir. Puantaja sayılmayan kısım sonraki hesap kapatmada düşülür.
- **Müşteri ödemesi:** `CustomerPayment`; peşinat da bir ödeme türüdür ve hakedişten düşülür. Şantiyesiz ödeme müşterinin tüm işlerine sayılır.
- **Mazot fiyatı:** puantaja o günün pompa fiyatı yazılır. Opet'in üyelik istemeyen, resmî olmayan servisinden alınır; yalnızca il kodu ve tarih gönderilir. Kapatmak için `FuelPrices__Enabled=false`. Fiyat her gün 00:30, 06:30, 12:30 ve 21:30'da ve her açılışta alınır; bugüne ait yeni fiyat açıklanmadıysa son fiyat yazılır, değişiklik geç gelirse kendiliğinden düzelir. Servis çalışmazsa kayıtlar etkilenmez, fiyat elle girilebilir.
- **Kim neyi görür:** müşteri dökümünde (ekran, PDF, Excel) operatör parası ve özel tutarın normali hiç yer almaz; operatöre müşteri adı, fiyatı ve tutarı sunucudan hiç gönderilmez. `reports_e2e.py` ikisini de denetler.
- **Excel:** `GET /api/reports/excel?kind=Overview|Payroll|Driver|Machines|Machine|Sites|Statement|Customers`.

## Çalıştırma (geliştirme)

Gereksinim: .NET 10 SDK, Node 22+, PostgreSQL 16.

Önce `WebApi/appsettings.Development.example.json` dosyasını `WebApi/appsettings.Development.json` adıyla kopyalayıp veritabanı parolanızı ve rastgele bir `Jwt:Secret` yazın. Bu dosya repoya gönderilmez.

```powershell
dotnet ef database update -p Infrastructure -s WebApi
```

```powershell
dotnet run --project WebApi --launch-profile http
```

```powershell
npm --prefix WebUI install; npm --prefix WebUI run dev
```

- Arayüz: http://localhost:5173 (aynı Wi-Fi'deki telefondan `http://<bilgisayar-ip>:5173`)
- API / Swagger: http://localhost:5219/swagger
- Hangfire paneli: http://localhost:5219/hangfire (yalnızca yerel makineden)

Hangfire veritabanı (`EkskavaHangfire`) önceden oluşturulmuş olmalıdır.

## Canlı ortam ve CI/CD

Yayında tek uygulama vardır: `WebUI` derlenip `WebApi/wwwroot` içine konur, API ve arayüz aynı adresten sunulur.

`.github/workflows/ci-cd.yml` her push ve PR'da projeyi derler, model ile migration'ların uyumunu denetler ve yayın paketini boş bir PostgreSQL üzerinde `tests/e2e` senaryolarıyla dener. `main` dalında hepsi geçerse aynı paket Azure App Service'e gönderilir (OIDC ile, repoda parola tutulmadan).

Canlı adres: https://ekskava.azurewebsites.net (App Service F1, veritabanı Supabase PostgreSQL).

Yayın adımı `AZURE_WEBAPP_NAME` repo değişkeni ile `production` ortamındaki `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` değişkenlerini kullanır. Azure kimliği yalnızca bu ortamdan (`main` dalı) alınabilir ve yalnızca bu uygulamaya yetkilidir.

Supabase'de Session pooler (5432) kullanılır. `public` şemasında `anon` ve `authenticated` rollerinin varsayılan yetkileri kaldırılmıştır; veriye yalnızca API üzerinden erişilir.

App Service ortam değişkenleri:

| Ad | Değer |
|---|---|
| `ConnectionStrings__DefaultConnection` | PostgreSQL bağlantısı (`SSL Mode=Require`) |
| `Jwt__Secret` | En az 32 karakter rastgele değer |
| `Database__AutoMigrate` | `true` |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` (gerçek istemci IP'si; giriş denemesi sınırı için gerekli) |
