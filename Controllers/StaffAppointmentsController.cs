using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Admin: tüm randevular. Veteriner: sadece KENDİ randevuları.
[Authorize(Roles = $"{SeedData.Roles.Admin},{SeedData.Roles.Veteriner}")]
public class StaffAppointmentsController : Controller
{
    private const int MaxReasonLength = 250;
    private const int MaxNoteLength = 2000;

    private readonly ApplicationDbContext _db;
    private readonly IAppointmentService _appointments;

    public StaffAppointmentsController(ApplicationDbContext db, IAppointmentService appointments)
    {
        _db = db;
        _appointments = appointments;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAdmin => User.IsInRole(SeedData.Roles.Admin);

    // Servise verilen kısıt: veterinerse kendi kullanıcı id'si, adminse null (kısıtsız)
    private string? Restrict => IsAdmin ? null : UserId;

    // Ortak sorgu: veteriner için SADECE kendi randevularına daraltılır
    private IQueryable<Appointment> BaseQuery()
    {
        var q = _db.Appointments
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.VetService)
            .AsQueryable();

        if (!IsAdmin)
            q = q.Where(a => a.Veterinarian!.UserId == UserId);

        return q;
    }

    // ---------- Liste (duruma göre filtre) ----------
    public async Task<IActionResult> Index(string? status)
    {
        var all = BaseQuery();
        ViewData["PendingCount"] = await all.CountAsync(a => a.Status == AppointmentStatus.Pending);
        ViewData["Status"] = status ?? "";

        var filtered = status switch
        {
            "pending" => all.Where(a => a.Status == AppointmentStatus.Pending),
            "approved" => all.Where(a => a.Status == AppointmentStatus.Approved),
            "completed" => all.Where(a => a.Status == AppointmentStatus.Completed),
            "closed" => all.Where(a => a.Status == AppointmentStatus.Rejected || a.Status == AppointmentStatus.Cancelled),
            _ => all
        };

        var list = await filtered.OrderByDescending(a => a.StartTime).ToListAsync();
        return View(list);
    }

    // ---------- Detay ----------
    public async Task<IActionResult> Details(int id)
    {
        var a = await BaseQuery().FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return NotFound();   // veteriner başkasının randevusunu açamaz

        var history = await _db.Appointments
            .Include(h => h.VetService)
            .Include(h => h.Veterinarian)
            .Where(h => h.PetId == a.PetId && h.Id != id && h.Status == AppointmentStatus.Completed)
            .OrderByDescending(h => h.StartTime)
            .ToListAsync();

        return View(new StaffAppointmentDetailsViewModel { Appointment = a, History = history });
    }

    // ---------- Onayla ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await _appointments.ApproveAsync(id, Restrict);
        return Done(result, "Randevu onaylandı.", id);
    }

    // ---------- Reddet ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? reason)
    {
        if (reason != null && reason.Length > MaxReasonLength)
        {
            TempData["Hata"] = $"Ret nedeni en fazla {MaxReasonLength} karakter olabilir.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var result = await _appointments.RejectAsync(id, reason, Restrict);
        return Done(result, "Randevu reddedildi.", id);
    }

    // ---------- Tamamla + muayene notu ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, string? note)
    {
        if (note != null && note.Length > MaxNoteLength)
        {
            TempData["Hata"] = $"Muayene notu en fazla {MaxNoteLength} karakter olabilir.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var result = await _appointments.CompleteAsync(id, note, Restrict);
        return Done(result, "Randevu tamamlandı.", id);
    }

    // ---------- Muayene notunu düzenle ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateNote(int id, string? note)
    {
        if (note != null && note.Length > MaxNoteLength)
        {
            TempData["Hata"] = $"Muayene notu en fazla {MaxNoteLength} karakter olabilir.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var result = await _appointments.UpdateNoteAsync(id, note, Restrict);
        return Done(result, "Muayene notu güncellendi.", id);
    }

    // ---------- Ertele / hekim değiştir (sadece Admin) ----------
    [Authorize(Roles = SeedData.Roles.Admin)]
    public async Task<IActionResult> Reschedule(int id)
    {
        var a = await BaseQuery().FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return NotFound();

        if (a.Status != AppointmentStatus.Pending && a.Status != AppointmentStatus.Approved)
        {
            TempData["Hata"] = "Yalnızca 'Bekliyor' veya 'Onaylandı' durumundaki randevu ertelenebilir.";
            return RedirectToAction(nameof(Details), new { id });
        }
        return View(a);
    }

    [Authorize(Roles = SeedData.Roles.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reschedule(int id, int veterinarianId, string? start)
    {
        if (!DateTime.TryParseExact(start, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var startTime))
        {
            TempData["Hata"] = "Lütfen bir saat seçiniz.";
            return RedirectToAction(nameof(Reschedule), new { id });
        }

        var result = await _appointments.RescheduleAsync(id, veterinarianId, startTime);
        if (!result.Success)
        {
            TempData["Hata"] = result.Error;   // çakışmanın nedeni gösterilir
            return RedirectToAction(nameof(Reschedule), new { id });
        }

        TempData["Mesaj"] = "Randevu güncellendi. Hekim onayı yeniden gerekiyor (Bekliyor).";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- Sil (sadece Admin) ----------
    // Sınıfta Admin+Veteriner şartı var, burada Admin şartı da eklenince ikisi birden aranır
    [Authorize(Roles = SeedData.Roles.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var a = await _db.Appointments.FindAsync(id);
        if (a == null) return NotFound();

        _db.Appointments.Remove(a);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Done(AppointmentResult result, string successMessage, int id)
    {
        if (result.Success) TempData["Mesaj"] = successMessage;
        else TempData["Hata"] = result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }
}
