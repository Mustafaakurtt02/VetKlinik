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
![### Başka kullanıcının hayvanına erişim
Birinci üyenin hayvanının adresi (`/Pets/Details/1`) ikinci üye hesabıyla açıldığında
sistem 404 döndürür. Her sorguda `OwnerId` kontrolü yapıldığı için başkasının kaydına erişilemez.](docs/images/guvenlık testi1.png)
![![İkinci üye başkasının hayvanına erişmeye çalışıyor](docs/images/guvenlik-baska-hayvan-404.png)

### Rol bazlı erişim
Veteriner hesabıyla `/Services` adresine girildiğinde erişim reddedilir.

![Veteriner Admin sayfasına giremiyor](docs/images/guvenlik-admin-sayfasi-erisim-reddedildi.png)](docs/images/guvenlık2.png)
## Güvenlik Testleri



