// Bu dosya sadece okumayı kolaylaştırmak için tek parça halinde.
// Projede her sınıfı Models/ klasöründe ayrı bir .cs dosyasına koyman daha doğru olur.

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

// ---------- Identity kullanıcısı (Admin / Veteriner / Üye hepsi buradan) ----------
public class ApplicationUser : IdentityUser
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    // Üye (hayvan sahibi) ise sahip olduğu hayvanlar
    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
}

// ---------- Klinik ----------
public class Clinic
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Address { get; set; }

    [Phone]
    public string? Phone { get; set; }

    // Çalışma saatleri
    public TimeOnly OpeningTime { get; set; } = new(9, 0);
    public TimeOnly ClosingTime { get; set; } = new(18, 0);

    public ICollection<VetService> Services { get; set; } = new List<VetService>();
    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
}

// ---------- Hizmet (muayene, aşı, kısırlaştırma, tıraş...) ----------
public class VetService
{
    public int Id { get; set; }

    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    public int DurationMinutes { get; set; }

    [Range(0, 100000, ErrorMessage = "Ücret geçerli değil.")]
    public decimal Price { get; set; }

    // Bu hizmeti verebilen hekimler (çoka-çok)
    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
}

// ---------- Veteriner Hekim ----------
public class Veterinarian
{
    public int Id { get; set; }

    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    // Hekimin giriş yapabilmesi için Identity kullanıcısına bağlanır (rol: Veteriner)
    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    // "Küçük hayvan, Egzotik hayvan, Cerrahi, Dermatoloji" gibi
    [StringLength(200)]
    public string Specialties { get; set; } = string.Empty;

    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
    public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

// Hekim <-> Hizmet çoka-çok ilişki tablosu
public class VeterinarianService
{
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public int VetServiceId { get; set; }
    public VetService? VetService { get; set; }
}

// Hekimin haftalık müsaitlik saatleri (örn. Pazartesi 09:00-12:00)
public class VeterinarianAvailability
{
    public int Id { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}

// ---------- Evcil Hayvan ----------
public class Pet
{
    public int Id { get; set; }

    // Sahibi (Üye). Yetkilendirmede kritik alan: erişimde hep OwnerId kontrol edilecek
    [Required]
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Species { get; set; } = string.Empty;   // Kedi, Köpek...

    [StringLength(50)]
    public string? Breed { get; set; }                    // Irk

    public DateOnly BirthDate { get; set; }

    [Range(0.01, 500, ErrorMessage = "Kilo geçerli değil.")]
    public decimal Weight { get; set; }

    public string? PhotoPath { get; set; }                // Opsiyonel fotoğraf

    public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

// ---------- Aşı Kaydı ----------
public class Vaccination
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    [Required, StringLength(100)]
    public string VaccineName { get; set; } = string.Empty;

    public DateOnly DateGiven { get; set; }

    public DateOnly? NextDoseDate { get; set; }           // Bir sonraki doz (yoksa null)
}

// ---------- Randevu ----------
public enum AppointmentStatus
{
    Pending = 0,      // Bekliyor
    Approved = 1,     // Onaylandı
    Rejected = 2,     // Reddedildi
    Completed = 3,    // Tamamlandı (muayene notu girilebilir)
    Cancelled = 4     // İptal
}

public class Appointment
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public int VetServiceId { get; set; }
    public VetService? VetService { get; set; }

    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }                 // StartTime + hizmet süresi (çakışma hesabı için)

    // Randevu anındaki süre/ücret saklanır; hizmetin fiyatı sonradan değişse bile eski randevu bozulmaz
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    [StringLength(250)]
    public string? RejectionReason { get; set; }

    [StringLength(2000)]
    public string? ExaminationNote { get; set; }          // Hekimin muayene notu

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
