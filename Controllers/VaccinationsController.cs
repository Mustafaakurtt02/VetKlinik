using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Aşı kayıtlarını Admin ve Veteriner yönetir. Üye kendi hayvanının aşılarını
// Hayvanlarım > Detay sayfasından salt okunur görür.
[Authorize(Roles = $"{SeedData.Roles.Admin},{SeedData.Roles.Veteriner}")]
public class VaccinationsController : Controller
{
    private readonly ApplicationDbContext _db;

    public VaccinationsController(ApplicationDbContext db)
    {
        _db = db;
    }

    // ---------- Hayvan listesi (arama ile) ----------
    public async Task<IActionResult> Index(string? q)
    {
        var query = _db.Pets
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(p => p.Name.Contains(q));

        ViewData["Q"] = q;
        var pets = await query.OrderBy(p => p.Name).ToListAsync();
        return View(pets);
    }

    // ---------- Bir hayvanın aşıları ----------
    public async Task<IActionResult> Pet(int id)
    {
        var pet = await _db.Pets
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (pet == null) return NotFound();
        return View(pet);
    }

    // ---------- Ekle ----------
    public async Task<IActionResult> Create(int petId)
    {
        var pet = await _db.Pets.FindAsync(petId);
        if (pet == null) return NotFound();

        ViewData["PetId"] = petId;
        ViewData["PetName"] = pet.Name;
        return View(new VaccinationFormViewModel { DateGiven = DateOnly.FromDateTime(DateTime.Today) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int petId, VaccinationFormViewModel vm)
    {
        var pet = await _db.Pets.FindAsync(petId);
        if (pet == null) return NotFound();

        ValidateDates(vm);
        if (!ModelState.IsValid)
        {
            ViewData["PetId"] = petId;
            ViewData["PetName"] = pet.Name;
            return View(vm);
        }

        _db.Vaccinations.Add(new Vaccination
        {
            PetId = petId,
            VaccineName = vm.VaccineName.Trim(),
            DateGiven = vm.DateGiven,
            NextDoseDate = vm.NextDoseDate
        });
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Pet), new { id = petId });
    }

    // ---------- Düzenle ----------
    public async Task<IActionResult> Edit(int id)
    {
        var v = await _db.Vaccinations.Include(x => x.Pet).FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();

        ViewData["VaccinationId"] = id;
        ViewData["PetId"] = v.PetId;
        ViewData["PetName"] = v.Pet!.Name;
        return View(new VaccinationFormViewModel
        {
            VaccineName = v.VaccineName,
            DateGiven = v.DateGiven,
            NextDoseDate = v.NextDoseDate
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationFormViewModel vm)
    {
        var v = await _db.Vaccinations.Include(x => x.Pet).FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();

        ValidateDates(vm);
        if (!ModelState.IsValid)
        {
            ViewData["VaccinationId"] = id;
            ViewData["PetId"] = v.PetId;
            ViewData["PetName"] = v.Pet!.Name;
            return View(vm);
        }

        v.VaccineName = vm.VaccineName.Trim();
        v.DateGiven = vm.DateGiven;
        v.NextDoseDate = vm.NextDoseDate;
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Pet), new { id = v.PetId });
    }

    // ---------- Sil ----------
    public async Task<IActionResult> Delete(int id)
    {
        var v = await _db.Vaccinations.Include(x => x.Pet).FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();
        return View(v);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var v = await _db.Vaccinations.FindAsync(id);
        if (v == null) return NotFound();

        var petId = v.PetId;
        _db.Vaccinations.Remove(v);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Pet), new { id = petId });
    }

    // Anotasyonların yakalayamadığı tarih kontrolleri
    private void ValidateDates(VaccinationFormViewModel vm)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        if (vm.DateGiven > today || vm.DateGiven.Year < 1990)
            ModelState.AddModelError(nameof(vm.DateGiven), "Geçerli bir aşı tarihi giriniz (gelecek tarih olamaz).");

        if (vm.NextDoseDate.HasValue && vm.NextDoseDate.Value <= vm.DateGiven)
            ModelState.AddModelError(nameof(vm.NextDoseDate), "Sonraki doz tarihi aşı tarihinden sonra olmalıdır.");
    }
}
