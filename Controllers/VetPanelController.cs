using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Veterinerin kendi paneli: sadece KENDİ randevularını görür
[Authorize(Roles = SeedData.Roles.Veteriner)]
public class VetPanelController : Controller
{
    private readonly ApplicationDbContext _db;

    public VetPanelController(ApplicationDbContext db)
    {
        _db = db;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        // Giriş yapan kullanıcının veteriner kaydı
        var vet = await _db.Veterinarians.FirstOrDefaultAsync(v => v.UserId == UserId);
        if (vet == null)
            return View(new VetDashboardViewModel { NoProfile = true });

        var now = DateTime.Now;
        var today = now.Date;
        var tomorrow = today.AddDays(1);
        var weekEnd = today.AddDays(7);
        var monthStart = new DateTime(today.Year, today.Month, 1);

        // Tüm sorgular bu hekimin randevularıyla sınırlı
        var mine = _db.Appointments.Where(a => a.VeterinarianId == vet.Id);

        var vm = new VetDashboardViewModel
        {
            VeterinarianName = vet.FullName,

            PendingCount = await mine.CountAsync(a => a.Status == AppointmentStatus.Pending),

            TodayCount = await mine.CountAsync(a =>
                a.StartTime >= today && a.StartTime < tomorrow
                && a.Status != AppointmentStatus.Rejected && a.Status != AppointmentStatus.Cancelled),

            WeekApprovedCount = await mine.CountAsync(a =>
                a.Status == AppointmentStatus.Approved && a.StartTime >= now && a.StartTime < weekEnd),

            MonthCompletedCount = await mine.CountAsync(a =>
                a.Status == AppointmentStatus.Completed
                && a.StartTime >= monthStart && a.StartTime < monthStart.AddMonths(1)),

            Today = await mine
                .Include(a => a.Pet).ThenInclude(p => p!.Owner)
                .Include(a => a.VetService)
                .Where(a => a.StartTime >= today && a.StartTime < tomorrow
                            && a.Status != AppointmentStatus.Rejected && a.Status != AppointmentStatus.Cancelled)
                .OrderBy(a => a.StartTime)
                .ToListAsync(),

            Pending = await mine
                .Include(a => a.Pet).ThenInclude(p => p!.Owner)
                .Include(a => a.VetService)
                .Where(a => a.Status == AppointmentStatus.Pending)
                .OrderBy(a => a.StartTime)
                .Take(5)
                .ToListAsync()
        };
        return View(vm);
    }
}
