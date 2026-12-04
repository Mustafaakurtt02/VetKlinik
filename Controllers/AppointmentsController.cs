using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Üyenin kendi randevuları. Başkasının randevusu hiçbir şekilde görünmez.
[Authorize(Roles = SeedData.Roles.Uye)]
public class AppointmentsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IAppointmentService _appointments;

    public AppointmentsController(ApplicationDbContext db, IAppointmentService appointments)
    {
        _db = db;
        _appointments = appointments;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // ---------- Liste ----------
    public async Task<IActionResult> Index()
    {
        var list = await _db.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .Include(a => a.VetService)
            .Where(a => a.Pet!.OwnerId == UserId)           // sadece kendi hayvanlarının randevuları
            .OrderByDescending(a => a.StartTime)
            .ToListAsync();
        return View(list);
    }

    // ---------- Detay ----------
    public async Task<IActionResult> Details(int id)
    {
        var a = await _db.Appointments
            .Include(x => x.Pet)
            .Include(x => x.Veterinarian)
            .Include(x => x.VetService)
            .FirstOrDefaultAsync(x => x.Id == id && x.Pet!.OwnerId == UserId);
        if (a == null) return NotFound();
        return View(a);
    }

    // ---------- Randevu al ----------
    public async Task<IActionResult> Create()
    {
        var pets = await _db.Pets.Where(p => p.OwnerId == UserId).OrderBy(p => p.Name).ToListAsync();
        if (!pets.Any())
        {
            TempData["Hata"] = "Randevu almak için önce bir hayvan eklemelisiniz.";
            return RedirectToAction("Create", "Pets");
        }

        var vm = new AppointmentCreateViewModel
        {
            Pets = pets,
            Services = await _db.VetServices.OrderBy(s => s.Name).ToListAsync()
        };
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int petId, int serviceId, int veterinarianId, string? start)
    {
        if (!DateTime.TryParseExact(start, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var startTime))
        {
            TempData["Hata"] = "Lütfen bir saat seçiniz.";
            return RedirectToAction(nameof(Create));
        }

        var result = await _appointments.CreateAsync(UserId, petId, veterinarianId, serviceId, startTime);
        if (!result.Success)
        {
            TempData["Hata"] = result.Error;   // çakışmanın nedeni kullanıcıya gösterilir
            return RedirectToAction(nameof(Create));
        }

        TempData["Mesaj"] = "Randevunuz oluşturuldu ve onay bekliyor.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- İptal ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _appointments.CancelAsync(id, UserId);
        if (result.Success) TempData["Mesaj"] = "Randevu iptal edildi.";
        else TempData["Hata"] = result.Error;
        return RedirectToAction(nameof(Index));
    }

    // ---------- Formun kullandığı JSON uçları ----------
    // Seçilen hizmeti veren (ve müsaitlik girmiş) hekimler
    [HttpGet]
    public async Task<IActionResult> VeterinariansForService(int serviceId)
    {
        var vets = await _db.Veterinarians
            .Where(v => v.VeterinarianServices.Any(vs => vs.VetServiceId == serviceId) && v.Availabilities.Any())
            .OrderBy(v => v.FullName)
            .Select(v => new { id = v.Id, name = v.FullName, specialties = v.Specialties })
            .ToListAsync();
        return Json(vets);
    }

    // Seçilen hekim + hizmet + gün için boş saatler
    [HttpGet]
    public async Task<IActionResult> Slots(int veterinarianId, int serviceId, string date)
    {
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var day))
            return Json(Array.Empty<object>());

        var slots = await _appointments.GetAvailableSlotsAsync(veterinarianId, serviceId, day);
        return Json(slots.Select(s => new
        {
            value = s.ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture),
            label = s.ToString("HH:mm", CultureInfo.InvariantCulture)
        }));
    }
}
