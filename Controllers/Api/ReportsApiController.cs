using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = SeedData.Roles.Admin)]   // Ciro bilgisi sadece Admin'e açık
public class ReportsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public ReportsApiController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET /api/reports/service-summary?from=2026-12-01&to=2026-12-31
    // AppointmentCount: iptal ve reddedilenler hariç tüm randevular
    // Revenue: sadece TAMAMLANAN randevuların ücret toplamı (ciro)
    [HttpGet("service-summary")]
    public async Task<ActionResult<ServiceReportDto>> GetServiceSummary(
        [FromQuery(Name = "from")] DateOnly? startDate,
        [FromQuery(Name = "to")] DateOnly? endDate)
    {
        if (startDate.HasValue && endDate.HasValue && startDate > endDate)
            return Problem(statusCode: 400, title: "Geçersiz istek", detail: "'from' tarihi 'to' tarihinden sonra olamaz.");

        var q = _db.Appointments
            .Where(a => a.Status != AppointmentStatus.Rejected && a.Status != AppointmentStatus.Cancelled);

        if (startDate.HasValue)
        {
            var s = startDate.Value.ToDateTime(TimeOnly.MinValue);
            q = q.Where(a => a.StartTime >= s);
        }
        if (endDate.HasValue)
        {
            var e = endDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            q = q.Where(a => a.StartTime < e);
        }

        // SQLite, decimal alanlarda SUM/ORDER BY'ı veritabanında yapamaz.
        // Bu yüzden sadece gereken sütunları çekip toplamı bellekte (LINQ to Objects) hesaplıyoruz.
        var rows = await q
            .Select(a => new { a.VetServiceId, a.Price, a.Status })
            .ToListAsync();

        var services = await _db.VetServices
            .Select(s => new { s.Id, s.Name })
            .ToListAsync();

        var report = services
            .Select(s =>
            {
                var mine = rows.Where(r => r.VetServiceId == s.Id).ToList();
                var completed = mine.Where(r => r.Status == AppointmentStatus.Completed).ToList();
                return new ServiceReportRowDto(s.Id, s.Name, mine.Count, completed.Count, completed.Sum(r => r.Price));
            })
            .OrderByDescending(r => r.Revenue)
            .ThenByDescending(r => r.AppointmentCount)
            .ToList();

        return Ok(new ServiceReportDto(
            startDate,
            endDate,
            report.Sum(r => r.AppointmentCount),
            report.Sum(r => r.Revenue),
            report));
    }
}
