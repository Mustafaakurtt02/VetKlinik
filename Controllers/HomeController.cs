using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IVaccinationService _vaccinations;

    public HomeController(ApplicationDbContext db, IVaccinationService vaccinations)
    {
        _db = db;
        _vaccinations = vaccinations;
    }

    // Ana sayfa: klinik bilgisi, hizmet fiyatları ve hekimler veritabanından gelir
    public async Task<IActionResult> Index()
    {
        var vm = new HomeViewModel
        {
            Clinic = await _db.Clinics.OrderBy(c => c.Id).FirstOrDefaultAsync(),
            Services = await _db.VetServices.OrderBy(s => s.Name).ToListAsync(),
            Veterinarians = await _db.Veterinarians.OrderBy(v => v.FullName).ToListAsync()
        };
        // Giriş yapmış üye için: yaklaşan randevular ve aşılar
        if (User.IsInRole(SeedData.Roles.Uye))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var now = DateTime.Now;

            vm.MyUpcomingAppointments = await _db.Appointments
                .Include(a => a.Pet).Include(a => a.VetService).Include(a => a.Veterinarian)
                .Where(a => a.Pet!.OwnerId == userId
                            && a.StartTime >= now
                            && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
                .OrderBy(a => a.StartTime)
                .Take(3)
                .ToListAsync();

            var petIds = await _db.Pets.Where(p => p.OwnerId == userId).Select(p => p.Id).ToListAsync();
            vm.HasPets = petIds.Count > 0;

            // REST API ile aynı servis: aşı takvimi hesabı tek yerde
            var horizon = DateOnly.FromDateTime(now).AddDays(60);
            var items = new List<UpcomingVaccineItem>();
            foreach (var petId in petIds)
            {
                var schedule = await _vaccinations.GetScheduleAsync(petId, userId, isStaff: false);
                if (schedule == null) continue;

                var relevant = schedule.Overdue.Concat(
                    schedule.Upcoming.Where(u => u.NextDoseDate.HasValue && u.NextDoseDate.Value <= horizon));
                foreach (var v in relevant)
                    items.Add(new UpcomingVaccineItem(schedule.PetName, v.VaccineName, v.NextDoseDate!.Value, v.Status));
            }
            vm.MyUpcomingVaccines = items.OrderBy(i => i.NextDoseDate).Take(5).ToList();
        }

        return View(vm);
    }

    // 404, 403 vb. durum kodlarının Türkçe sayfası.
    // Program.cs içindeki UseStatusCodePagesWithReExecute buraya yönlendirir (orijinal durum kodu korunur).
    public IActionResult HttpStatus(int code)
    {
        return View(code);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
