using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Yönetim paneli: sadece Admin
[Authorize(Roles = SeedData.Roles.Admin)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var now = DateTime.Now;
        var today = now.Date;
        var tomorrow = today.AddDays(1);
        var monthStart = new DateTime(today.Year, today.Month, 1);

        // Bu ayın cirosu: sadece TAMAMLANAN randevular.
        // SQLite decimal toplamayı veritabanında yapamadığı için fiyatları çekip bellekte topluyoruz.
        var monthPrices = await _db.Appointments
            .Where(a => a.Status == AppointmentStatus.Completed
                        && a.StartTime >= monthStart && a.StartTime < monthStart.AddMonths(1))
            .Select(a => a.Price)
            .ToListAsync();

        var vm = new AdminDashboardViewModel
        {
            PendingCount = await _db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending),
            TodayCount = await _db.Appointments.CountAsync(a =>
                a.StartTime >= today && a.StartTime < tomorrow
                && a.Status != AppointmentStatus.Rejected && a.Status != AppointmentStatus.Cancelled),
            MonthRevenue = monthPrices.Sum(),
            MemberCount = (await _userManager.GetUsersInRoleAsync(SeedData.Roles.Uye)).Count,
            PetCount = await _db.Pets.CountAsync(),
            VetCount = await _db.Veterinarians.CountAsync(),
            ServiceCount = await _db.VetServices.CountAsync(),
            ClinicCount = await _db.Clinics.CountAsync(),

            PendingAppointments = await _db.Appointments
                .Include(a => a.Pet).Include(a => a.VetService).Include(a => a.Veterinarian)
                .Where(a => a.Status == AppointmentStatus.Pending)
                .OrderBy(a => a.StartTime)
                .Take(5)
                .ToListAsync(),

            UpcomingAppointments = await _db.Appointments
                .Include(a => a.Pet).Include(a => a.VetService).Include(a => a.Veterinarian)
                .Where(a => a.Status == AppointmentStatus.Approved && a.StartTime >= now)
                .OrderBy(a => a.StartTime)
                .Take(5)
                .ToListAsync()
        };
        return View(vm);
    }
}
