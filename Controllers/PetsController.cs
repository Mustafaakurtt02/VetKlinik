using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Sadece giriş yapmış "Uye" rolündekiler kendi hayvanlarını yönetebilir
[Authorize(Roles = SeedData.Roles.Uye)]
public class PetsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IWebHostEnvironment _env;

    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxPhotoBytes = 2 * 1024 * 1024; // 2 MB

    public PetsController(ApplicationDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    // Giriş yapmış kullanıcının id'si
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // GÜVENLİK: Hayvan SADECE sahibine aitse getirilir.
    // Başkasının hayvanının id'si yazılsa bile null döner -> 404.
    private Task<Pet?> GetOwnedPetAsync(int id) =>
        _db.Pets.FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == UserId);

    // ---------- Liste ----------
    public async Task<IActionResult> Index()
    {
        var pets = await _db.Pets
            .Where(p => p.OwnerId == UserId)
            .OrderBy(p => p.Name)
            .ToListAsync();
        return View(pets);
    }

    // ---------- Detay ----------
    public async Task<IActionResult> Details(int id)
    {
        var pet = await _db.Pets
            .Include(p => p.Vaccinations)
            // Sadece TAMAMLANAN randevular (muayene geçmişi); filtreli Include
            .Include(p => p.Appointments.Where(a => a.Status == AppointmentStatus.Completed))
                .ThenInclude(a => a.VetService)
            .Include(p => p.Appointments.Where(a => a.Status == AppointmentStatus.Completed))
                .ThenInclude(a => a.Veterinarian)
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == UserId);
        if (pet == null) return NotFound();
        return View(pet);
    }

    // ---------- Ekle ----------
    public IActionResult Create()
    {
        return View(new PetFormViewModel { BirthDate = DateOnly.FromDateTime(DateTime.Today) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel vm)
    {
        await ValidateExtrasAsync(vm);
        if (!ModelState.IsValid)
            return View(vm);

        var pet = new Pet
        {
            OwnerId = UserId,   // sahibi formdan değil, oturumdan alınır
            Name = vm.Name.Trim(),
            Species = vm.Species,
            Breed = vm.Breed?.Trim(),
            BirthDate = vm.BirthDate,
            Weight = vm.Weight
        };
        if (vm.Photo != null && vm.Photo.Length > 0)
            pet.PhotoPath = await SavePhotoAsync(vm.Photo);

        _db.Pets.Add(pet);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Hayvan eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Düzenle ----------
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await GetOwnedPetAsync(id);
        if (pet == null) return NotFound();

        ViewData["PetId"] = id;
        return View(new PetFormViewModel
        {
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            Weight = pet.Weight,
            PhotoPath = pet.PhotoPath
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormViewModel vm)
    {
        var pet = await GetOwnedPetAsync(id);
        if (pet == null) return NotFound();

        await ValidateExtrasAsync(vm);
        if (!ModelState.IsValid)
        {
            vm.PhotoPath = pet.PhotoPath;
            ViewData["PetId"] = id;
            return View(vm);
        }

        pet.Name = vm.Name.Trim();
        pet.Species = vm.Species;
        pet.Breed = vm.Breed?.Trim();
        pet.BirthDate = vm.BirthDate;
        pet.Weight = vm.Weight;

        if (vm.Photo != null && vm.Photo.Length > 0)
        {
            DeletePhoto(pet.PhotoPath);                 // eskisini sil
            pet.PhotoPath = await SavePhotoAsync(vm.Photo);
        }

        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Hayvan güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Sil ----------
    public async Task<IActionResult> Delete(int id)
    {
        var pet = await GetOwnedPetAsync(id);
        if (pet == null) return NotFound();
        return View(pet);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var pet = await GetOwnedPetAsync(id);
        if (pet == null) return NotFound();

        if (await _db.Appointments.AnyAsync(a => a.PetId == id))
        {
            TempData["Hata"] = "Bu hayvana ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        DeletePhoto(pet.PhotoPath);
        _db.Pets.Remove(pet);   // aşı kayıtları da birlikte silinir
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Hayvan silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ================= Yardımcılar =================

    // Veri anotasyonlarının yakalayamadığı kontroller
    private async Task ValidateExtrasAsync(PetFormViewModel vm)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (vm.BirthDate > today || vm.BirthDate.Year < 1990)
            ModelState.AddModelError(nameof(vm.BirthDate), "Geçerli bir doğum tarihi giriniz.");

        if (vm.Photo != null && vm.Photo.Length > 0)
        {
            if (vm.Photo.Length > MaxPhotoBytes)
            {
                ModelState.AddModelError(nameof(vm.Photo), "Fotoğraf en fazla 2 MB olabilir.");
                return;
            }

            var ext = Path.GetExtension(vm.Photo.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
            {
                ModelState.AddModelError(nameof(vm.Photo), "Sadece JPG, PNG veya WEBP yüklenebilir.");
                return;
            }

            // Uzantıya güvenmeyip dosyanın ilk baytlarına da bakıyoruz
            if (!await HasValidImageSignatureAsync(vm.Photo, ext))
                ModelState.AddModelError(nameof(vm.Photo), "Dosya geçerli bir resim değil.");
        }
    }

    private static async Task<bool> HasValidImageSignatureAsync(IFormFile file, string ext)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        if (read < header.Length) return false;

        return ext switch
        {
            ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            ".webp" => Encoding.ASCII.GetString(header, 0, 4) == "RIFF"
                       && Encoding.ASCII.GetString(header, 8, 4) == "WEBP",
            _ => false
        };
    }

    // Fotoğrafı rastgele bir adla wwwroot/uploads/pets içine kaydeder
    private async Task<string> SavePhotoAsync(IFormFile photo)
    {
        var folder = Path.Combine(_env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(folder);

        var fileName = Guid.NewGuid().ToString("N") + Path.GetExtension(photo.FileName).ToLowerInvariant();
        await using var stream = System.IO.File.Create(Path.Combine(folder, fileName));
        await photo.CopyToAsync(stream);

        return "/uploads/pets/" + fileName;
    }

    private void DeletePhoto(string? webPath)
    {
        if (string.IsNullOrEmpty(webPath)) return;
        // GetFileName: yol manipülasyonuna (../) karşı
        var file = Path.Combine(_env.WebRootPath, "uploads", "pets", Path.GetFileName(webPath));
        if (System.IO.File.Exists(file))
            System.IO.File.Delete(file);
    }
}
