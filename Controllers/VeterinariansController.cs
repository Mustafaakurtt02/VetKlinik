using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = SeedData.Roles.Admin)]
public class VeterinariansController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinariansController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // Formdaki hizmet onay kutularını hazırlar
    private async Task<List<ServiceCheckbox>> GetServiceCheckboxesAsync(HashSet<int>? selected = null)
    {
        selected ??= new HashSet<int>();
        return await _db.VetServices
            .OrderBy(s => s.Name)
            .Select(s => new ServiceCheckbox { Id = s.Id, Name = s.Name, Selected = selected.Contains(s.Id) })
            .ToListAsync();
    }

    // ---------- Liste ----------
    public async Task<IActionResult> Index()
    {
        var vets = await _db.Veterinarians
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
            .OrderBy(v => v.FullName)
            .ToListAsync();
        return View(vets);
    }

    // ---------- Ekle ----------
    public async Task<IActionResult> Create()
    {
        var vm = new VeterinarianCreateViewModel { Services = await GetServiceCheckboxesAsync() };
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianCreateViewModel vm)
    {
        if (!ModelState.IsValid)
            return View(vm);

        var clinic = await _db.Clinics.FirstAsync();

        // 1) Giriş yapabilmesi için Identity kullanıcısı oluştur
        var user = new ApplicationUser
        {
            UserName = vm.Email,
            Email = vm.Email,
            EmailConfirmed = true,
            FullName = vm.FullName.Trim()
        };
        var result = await _userManager.CreateAsync(user, vm.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);
            return View(vm);
        }
        await _userManager.AddToRoleAsync(user, SeedData.Roles.Veteriner);

        // 2) Veteriner kaydını oluştur ve hizmetleri bağla
        var validIds = await _db.VetServices.Select(s => s.Id).ToListAsync();
        var vet = new Veterinarian
        {
            ClinicId = clinic.Id,
            UserId = user.Id,
            FullName = vm.FullName.Trim(),
            Specialties = vm.Specialties?.Trim() ?? ""
        };
        foreach (var id in vm.Services.Where(s => s.Selected && validIds.Contains(s.Id)).Select(s => s.Id).Distinct())
            vet.VeterinarianServices.Add(new VeterinarianService { VetServiceId = id });

        _db.Veterinarians.Add(vet);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Veteriner eklendi. Şimdi müsaitlik saatlerini girebilirsiniz.";
        return RedirectToAction(nameof(Availability), new { id = vet.Id });
    }

    // ---------- Düzenle ----------
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _db.Veterinarians
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return NotFound();

        var selected = vet.VeterinarianServices.Select(vs => vs.VetServiceId).ToHashSet();
        var vm = new VeterinarianFormViewModel
        {
            FullName = vet.FullName,
            Specialties = vet.Specialties,
            Services = await GetServiceCheckboxesAsync(selected)
        };
        ViewData["VetId"] = id;
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianFormViewModel vm)
    {
        var vet = await _db.Veterinarians
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return NotFound();

        if (!ModelState.IsValid)
        {
            ViewData["VetId"] = id;
            return View(vm);
        }

        vet.FullName = vm.FullName.Trim();
        vet.Specialties = vm.Specialties?.Trim() ?? "";
        if (vet.User != null) vet.User.FullName = vet.FullName;

        // Hizmet listesini senkronize et: seçilmeyenleri sil, yeni seçilenleri ekle
        var validIds = await _db.VetServices.Select(s => s.Id).ToListAsync();
        var selectedIds = vm.Services.Where(s => s.Selected && validIds.Contains(s.Id))
                                     .Select(s => s.Id).ToHashSet();

        var toRemove = vet.VeterinarianServices.Where(vs => !selectedIds.Contains(vs.VetServiceId)).ToList();
        _db.VeterinarianServices.RemoveRange(toRemove);

        var existing = vet.VeterinarianServices.Select(vs => vs.VetServiceId).ToHashSet();
        foreach (var sid in selectedIds.Where(i => !existing.Contains(i)))
            vet.VeterinarianServices.Add(new VeterinarianService { VetServiceId = sid });

        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Veteriner güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Sil ----------
    public async Task<IActionResult> Delete(int id)
    {
        var vet = await _db.Veterinarians.Include(v => v.User).FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return NotFound();
        return View(vet);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vet = await _db.Veterinarians.Include(v => v.User).FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return NotFound();

        if (await _db.Appointments.AnyAsync(a => a.VeterinarianId == id))
        {
            TempData["Hata"] = "Bu veterinerin randevuları olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var user = vet.User;
        _db.Veterinarians.Remove(vet);   // hizmet ve müsaitlik kayıtları da silinir
        await _db.SaveChangesAsync();

        if (user != null)
            await _userManager.DeleteAsync(user);  // giriş hesabını da kaldır

        TempData["Mesaj"] = "Veteriner silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Müsaitlik ----------
    public async Task<IActionResult> Availability(int id)
    {
        var vet = await _db.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return NotFound();

        var vm = new VeterinarianAvailabilityViewModel
        {
            Veterinarian = vet,
            Slots = vet.Availabilities
                .OrderBy(a => ((int)a.DayOfWeek + 6) % 7)   // Pazartesi'den başlat
                .ThenBy(a => a.StartTime)
                .ToList()
        };
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(int id, DayOfWeek dayOfWeek, TimeOnly startTime, TimeOnly endTime)
    {
        var vet = await _db.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["Hata"] = "Saat bilgisi geçersiz.";
        }
        else if (endTime <= startTime)
        {
            TempData["Hata"] = "Bitiş saati başlangıç saatinden sonra olmalıdır.";
        }
        else if (startTime < vet.Clinic!.OpeningTime || endTime > vet.Clinic.ClosingTime)
        {
            TempData["Hata"] = $"Saatler klinik çalışma saatleri içinde olmalıdır ({vet.Clinic.OpeningTime:HH\\:mm}-{vet.Clinic.ClosingTime:HH\\:mm}).";
        }
        else if (vet.Availabilities.Any(a => a.DayOfWeek == dayOfWeek && startTime < a.EndTime && endTime > a.StartTime))
        {
            TempData["Hata"] = "Bu saat aralığı aynı günde mevcut bir aralıkla çakışıyor.";
        }
        else
        {
            _db.VeterinarianAvailabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = id,
                DayOfWeek = dayOfWeek,
                StartTime = startTime,
                EndTime = endTime
            });
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Müsaitlik aralığı eklendi.";
        }

        return RedirectToAction(nameof(Availability), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int id, int slotId)
    {
        // Hem aralık id'si hem hekim id'si eşleşmeli
        var slot = await _db.VeterinarianAvailabilities
            .FirstOrDefaultAsync(a => a.Id == slotId && a.VeterinarianId == id);
        if (slot != null)
        {
            _db.VeterinarianAvailabilities.Remove(slot);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Müsaitlik aralığı silindi.";
        }
        return RedirectToAction(nameof(Availability), new { id });
    }
}
