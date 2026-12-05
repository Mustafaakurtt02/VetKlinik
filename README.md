# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** (B201210052)
- **Ad Soyad:** (Mustafa Kurt)
- **Ders Grubu:** (1/A)
- **GitHub:** (https://github.com/Mustafaakurtt02/VetKlinik)

## Proje Tanıtımı

(İlerleyen adımlarda doldurulacak.)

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

