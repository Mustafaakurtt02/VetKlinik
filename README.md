# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** (B201210052)
- **Ad Soyad:** (Mustafa Kurt)
- **Ders Grubu:** (1/A)
- **GitHub:** (https://github.com/Mustafaakurtt02/VetKlinik)

## Proje Tanıtımı

VetKlinik, bir veteriner kliniğinin hizmetlerini, hekimlerini, evcil hayvanların aşı ve muayene geçmişini ve hayvan sahiplerinin randevularını yöneten bir web uygulamasıdır. Üç tür kullanıcı vardır:

- **Üye (hayvan sahibi):** Kayıt olur, hayvanlarını ekler, hizmet, hekim ve saat seçerek randevu alır, aşı takvimini görür.
- **Veteriner:** Kendi randevularını onaylar veya reddeder, muayene notu girer, aşı kaydı ekler.
- **Admin:** Klinik, hizmet ve veteriner tanımlarını yönetir, tüm randevuları görür, randevuları erteler, yönetim panelinden özet bilgileri izler.

Uygulama ayrıca, kendi işlevlerini bir yapay zekâ asistanının çağırabileceği araçlar olarak sunan bir **MCP sunucusu** içerir. Örneğin bir asistan "Pamuk'un bir sonraki aşısı ne zaman?" sorusunu `asi_takvimi` aracıyla doğrudan bu uygulamadan yanıtlayabilir.

Randevu kuralları (hekim müsaitliği, hizmet süresi, çakışma kontrolü) **tek bir servis katmanında** yazılmıştır. MVC sayfaları, REST API ve MCP araçları aynı servisleri çağırır.

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahip"
    ApplicationUser ||--o| Veterinarian : "hesap"
    Clinic ||--o{ VetService : "sunar"
    Clinic ||--o{ Veterinarian : "çalıştırır"
    Veterinarian ||--o{ VeterinarianService : "verir"
    VetService ||--o{ VeterinarianService : "verilir"
    Veterinarian ||--o{ VeterinarianAvailability : "müsaitlik"
    Pet ||--o{ Vaccination : "aşı kaydı"
    Pet ||--o{ Appointment : "randevu"
    Veterinarian ||--o{ Appointment : "bakar"
    VetService ||--o{ Appointment : "hizmet"

    ApplicationUser {
        string Id PK
        string FullName
        string Email
    }
    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        time OpeningTime
        time ClosingTime
    }
    VetService {
        int Id PK
        int ClinicId FK
        string Name
        int DurationMinutes
        decimal Price
    }
    Veterinarian {
        int Id PK
        int ClinicId FK
        string UserId FK
        string FullName
        string Specialties
    }
    VeterinarianService {
        int VeterinarianId PK
        int VetServiceId PK
    }
    VeterinarianAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
    }
    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal Weight
        string PhotoPath
    }
    Vaccination {
        int Id PK
        int PetId FK
        string VaccineName
        date DateGiven
        date NextDoseDate
    }
    Appointment {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int VetServiceId FK
        datetime StartTime
        datetime EndTime
        int DurationMinutes
        decimal Price
        int Status
        string ExaminationNote
    }
```
Kullanılan teknolojiler

| Alan | Teknoloji |
|---|---|
| Çatı | ASP.NET Core MVC (.NET 10), C# |
| Veritabanı | SQLite, Entity Framework Core (Code First, Migration), LINQ |
| Kimlik doğrulama | ASP.NET Core Identity (çerez), MCP ucu için JWT Bearer |
| Yapay zekâ entegrasyonu | `ModelContextProtocol.AspNetCore` (MCP C# SDK) |
| Front-end | Bootstrap 5, HTML5, CSS3, JavaScript, jQuery |


Roller ve giriş bilgileri

| Rol | Yapabildikleri |
|---|---|
| **Admin** | Klinik, hizmet ve veteriner CRUD. Hekim müsaitlik saatlerini düzenleme. Tüm randevuları görme, onaylama, reddetme, erteleme ve silme. Aşı kayıtları. Yönetim paneli |
| **Veteriner** | Yalnızca **kendi** randevularını görme, onaylama, reddetme, tamamlama ve muayene notu girme. Aşı kayıtlarını yönetme |
| **Üye** | Kayıt olma. Kendi hayvanları için CRUD (fotoğraf yükleme dahil). Randevu alma, görme ve iptal etme. Kendi hayvanlarının aşılarını görme |

Uygulama ilk çalıştığında şu hesaplar otomatik oluşturulur:

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | `[ogrenci-numaran]@sakarya.edu.tr` | `sau` |
| Veteriner (örnek) | `vet@vetklinik.com` | `Vet123!` |

Üye hesabı **Kayıt ol** sayfasından açılır. Yeni veteriner hesapları Admin panelinden eklenir.



Kurulum ve çalıştırma

Gereksinim: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

```bash
git clone https://github.com/Mustafaakurtt02/VetKlinik.git
cd VetKlinik
dotnet run
```

- İlk çalıştırmada SQLite veritabanı (`app.db`) **otomatik oluşturulur**, migration'lar uygulanır ve örnek veriler (roller, admin, klinik, hizmetler, örnek veteriner) eklenir.
- Terminalde yazan adresi (örn. `http://localhost:5179`) tarayıcıda açın.
- **Gizli bilgiler depoda tutulmaz.** MCP için kullanılan JWT imza anahtarı `appsettings.json` içinde boştur. Yapılandırmada verilmezse uygulama her açılışta rastgele bir anahtar üretir, bu durumda uygulama yeniden başlayınca eski token'lar geçersiz olur. Kalıcı anahtar vermek için:

```bash
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "en-az-32-karakterlik-gizli-bir-deger-yazin"
```


Mimari ve iş kuralları

```
MVC sayfaları ─┐
REST API ──────┼──▶  Servis katmanı (IAppointmentService, IVaccinationService) ──▶ EF Core ──▶ SQLite
MCP araçları ──┘
```

**Randevu kuralları** (`AppointmentService`):

1. Seçilen saat, hekimin o günkü **müsaitlik aralığına** hizmet süresiyle birlikte sığmalıdır.
2. Çakışma kontrolü: `yeni.Başlangıç < mevcut.Bitiş  VE  yeni.Bitiş > mevcut.Başlangıç`. Randevunun bitişi `başlangıç + hizmet süresi` olarak saklanır. Reddedilen ve iptal edilen randevular çakışmaya sayılmaz.
3. Aynı hayvan aynı saatte iki randevu alamaz.
4. Geçmiş tarihe ve 60 günden uzağa randevu alınamaz.
5. Yeni randevu **Bekliyor** durumunda açılır. Veteriner veya admin onaylar ya da reddeder.
6. Eşzamanlı isteklerde iki kişinin aynı saati almasını önlemek için oluşturma işlemi bir kilit (`SemaphoreSlim`) ile sıraya alınır.

Ekran görüntüleri

### Ana sayfa ve admin paneli

![Ana sayfa](docs/images/ana-sayfa.png)

![Admin paneli](docs/images/admin-paneli.png)

### Hekim müsaitlik saatleri (Admin)

![Hekim müsaitlik](docs/images/hekim-musaitlik.png)

### Üye: randevu alma ve randevularım

![Randevu alma](docs/images/uye-randevu-al.png)

![Randevularım](docs/images/uye-randevularim.png)

### Veteriner: randevu onaylama, reddetme ve muayene notu

![Veteriner randevu detayı](docs/images/veteriner-randevu-detay.png)

### Aşı kayıtları

![Aşı kayıtları](docs/images/asi-kayitlari.png)

## 8. REST API

Tarayıcıdan giriş yapılmışsa Identity çerezi API'de de geçerlidir. Giriş yapılmadan erişilebilen uçlar işaretlidir. Yetkisiz istekler girişe yönlendirilmez, **401** ya da **403** döner.

| Yöntem | Adres | Açıklama | Erişim |
|---|---|---|---|
| GET | `/api/veterinarians?serviceId=1` | Hekim listesi, isteğe bağlı hizmete göre filtreli | Herkese açık |
| GET | `/api/veterinarians/available?serviceId=1&date=2026-12-07` | O gün boş saati olan hekimler ve saatleri | Herkese açık |
| GET | `/api/veterinarians/{id}/slots?serviceId=1&date=2026-12-07` | Tek hekimin boş saatleri | Herkese açık |
| GET | `/api/pets/{id}/vaccinations` | Hayvanın aşı geçmişi, yaklaşan ve geciken aşıları | Hayvanın sahibi, veteriner, admin |
| GET | `/api/appointments?status=Pending&from=2026-12-01&to=2026-12-31` | Randevular (role göre kapsamı değişir), filtreli | Giriş yapmış kullanıcı |
| GET | `/api/appointments/{id}` | Tek randevu | Giriş yapmış kullanıcı (kendi kapsamında) |
| POST | `/api/appointments` | Randevu oluşturur | Üye |
| GET | `/api/reports/service-summary?from=...&to=...` | Hizmet türüne göre randevu sayısı ve ciro | Admin |
| POST | `/api/auth/token` | MCP istemcileri için JWT token verir | Herkese açık |

LINQ ile filtreleme, gruplama (hizmete göre rapor), `Any` ile ilişkili kayıt filtreleme kullanılmıştır. Yanıtlarda entity yerine **DTO** döner.

**Durum kodları:** `200` başarılı okuma, `201` oluşturuldu, `400` geçersiz istek ya da iş kuralı ihlali (nedeni yanıtta), `401` giriş yok, `403` rol yetersiz, `404` bulunamadı ya da erişim yok.


Örnek istek ve cevap

`GET /api/veterinarians?serviceId=1`

```json
[
  {
    "id": 1,
    "fullName": "Dr. Ayşe Yılmaz",
    "specialties": "Küçük hayvan, Dahiliye",
    "services": ["Aşı", "Genel Muayene", "Kısırlaştırma", "Tıraş ve Bakım"]
  }
]
```

![GET /api/veterinarians](docs/images/api-veterinarians.png)

`POST /api/appointments` (üye girişi yapılmışken)

```json
{ "petId": 2, "serviceId": 1, "veterinarianId": 1, "startTime": "2026-12-07T10:00:00" }
```

Yanıt **201 Created**:

```json
{
  "id": 7,
  "petName": "gunescat",
  "serviceName": "Genel Muayene",
  "veterinarianName": "Dr. Ayşe Yılmaz",
  "startTime": "2026-12-07T10:00:00",
  "endTime": "2026-12-07T10:30:00",
  "durationMinutes": 30,
  "price": 500,
  "status": "Pending",
  "rejectionReason": null,
  "examinationNote": null
}
```

![POST /api/appointments 201](docs/images/api-randevu-201.png)

Aynı saat tekrar istenirse **400 Bad Request** döner ve çakışmanın nedeni `detail` alanında açıklanır:

![POST /api/appointments 400](docs/images/api-randevu-400.png)

##  MCP sunucusu (Yapay Zekâ Entegrasyonu)

Sunucu `ModelContextProtocol.AspNetCore` paketiyle yazılmıştır ve **Streamable HTTP** ile `/mcp` adresinde yayın yapar. Araçlar iş kuralı yazmaz, MVC ve REST API'nin kullandığı servisleri (`IAppointmentService`, `IVaccinationService`) çağırır.

### Yetkilendirme

- `/mcp` ucu **JWT Bearer** ile korunur. Token'sız istek `401` döner.
- Token, `POST /api/auth/token` ucundan e-posta ve şifre ile alınır (60 dakika geçerli).
- Araçlar kullanıcı kimliğini token'dan alır. İstemcinin yazdığı bir parametreye güvenilmez.
- Hayvan adı yalnızca **giriş yapan kullanıcının** hayvanları arasında aranır. Başkasının verisine erişilemez.
- Yetkisiz araçlar, kullanıcının araç listesinde hiç görünmez.

Token alma örneği (PowerShell):

```powershell
(Invoke-RestMethod -Method Post -Uri http://localhost:5179/api/auth/token `
  -ContentType "application/json" `
  -Body '{"email":"EPOSTA","password":"SIFRE"}').token
```

### Araçlar

| Araç | Rol | Açıklama |
|---|---|---|
| `hizmetleri_listele` | Giriş yapmış herkes | Hizmetleri (id, ad, süre, ücret) listeler |
| `uygun_saatler(hizmetId, tarih)` | Giriş yapmış herkes | O gün boş olan hekimleri ve saatleri listeler |
| `hayvanlarim_listele` | Üye | Kullanıcının kendi hayvanlarını listeler |
| `asi_takvimi(hayvanAdi)` | Üye | Hayvanın geçmiş, yaklaşan ve geciken aşılarını döner |
| `randevu_olustur(hayvanAdi, hizmetId, hekimId, baslangic)` | Üye | "Bekliyor" durumunda randevu oluşturur, çakışma varsa nedenini açıklar (**veri yazan araç**) |

### MCP Inspector ile test

Test için MCP Inspector kullanılmıştır (`npx @modelcontextprotocol/inspector`). Bağlantı: Streamable HTTP, `http://localhost:5179/mcp`, `Authorization: Bearer <token>` başlığı.

**Üye hesabıyla araç listesi**

![Üye hesabıyla görünen 5 MCP aracı](docs/images/mcp-arac-listesi.png)

**hizmetleri_listele**: klinikteki hizmetler ve süreleri

![hizmetleri_listele sonucu](docs/images/mcp-hizmetleri-listele.png)

**hayvanlarim_listele**: yalnızca giriş yapan kullanıcının hayvanları

![hayvanlarim_listele sonucu](docs/images/mcp-hayvanlarim-listele.png)

**uygun_saatler**: seçilen hizmet için o gün boş olan hekimler ve saatler

![uygun_saatler sonucu](docs/images/mcp-uygun-saatler.png)

**randevu_olustur**: randevu "Bekliyor" durumunda oluşturulur

![Başarılı randevu oluşturma](docs/images/mcp-randevu-olustur-basarili.png)

**randevu_olustur (çakışma)**: aynı saat tekrar istenince çakışmanın nedeni açıklanır

![Çakışma mesajı](docs/images/mcp-randevu-cakisma.png)

**asi_takvimi**: hayvanın bir sonraki aşısı

![asi_takvimi sonucu](docs/images/mcp-asi-takvimi.png)

**Rol kısıtlaması**: Admin token'ı ile yalnızca yetkili araçlar listelenir

![Admin token'ı ile kısıtlı araç listesi](docs/images/mcp-admin-kisitli-arac-listesi.png)

##  Front-end

| Teknoloji | Nerede kullanıldı |
|---|---|
| **Bootstrap 5** | Izgara düzeni (grid), gezinme çubuğu, form, tablo, kart, rozet, uyarı ve **modal** bileşenleri. Tema renkleri `site.css` içinde Bootstrap değişkenlerine bağlanmıştır |
| **HTML5** | Anlamsal etiketler (`header`, `main`, `footer`, `section`, `aside`), `type="date"`, `type="time"`, `type="search"`, `required`, `maxlength`, `accept` |
| **CSS3** | CSS değişkenleri, Flexbox ve CSS Grid, `clamp()` ile akışkan yazı boyutu, mobil uyumlu düzen, `prefers-reduced-motion` desteği |
| **JavaScript** | `Date` ile tarih sınırları, DOM işlemleri, olay yönetimi |
| **jQuery** | AJAX (`$.getJSON`), DOM işlemleri, olay yönetimi, animasyon ve jQuery Validation |

**jQuery kullanılan yerler**

- **Randevu alma ve erteleme sayfaları:** Hizmet seçilince `$.getJSON` ile REST API'den hekimler, tarih seçilince boş saatler sayfa yenilenmeden getirilir. Saat düğmeleri dinamik oluşturulur.
- **Genel davranışlar** (`wwwroot/js/site.js`): Başarı mesajları 5 saniye sonra `fadeOut` ile kaybolur. 6 satırdan uzun tablolara canlı arama kutusu eklenir. `maxlength` sınırı olan metin alanlarına karakter sayacı eklenir. Silme ve iptal işlemlerinde Bootstrap modal ile onay istenir.
- **Form doğrulaması:** `jquery-validation` ile alanlar sunucuya gitmeden doğrulanır.

Arayüz masaüstü ve mobil ekranlarda çalışır.

##  Doğrulama ve güvenlik

**Validation (istemci ve sunucu).** Formlarda hem istemci tarafı (HTML5 ve jQuery Validation) hem sunucu tarafı (veri anotasyonları ve `ModelState`) doğrulama kullanılır. Tarih karşılaştırmaları, saat çakışmaları ve dosya yükleme kontrolleri gibi tek alanlı anotasyonların yakalayamadığı kurallar controller ve servis katmanında yazılmıştır.

**Authorization.**

- Bir üye, adres çubuğunda `id` değiştirerek başka bir üyenin hayvanını veya randevusunu **göremez**. Sorgular daima giriş yapan kullanıcının kaydıyla sınırlandırılır ve yetkisiz erişimde **404** döner (kaydın var olduğu bile belli edilmez).
- Veteriner yalnızca kendi randevularını görür ve işlem yapar. Bu kısıt hem listeleme sorgusunda hem servis metotlarında uygulanır.
- Sahip bilgisi formdan değil oturumdaki kullanıcıdan atanır.
- Yönetim ekranları `[Authorize(Roles = "Admin")]` ile korunur.

![Başka üyenin hayvanına erişim: 404](docs/images/guvenlik-baska-hayvan-404.png)

![Yetkisiz rolle yönetim sayfasına erişim](docs/images/guvenlik-yetkisiz-erisim.png)

**Diğer önlemler.**

- Tüm formlarda `ValidateAntiForgeryToken` (CSRF koruması).
- Controller'larda `Bind` ve `TryUpdateModelAsync` ile yalnızca izin verilen alanlar alınır (overposting koruması).
- Fotoğraf yükleme: boyut sınırı (2 MB), uzantı beyaz listesi, dosyanın ilk baytlarıyla imza kontrolü ve rastgele dosya adı.
- Şifreler hash'lenerek saklanır. Giriş denemelerinde hesap kilitleme açıktır.
- Gizli anahtarlar ve parolalar depoya konmaz (bkz. Kurulum).

##  Proje yapısı

```
Controllers/        MVC controller'ları
Controllers/Api/    REST API controller'ları
Services/           İş kuralları (AppointmentService, VaccinationService, JwtSettings)
Mcp/                MCP araçları
Models/             Entity sınıfları
ViewModels/         Form ve sayfa modelleri
Dtos/               API veri aktarım nesneleri
Data/               DbContext ve seed verileri
Migrations/         EF Core migration'ları
Views/              Razor görünümleri
Areas/Identity/     Giriş ve kayıt sayfaları
wwwroot/            CSS, JavaScript, yüklenen dosyalar
```

##  Bilinen sadeleştirmeler

- Sistem **tek klinik** mantığıyla çalışır (ödev buna izin verir). Klinik CRUD vardır, ancak yeni eklenen hizmet ve hekimler ilk kliniğe bağlanır.
- Tarih ve saatler klinik yerel saati olarak saklanır, saat dilimi dönüşümü yapılmaz.
- SQLite `decimal` toplama ve sıralamayı veritabanında yapamadığı için ciro hesabı bellekte yapılır.
- Aşı kayıtlarını Admin ve Veteriner girer, üyeler kendi hayvanlarının aşılarını salt okunur görür.








## Güvenlik Testleri
![İkinci üye başkasının hayvanına erişmeye çalışıyor](docs/images/guvenlık-testi1.png)
![Veteriner Admin sayfasına giremiyor](docs/images/guvenlık2.png)


### MCP Inspector ile test

Test için MCP Inspector kullanılmıştır (`npx @modelcontextprotocol/inspector`).
Bağlantı: Streamable HTTP, `http://localhost:5179/mcp`, `Authorization: Bearer <token>` başlığı.

**Üye hesabıyla araç listesi**

![Üye hesabıyla görünen 5 MCP aracı](docs/images/mcp-arac-listesi.png)

**hizmetleri_listele**: klinikteki hizmetler ve süreleri

![hizmetleri_listele sonucu](docs/images/mcp-hizmetleri-listele.png)

**hayvanlarim_listele**: yalnızca giriş yapan kullanıcının hayvanları

![hayvanlarim_listele sonucu](docs/images/mcp-hayvanlarim-listele.png)

**uygun_saatler**: seçilen hizmet için o gün boş olan hekimler ve saatler

![uygun_saatler sonucu](docs/images/mcp-uygun-saatler.png)

**randevu_olustur**: randevu "Bekliyor" durumunda oluşturulur

![Başarılı randevu oluşturma](docs/images/mcp-randevu-olustur-basarili.png)

**randevu_olustur (çakışma)**: aynı saat tekrar istenince çakışmanın nedeni açıklanır

![Çakışma mesajı](docs/images/mcp-randevu-cakisma.png)

## Front-End

Arayüz ASP.NET Core MVC (Razor) sayfaları üzerine kurulmuştur. Kullanılan teknolojiler:

| Teknoloji | Nerede kullanıldı |
|---|---|
| **Bootstrap 5** | Izgara düzeni (grid), gezinme çubuğu (navbar), form, tablo, kart, rozet, uyarı ve **modal** bileşenleri. Tema renkleri `site.css` içinde Bootstrap değişkenlerine bağlanmıştır |
| **HTML5** | Anlamsal etiketler (`header`, `main`, `footer`, `section`, `aside`), `type="date"`, `type="time"`, `type="search"`, `required`, `maxlength`, `accept` ile tarayıcı tarafı kısıtlar |
| **CSS3** | CSS değişkenleri (`:root`), Flexbox ve CSS Grid, `clamp()` ile akışkan yazı boyutu, mobil uyumlu (responsive) düzen, `prefers-reduced-motion` desteği |
| **JavaScript** | `Date` ile tarih sınırları, DOM işlemleri, olay yönetimi |
| **jQuery** | AJAX (`$.getJSON`), DOM işlemleri, olay yönetimi, animasyon (`fadeOut`) ve **jQuery Validation** (istemci tarafı form doğrulaması) |

### jQuery kullanılan yerler

- **Randevu alma sayfası** (`Views/Appointments/Create.cshtml`): Hizmet seçilince `$.getJSON` ile REST API'den (`/api/veterinarians?serviceId=`) hekimler, hekim ve tarih seçilince boş saatler (`/api/veterinarians/{id}/slots`) sayfa yenilenmeden getirilir. Saat düğmeleri dinamik oluşturulur, seçim özeti gösterilir.
- **Genel davranışlar** (`wwwroot/js/site.js`):
  - Başarı mesajları 5 saniye sonra `fadeOut` ile kaybolur.
  - 6 satırdan uzun tablolara canlı arama kutusu eklenir (Türkçe karakter duyarlı).
  - `maxlength` sınırı olan metin alanlarına karakter sayacı eklenir (ör. muayene notu).
  - Silme ve iptal işlemlerinde Bootstrap modal ile onay istenir (`data-confirm`).
- **Form doğrulaması:** `jquery-validation` ve `jquery-validation-unobtrusive` ile alanlar sunucuya gitmeden doğrulanır. Aynı kurallar sunucuda da (`ModelState`) tekrar kontrol edilir.

### Responsive tasarım

Site masaüstü ve mobil ekranlarda çalışır. Dar ekranda menü bir düğmenin arkasına katlanır, ana sayfadaki iki sütun alt alta geçer.