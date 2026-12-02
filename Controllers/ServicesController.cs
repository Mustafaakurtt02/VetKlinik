using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

// Bu controller'a sadece Admin rolündeki kullanıcılar girebilir
[Authorize(Roles = SeedData.Roles.Admin)]
public class ServicesController : Controller
{
    private readonly ApplicationDbContext _db;

    public ServicesController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET: /Services  -> listeleme
    public async Task<IActionResult> Index()
    {
        var services = await _db.VetServices.OrderBy(s => s.Name).ToListAsync();
        return View(services);
    }

    // GET: /Services/Create -> boş form
    public IActionResult Create()
    {
        return View(new VetService { DurationMinutes = 30 });
    }

    // POST: /Services/Create -> kaydet
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,Description,DurationMinutes,Price")] VetService service)
    {
        if (!ModelState.IsValid)
            return View(service);

        // Tek klinik var; hizmeti ona bağlıyoruz
        var clinic = await _db.Clinics.FirstAsync();
        service.ClinicId = clinic.Id;

        _db.VetServices.Add(service);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Services/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _db.VetServices.FindAsync(id);
        if (service == null) return NotFound();
        return View(service);
    }

    // POST: /Services/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, IFormCollection _)
    {
        var service = await _db.VetServices.FindAsync(id);
        if (service == null) return NotFound();

        // Sadece izin verdiğimiz alanlar formdan alınır
        if (await TryUpdateModelAsync(service, "",
                s => s.Name, s => s.Description, s => s.DurationMinutes, s => s.Price))
        {
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Hizmet güncellendi.";
            return RedirectToAction(nameof(Index));
        }
        return View(service);
    }

    // GET: /Services/Delete/5 -> silme onay sayfası
    public async Task<IActionResult> Delete(int id)
    {
        var service = await _db.VetServices.FindAsync(id);
        if (service == null) return NotFound();
        return View(service);
    }

    // POST: /Services/Delete/5 -> silme işlemi
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var service = await _db.VetServices.FindAsync(id);
        if (service == null) return NotFound();

        // Bu hizmetle alınmış randevu varsa silmeye izin verme
        if (await _db.Appointments.AnyAsync(a => a.VetServiceId == id))
        {
            TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _db.VetServices.Remove(service);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }
}
