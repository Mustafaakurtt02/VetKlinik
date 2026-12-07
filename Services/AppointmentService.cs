using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Services;

// Servislerin sonucunu (başarılı mı, değilse nedeni) taşıyan küçük sınıf
public class AppointmentResult
{
    public bool Success { get; private set; }
    public string? Error { get; private set; }
    public Appointment? Appointment { get; private set; }

    public static AppointmentResult Ok(Appointment a) => new() { Success = true, Appointment = a };
    public static AppointmentResult Fail(string error) => new() { Success = false, Error = error };
}

// Bir hekimin belirli gün için boş saatleri
public record VeterinarianSlots(int VeterinarianId, string VeterinarianName, List<DateTime> Slots);

// Randevu iş mantığı TEK yerde. MVC, REST API ve MCP sunucusu hep bunu kullanacak.
public interface IAppointmentService
{
    Task<List<DateTime>> GetAvailableSlotsAsync(int veterinarianId, int serviceId, DateOnly date, int? excludeAppointmentId = null);
    Task<List<VeterinarianSlots>> GetAvailableVeterinariansAsync(int serviceId, DateOnly date);
    Task<string?> ValidateSlotAsync(int petId, int veterinarianId, int serviceId, DateTime start, int? excludeAppointmentId = null);
    Task<AppointmentResult> CreateAsync(string ownerId, int petId, int veterinarianId, int serviceId, DateTime start);
    Task<AppointmentResult> CancelAsync(int appointmentId, string ownerId);
    Task<AppointmentResult> RescheduleAsync(int appointmentId, int veterinarianId, DateTime start);

    // restrictToVeterinarianUserId doluysa sadece o hekimin kendi randevusu üzerinde işlem yapılabilir (Admin için null)
    Task<AppointmentResult> ApproveAsync(int appointmentId, string? restrictToVeterinarianUserId = null);
    Task<AppointmentResult> RejectAsync(int appointmentId, string? reason, string? restrictToVeterinarianUserId = null);
    Task<AppointmentResult> CompleteAsync(int appointmentId, string? note, string? restrictToVeterinarianUserId = null);
    Task<AppointmentResult> UpdateNoteAsync(int appointmentId, string? note, string? restrictToVeterinarianUserId = null);
}

public class AppointmentService : IAppointmentService
{
    private const int SlotStepMinutes = 15;   // saat seçenekleri 15 dakikalık aralıklarla
    private const int MaxDaysAhead = 60;      // en fazla 60 gün sonrasına randevu

    // Aynı anda iki kişi aynı saati almasın diye oluşturma işlemini sıraya sokar
    private static readonly SemaphoreSlim CreateLock = new(1, 1);

    private readonly ApplicationDbContext _db;

    public AppointmentService(ApplicationDbContext db)
    {
        _db = db;
    }

    // ---------- Müsait saatler ----------
    public async Task<List<DateTime>> GetAvailableSlotsAsync(int veterinarianId, int serviceId, DateOnly date, int? excludeAppointmentId = null)
    {
        var result = new List<DateTime>();

        var service = await _db.VetServices.FindAsync(serviceId);
        var vet = await _db.Veterinarians
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);

        if (service == null || vet == null) return result;
        if (!vet.VeterinarianServices.Any(vs => vs.VetServiceId == serviceId)) return result;

        var excludeId = excludeAppointmentId ?? 0;   // ertelenen randevunun kendisi çakışma sayılmaz
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        // O gün hekimin dolu olan (iptal/red olmayan) randevuları
        var booked = await _db.Appointments
            .Where(a => a.VeterinarianId == veterinarianId
                        && a.Status != AppointmentStatus.Rejected
                        && a.Status != AppointmentStatus.Cancelled
                        && a.StartTime < dayEnd && a.EndTime > dayStart
                        && a.Id != excludeId)
            .Select(a => new { a.StartTime, a.EndTime })
            .ToListAsync();

        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        var now = DateTime.Now;

        foreach (var window in vet.Availabilities
                     .Where(a => a.DayOfWeek == date.DayOfWeek)
                     .OrderBy(a => a.StartTime))
        {
            var t = dayStart + window.StartTime.ToTimeSpan();
            var limit = dayStart + window.EndTime.ToTimeSpan();

            // Hizmet süresi müsaitlik aralığına sığdığı sürece saat üret
            while (t + duration <= limit)
            {
                var end = t + duration;
                bool free = !booked.Any(b => b.StartTime < end && b.EndTime > t);
                if (t > now && free)
                    result.Add(t);
                t = t.AddMinutes(SlotStepMinutes);
            }
        }
        return result;
    }

    // ---------- Belirli gün + hizmet için uygun hekimler ve boş saatleri ----------
    public async Task<List<VeterinarianSlots>> GetAvailableVeterinariansAsync(int serviceId, DateOnly date)
    {
        var day = date.DayOfWeek;

        // Bu hizmeti veren ve o gün müsaitlik girmiş hekimler
        var vets = await _db.Veterinarians
            .Where(v => v.VeterinarianServices.Any(vs => vs.VetServiceId == serviceId)
                        && v.Availabilities.Any(a => a.DayOfWeek == day))
            .OrderBy(v => v.FullName)
            .Select(v => new { v.Id, v.FullName })
            .ToListAsync();

        var result = new List<VeterinarianSlots>();
        foreach (var vet in vets)
        {
            var slots = await GetAvailableSlotsAsync(vet.Id, serviceId, date);
            if (slots.Count > 0)
                result.Add(new VeterinarianSlots(vet.Id, vet.FullName, slots));
        }
        return result;
    }

    // ---------- Doğrulama: null dönerse uygun, metin dönerse nedeni ----------
    public async Task<string?> ValidateSlotAsync(int petId, int veterinarianId, int serviceId, DateTime start, int? excludeAppointmentId = null)
    {
        var service = await _db.VetServices.FindAsync(serviceId);
        if (service == null) return "Hizmet bulunamadı.";
        var excludeId = excludeAppointmentId ?? 0;   // ertelenen randevunun kendisi çakışma sayılmaz

        var vet = await _db.Veterinarians
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);
        if (vet == null) return "Veteriner bulunamadı.";

        if (vet.ClinicId != service.ClinicId || !vet.VeterinarianServices.Any(vs => vs.VetServiceId == serviceId))
            return $"{vet.FullName} bu hizmeti vermiyor.";

        var end = start.AddMinutes(service.DurationMinutes);
        var now = DateTime.Now;

        if (start <= now)
            return "Geçmiş bir zamana randevu alınamaz.";
        if (start > now.AddDays(MaxDaysAhead))
            return $"En fazla {MaxDaysAhead} gün sonrasına randevu alınabilir.";
        if (start.Date != end.Date)
            return "Randevu gün sınırını aşıyor; daha erken bir saat seçiniz.";

        // Hekimin o günkü müsaitlik aralığı, hizmet süresini de içine almalı
        var startTime = TimeOnly.FromDateTime(start);
        var endTime = TimeOnly.FromDateTime(end);
        var dayWindows = vet.Availabilities.Where(a => a.DayOfWeek == start.DayOfWeek).OrderBy(a => a.StartTime).ToList();

        if (!dayWindows.Any())
            return $"{vet.FullName} {DayNames.Tr(start.DayOfWeek)} günü çalışmıyor.";

        if (!dayWindows.Any(a => startTime >= a.StartTime && endTime <= a.EndTime))
        {
            var windows = string.Join(", ", dayWindows.Select(a => $"{a.StartTime.ToString("HH:mm")}-{a.EndTime.ToString("HH:mm")}"));
            return $"{service.Name} {service.DurationMinutes} dakika sürüyor ve seçilen saat {vet.FullName} hekimin müsaitlik aralığına sığmıyor. Müsait aralıklar: {windows}.";
        }

        // ÇAKIŞMA KONTROLÜ: yeni.Başlangıç < mevcut.Bitiş  VE  yeni.Bitiş > mevcut.Başlangıç
        var vetConflict = await _db.Appointments
            .Where(a => a.VeterinarianId == veterinarianId
                        && a.Status != AppointmentStatus.Rejected
                        && a.Status != AppointmentStatus.Cancelled
                        && a.StartTime < end && a.EndTime > start && a.Id != excludeId)
            .OrderBy(a => a.StartTime)
            .FirstOrDefaultAsync();
        if (vetConflict != null)
            return $"{vet.FullName} {vetConflict.StartTime:HH:mm}-{vetConflict.EndTime:HH:mm} arasında dolu. Hizmet süresi ({service.DurationMinutes} dk) dahil edildiğinde seçtiğiniz saat çakışıyor.";

        // Aynı hayvan aynı saatte iki yerde olamaz
        var petConflict = await _db.Appointments
            .Where(a => a.PetId == petId
                        && a.Status != AppointmentStatus.Rejected
                        && a.Status != AppointmentStatus.Cancelled
                        && a.StartTime < end && a.EndTime > start && a.Id != excludeId)
            .FirstOrDefaultAsync();
        if (petConflict != null)
            return $"Bu hayvanın {petConflict.StartTime:HH:mm}-{petConflict.EndTime:HH:mm} arasında başka bir randevusu var.";

        return null;
    }

    // ---------- Randevu oluştur ("Bekliyor" durumunda) ----------
    public async Task<AppointmentResult> CreateAsync(string ownerId, int petId, int veterinarianId, int serviceId, DateTime start)
    {
        await CreateLock.WaitAsync();
        try
        {
            // Hayvan gerçekten bu kullanıcıya mı ait?
            var pet = await _db.Pets.FirstOrDefaultAsync(p => p.Id == petId && p.OwnerId == ownerId);
            if (pet == null)
                return AppointmentResult.Fail("Hayvan bulunamadı.");

            var error = await ValidateSlotAsync(petId, veterinarianId, serviceId, start);
            if (error != null)
                return AppointmentResult.Fail(error);

            var service = await _db.VetServices.FirstAsync(s => s.Id == serviceId);

            var appointment = new Appointment
            {
                PetId = petId,
                VeterinarianId = veterinarianId,
                VetServiceId = serviceId,
                StartTime = start,
                EndTime = start.AddMinutes(service.DurationMinutes),
                DurationMinutes = service.DurationMinutes,   // o anki süre ve ücret saklanır
                Price = service.Price,
                Status = AppointmentStatus.Pending
            };
            _db.Appointments.Add(appointment);
            await _db.SaveChangesAsync();

            return AppointmentResult.Ok(appointment);
        }
        finally
        {
            CreateLock.Release();
        }
    }

    // ---------- Admin: randevuyu ertele / hekim değiştir ----------
    public async Task<AppointmentResult> RescheduleAsync(int appointmentId, int veterinarianId, DateTime start)
    {
        await CreateLock.WaitAsync();
        try
        {
            var a = await _db.Appointments.Include(x => x.VetService).FirstOrDefaultAsync(x => x.Id == appointmentId);
            if (a == null)
                return AppointmentResult.Fail("Randevu bulunamadı.");

            if (a.Status != AppointmentStatus.Pending && a.Status != AppointmentStatus.Approved)
                return AppointmentResult.Fail("Yalnızca 'Bekliyor' veya 'Onaylandı' durumundaki randevu ertelenebilir.");

            // Aynı kurallar (müsaitlik, süre, çakışma); randevunun kendisi hariç tutulur
            var error = await ValidateSlotAsync(a.PetId, veterinarianId, a.VetServiceId, start, a.Id);
            if (error != null)
                return AppointmentResult.Fail(error);

            var service = a.VetService!;
            a.VeterinarianId = veterinarianId;
            a.StartTime = start;
            a.EndTime = start.AddMinutes(service.DurationMinutes);
            a.DurationMinutes = service.DurationMinutes;

            // Hekim ya da saat değiştiği için hekim onayı yeniden gerekir
            a.Status = AppointmentStatus.Pending;
            a.RejectionReason = null;

            await _db.SaveChangesAsync();
            return AppointmentResult.Ok(a);
        }
        finally
        {
            CreateLock.Release();
        }
    }

    // ---------- Üyenin iptali ----------
    public async Task<AppointmentResult> CancelAsync(int appointmentId, string ownerId)
    {
        var a = await _db.Appointments.Include(x => x.Pet).FirstOrDefaultAsync(x => x.Id == appointmentId);
        if (a == null || a.Pet!.OwnerId != ownerId)
            return AppointmentResult.Fail("Randevu bulunamadı.");

        if (a.Status != AppointmentStatus.Pending && a.Status != AppointmentStatus.Approved)
            return AppointmentResult.Fail("Bu randevu iptal edilemez.");
        if (a.StartTime <= DateTime.Now)
            return AppointmentResult.Fail("Geçmiş randevu iptal edilemez.");

        a.Status = AppointmentStatus.Cancelled;
        await _db.SaveChangesAsync();
        return AppointmentResult.Ok(a);
    }

    // ---------- Onay / Red / Tamamla ----------
    public async Task<AppointmentResult> ApproveAsync(int appointmentId, string? restrictToVeterinarianUserId = null)
    {
        var a = await LoadForStaffAsync(appointmentId, restrictToVeterinarianUserId);
        if (a == null) return AppointmentResult.Fail("Randevu bulunamadı.");
        if (a.Status != AppointmentStatus.Pending)
            return AppointmentResult.Fail("Yalnızca 'Bekliyor' durumundaki randevu onaylanabilir.");

        a.Status = AppointmentStatus.Approved;
        await _db.SaveChangesAsync();
        return AppointmentResult.Ok(a);
    }

    public async Task<AppointmentResult> RejectAsync(int appointmentId, string? reason, string? restrictToVeterinarianUserId = null)
    {
        var a = await LoadForStaffAsync(appointmentId, restrictToVeterinarianUserId);
        if (a == null) return AppointmentResult.Fail("Randevu bulunamadı.");
        if (a.Status != AppointmentStatus.Pending)
            return AppointmentResult.Fail("Yalnızca 'Bekliyor' durumundaki randevu reddedilebilir.");

        a.Status = AppointmentStatus.Rejected;
        a.RejectionReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        await _db.SaveChangesAsync();
        return AppointmentResult.Ok(a);
    }

    public async Task<AppointmentResult> CompleteAsync(int appointmentId, string? note, string? restrictToVeterinarianUserId = null)
    {
        var a = await LoadForStaffAsync(appointmentId, restrictToVeterinarianUserId);
        if (a == null) return AppointmentResult.Fail("Randevu bulunamadı.");
        if (a.Status != AppointmentStatus.Approved)
            return AppointmentResult.Fail("Yalnızca onaylanmış randevu tamamlanabilir.");

        a.Status = AppointmentStatus.Completed;
        a.ExaminationNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        await _db.SaveChangesAsync();
        return AppointmentResult.Ok(a);
    }

    public async Task<AppointmentResult> UpdateNoteAsync(int appointmentId, string? note, string? restrictToVeterinarianUserId = null)
    {
        var a = await LoadForStaffAsync(appointmentId, restrictToVeterinarianUserId);
        if (a == null) return AppointmentResult.Fail("Randevu bulunamadı.");
        if (a.Status != AppointmentStatus.Completed)
            return AppointmentResult.Fail("Muayene notu yalnızca tamamlanmış randevularda düzenlenebilir.");

        a.ExaminationNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        await _db.SaveChangesAsync();
        return AppointmentResult.Ok(a);
    }

    // Admin (kısıtsız) ya da sadece kendi randevusuna erişebilen veteriner için yükleme
    private async Task<Appointment?> LoadForStaffAsync(int id, string? restrictToVeterinarianUserId)
    {
        var a = await _db.Appointments.Include(x => x.Veterinarian).FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return null;
        if (restrictToVeterinarianUserId != null && a.Veterinarian!.UserId != restrictToVeterinarianUserId)
            return null;
        return a;
    }
}
