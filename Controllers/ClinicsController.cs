using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

[Authorize(Roles = SeedData.Roles.Admin)]
public class ClinicsController : Controller
{
    private readonly ApplicationDbContext _db;

    public ClinicsController(ApplicationDbContext db)
    {
        _db = db;
    }

    // ---------- Liste ----------
    public async Task<IActionResult> Index()
    {
        var clinics = await _db.Clinics
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .OrderBy(c => c.Name)
            .ToListAsync();
        return View(clinics);
    }

    // ---------- Ekle ----------
    public IActionResult Create()
    {
        return View(new Clinic { OpeningTime = new TimeOnly(9, 0), ClosingTime = new TimeOnly(18, 0) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,Address,Phone,OpeningTime,ClosingTime")] Clinic clinic)
    {
        ValidateHours(clinic.OpeningTime, clinic.ClosingTime);
        if (!ModelState.IsValid)
            return View(clinic);

        _db.Clinics.Add(clinic);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Klinik eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Düzenle ----------
    public async Task<IActionResult> Edit(int id)
    {
        var clinic = await _db.Clinics.FindAsync(id);
        if (clinic == null) return NotFound();
        return View(clinic);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, IFormCollection _)
    {
        var clinic = await _db.Clinics.FindAsync(id);
        if (clinic == null) return NotFound();

        // Sadece izin verilen alanlar formdan alınır
        if (await TryUpdateModelAsync(clinic, "",
                c => c.Name, c => c.Address, c => c.Phone, c => c.OpeningTime, c => c.ClosingTime))
        {
            ValidateHours(clinic.OpeningTime, clinic.ClosingTime);
            if (ModelState.IsValid)
            {
                await _db.SaveChangesAsync();

                // Çalışma saatleri daraldıysa dışında kalan hekim müsaitliklerini haber ver
                var availabilities = await _db.VeterinarianAvailabilities
                    .Where(a => a.Veterinarian!.ClinicId == id)
                    .ToListAsync();
                var outside = availabilities.Count(a =>
                    a.StartTime < clinic.OpeningTime || a.EndTime > clinic.ClosingTime);
                if (outside > 0)
                    TempData["Uyari"] = $"{outside} hekim müsaitlik aralığı yeni çalışma saatlerinin dışında kalıyor. " +
                                        "Veterinerler > Müsaitlik sayfasından düzeltebilirsiniz.";

                TempData["Mesaj"] = "Klinik güncellendi.";
                return RedirectToAction(nameof(Index));
            }
        }
        return View(clinic);
    }

    // ---------- Sil ----------
    public async Task<IActionResult> Delete(int id)
    {
        var clinic = await _db.Clinics.FindAsync(id);
        if (clinic == null) return NotFound();
        return View(clinic);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var clinic = await _db.Clinics.FindAsync(id);
        if (clinic == null) return NotFound();

        // Sistem, yeni hizmet ve hekimi ilk klinikle ilişkilendiriyor; en az bir klinik kalmalı
        if (await _db.Clinics.CountAsync() <= 1)
        {
            TempData["Hata"] = "Sistemde en az bir klinik bulunmalıdır, son klinik silinemez.";
            return RedirectToAction(nameof(Index));
        }

        // Hizmeti ya da hekimi olan klinik silinmez
        if (await _db.VetServices.AnyAsync(s => s.ClinicId == id) ||
            await _db.Veterinarians.AnyAsync(v => v.ClinicId == id))
        {
            TempData["Hata"] = "Bu kliniğe bağlı hizmet veya veteriner olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _db.Clinics.Remove(clinic);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Klinik silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Kapanış saati açılıştan sonra olmalı
    private void ValidateHours(TimeOnly opening, TimeOnly closing)
    {
        if (closing <= opening)
            ModelState.AddModelError(nameof(Clinic.ClosingTime), "Kapanış saati açılış saatinden sonra olmalıdır.");
    }
}
