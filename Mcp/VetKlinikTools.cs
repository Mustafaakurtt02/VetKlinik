using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

// ---- Araçların döndürdüğü sade sonuç tipleri ----
public record HizmetBilgisi(int HizmetId, string Ad, int SureDakika, decimal UcretTL, string? Aciklama);
public record HayvanBilgisi(int HayvanId, string Ad, string Tur, string? Irk);
public record HekimSaatleri(int HekimId, string HekimAdi, List<string> Saatler);
public record UygunSaatlerSonucu(bool Basarili, string Mesaj, List<HekimSaatleri> Hekimler);
public record AsiTakvimiSonucu(bool Basarili, string Mesaj, PetVaccinationHistoryDto? Takvim);
public record RandevuOzeti(int RandevuId, string Hayvan, string Hizmet, string Hekim, string Baslangic, string Bitis, int SureDakika, decimal UcretTL, string Durum);
public record RandevuSonucu(bool Basarili, string Mesaj, RandevuOzeti? Randevu);

// Araçlar iş mantığını KENDİ yazmaz: MVC ve REST API'nin kullandığı servisleri çağırır.
[McpServerToolType]
public class VetKlinikTools
{
    private readonly ApplicationDbContext _db;
    private readonly IAppointmentService _appointments;
    private readonly IVaccinationService _vaccinations;

    public VetKlinikTools(ApplicationDbContext db, IAppointmentService appointments, IVaccinationService vaccinations)
    {
        _db = db;
        _appointments = appointments;
        _vaccinations = vaccinations;
    }

    // ---------------- Yardımcı araçlar (giriş yapmış herkes) ----------------

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Klinikteki hizmetleri (hizmetId, ad, süre, ücret) listeler. uygun_saatler ve randevu_olustur için gereken hizmetId buradan alınır.")]
    [Authorize]
    public async Task<List<HizmetBilgisi>> HizmetleriListele()
    {
        return await _db.VetServices
            .OrderBy(s => s.Name)
            .Select(s => new HizmetBilgisi(s.Id, s.Name, s.DurationMinutes, s.Price, s.Description))
            .ToListAsync();
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hizmet için verilen günde boş olan veteriner hekimleri ve randevu saatlerini listeler. Dönen hekimId ve saat değerleri randevu_olustur aracında kullanılır.")]
    [Authorize]
    public async Task<UygunSaatlerSonucu> UygunSaatler(
        [Description("Hizmet numarası (hizmetleri_listele aracından alınır)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örn: 2026-12-07")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return new UygunSaatlerSonucu(false, "Tarih yyyy-MM-dd biçiminde olmalıdır. Örn: 2026-12-07", new());

        var service = await _db.VetServices.FindAsync(hizmetId);
        if (service == null)
            return new UygunSaatlerSonucu(false, $"{hizmetId} numaralı hizmet bulunamadı. Hizmetleri hizmetleri_listele ile görebilirsiniz.", new());

        if (date < DateOnly.FromDateTime(DateTime.Today))
            return new UygunSaatlerSonucu(false, "Geçmiş bir tarih için randevu alınamaz.", new());

        // MVC ve REST API ile AYNI servis metodu
        var available = await _appointments.GetAvailableVeterinariansAsync(hizmetId, date);

        if (available.Count == 0)
            return new UygunSaatlerSonucu(true, $"{date:yyyy-MM-dd} tarihinde '{service.Name}' için uygun hekim/saat yok. Başka bir gün deneyebilirsiniz.", new());

        var hekimler = available
            .Select(a => new HekimSaatleri(
                a.VeterinarianId,
                a.VeterinarianName,
                a.Slots.Select(s => s.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).ToList()))
            .ToList();

        return new UygunSaatlerSonucu(true,
            $"'{service.Name}' ({service.DurationMinutes} dk) için {date:yyyy-MM-dd} tarihinde {hekimler.Count} hekim müsait.", hekimler);
    }

    // ---------------- Hayvan sahibine özel araçlar (yalnızca Uye rolü) ----------------

    [McpServerTool(Name = "hayvanlarim_listele")]
    [Description("Giriş yapan hayvan sahibinin kayıtlı evcil hayvanlarını listeler.")]
    [Authorize(Roles = SeedData.Roles.Uye)]
    public async Task<List<HayvanBilgisi>> HayvanlarimListele(ClaimsPrincipal? user)
    {
        var userId = GetUserId(user);
        return await _db.Pets
            .Where(p => p.OwnerId == userId)          // yalnızca kendi hayvanları
            .OrderBy(p => p.Name)
            .Select(p => new HayvanBilgisi(p.Id, p.Name, p.Species, p.Breed))
            .ToListAsync();
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Kullanıcının evcil hayvanının geçmiş, yaklaşan ve gecikmiş aşılarını döner. Örn: 'Pamuk'un bir sonraki aşısı ne zaman?' sorusu için kullanılır.")]
    [Authorize(Roles = SeedData.Roles.Uye)]
    public async Task<AsiTakvimiSonucu> AsiTakvimi(
        ClaimsPrincipal? user,
        [Description("Evcil hayvanın adı. Örn: Pamuk")] string hayvanAdi)
    {
        var userId = GetUserId(user);

        var (pet, error) = await FindOwnPetAsync(userId, hayvanAdi);
        if (pet == null)
            return new AsiTakvimiSonucu(false, error!, null);

        // REST API ile AYNI servis (sahiplik kontrolü de serviste)
        var schedule = await _vaccinations.GetScheduleAsync(pet.Id, userId, isStaff: false);
        if (schedule == null)
            return new AsiTakvimiSonucu(false, "Hayvan bulunamadı.", null);

        string mesaj;
        if (schedule.Upcoming.Count > 0)
        {
            var next = schedule.Upcoming[0];
            mesaj = $"{pet.Name} için bir sonraki aşı: {next.VaccineName}, {next.NextDoseDate:yyyy-MM-dd}.";
        }
        else if (schedule.Overdue.Count > 0)
        {
            mesaj = $"{pet.Name} için gecikmiş {schedule.Overdue.Count} aşı var, yaklaşan aşı yok.";
        }
        else
        {
            mesaj = $"{pet.Name} için planlanmış bir sonraki aşı bulunmuyor.";
        }

        return new AsiTakvimiSonucu(true, mesaj, schedule);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Kullanıcının hayvanı için 'Bekliyor' durumunda randevu oluşturur. Saat dolu ya da uygun değilse nedenini açıklar. Önce uygun_saatler ile hekimId ve saat öğrenilmelidir.")]
    [Authorize(Roles = SeedData.Roles.Uye)]
    public async Task<RandevuSonucu> RandevuOlustur(
        ClaimsPrincipal? user,
        [Description("Evcil hayvanın adı. Örn: Pamuk")] string hayvanAdi,
        [Description("Hizmet numarası (hizmetleri_listele'den)")] int hizmetId,
        [Description("Veteriner hekim numarası (uygun_saatler'den)")] int hekimId,
        [Description("Başlangıç zamanı, yyyy-MM-dd HH:mm biçiminde. Örn: 2026-12-07 10:00")] string baslangic)
    {
        var userId = GetUserId(user);

        if (!DateTime.TryParse(baslangic?.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            return new RandevuSonucu(false, "Başlangıç zamanı yyyy-MM-dd HH:mm biçiminde olmalıdır. Örn: 2026-12-07 10:00", null);
        var start = DateTime.SpecifyKind(parsed, DateTimeKind.Unspecified);

        var (pet, error) = await FindOwnPetAsync(userId, hayvanAdi);
        if (pet == null)
            return new RandevuSonucu(false, error!, null);

        // MVC ve REST API ile AYNI servis: çakışma, süre ve müsaitlik kuralları burada
        var result = await _appointments.CreateAsync(userId, pet.Id, hekimId, hizmetId, start);
        if (!result.Success)
            return new RandevuSonucu(false, result.Error!, null);   // çakışmanın nedeni açıklanır

        var a = await _db.Appointments
            .Include(x => x.VetService).Include(x => x.Veterinarian)
            .FirstAsync(x => x.Id == result.Appointment!.Id);

        var ozet = new RandevuOzeti(
            a.Id, pet.Name, a.VetService!.Name, a.Veterinarian!.FullName,
            a.StartTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            a.EndTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            a.DurationMinutes, a.Price, "Bekliyor");

        return new RandevuSonucu(true, "Randevu oluşturuldu ve hekim onayını bekliyor (Bekliyor).", ozet);
    }

    // ---------------- Yardımcılar ----------------

    private static string GetUserId(ClaimsPrincipal? user) =>
        user?.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Kullanıcı kimliği bulunamadı.");

    // Hayvanı SADECE bu kullanıcının hayvanları arasında arar
    private async Task<(Pet? Pet, string? Error)> FindOwnPetAsync(string userId, string? hayvanAdi)
    {
        var name = hayvanAdi?.Trim();
        if (string.IsNullOrEmpty(name))
            return (null, "Hayvan adı gereklidir.");

        var pets = await _db.Pets.Where(p => p.OwnerId == userId).ToListAsync();
        var matches = pets.Where(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();

        if (matches.Count == 1) return (matches[0], null);
        if (matches.Count > 1) return (null, $"'{name}' adında birden fazla hayvanınız var.");

        return (null, pets.Count == 0
            ? "Kayıtlı bir hayvanınız yok."
            : $"'{name}' adında bir hayvanınız bulunamadı. Hayvanlarınız: {string.Join(", ", pets.Select(p => p.Name))}.");
    }
}
