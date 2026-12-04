using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/appointments")]
[Authorize]
public class AppointmentsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IAppointmentService _appointments;

    public AppointmentsApiController(ApplicationDbContext db, IAppointmentService appointments)
    {
        _db = db;
        _appointments = appointments;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Kullanıcının rolüne göre görebileceği randevular:
    // Admin: hepsi, Veteriner: kendi hastaları, Üye: kendi hayvanlarınınki
    private IQueryable<Appointment> ScopedQuery()
    {
        var q = _db.Appointments
            .Include(a => a.Pet)
            .Include(a => a.VetService)
            .Include(a => a.Veterinarian)
            .AsQueryable();

        if (User.IsInRole(SeedData.Roles.Admin)) return q;
        if (User.IsInRole(SeedData.Roles.Veteriner)) return q.Where(a => a.Veterinarian!.UserId == UserId);
        return q.Where(a => a.Pet!.OwnerId == UserId);
    }

    // GET /api/appointments?status=Pending&from=2026-12-01&to=2026-12-31
    [HttpGet]
    public async Task<ActionResult<List<AppointmentDto>>> GetAll(
        [FromQuery] AppointmentStatus? status,
        [FromQuery(Name = "from")] DateOnly? startDate,
        [FromQuery(Name = "to")] DateOnly? endDate)
    {
        if (startDate.HasValue && endDate.HasValue && startDate > endDate)
            return Problem(statusCode: 400, title: "Geçersiz istek", detail: "'from' tarihi 'to' tarihinden sonra olamaz.");

        var q = ScopedQuery();

        if (status.HasValue)
            q = q.Where(a => a.Status == status.Value);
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

        var list = await q.OrderBy(a => a.StartTime).ToListAsync();
        return Ok(list.Select(ToDto).ToList());
    }

    // GET /api/appointments/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>> GetById(int id)
    {
        var a = await ScopedQuery().FirstOrDefaultAsync(x => x.Id == id);
        if (a == null)
            return Problem(statusCode: 404, title: "Randevu bulunamadı.");
        return Ok(ToDto(a));
    }

    // POST /api/appointments   (yalnızca Üye)
    [HttpPost]
    [Authorize(Roles = SeedData.Roles.Uye)]
    public async Task<ActionResult<AppointmentDto>> Create([FromBody] CreateAppointmentRequest request)
    {
        // Hayvan bu kullanıcıya ait değilse 404
        if (!await _db.Pets.AnyAsync(p => p.Id == request.PetId && p.OwnerId == UserId))
            return Problem(statusCode: 404, title: "Hayvan bulunamadı.");

        var start = DateTime.SpecifyKind(request.StartTime, DateTimeKind.Unspecified);
        var result = await _appointments.CreateAsync(UserId, request.PetId, request.VeterinarianId, request.ServiceId, start);

        // Çakışma vb. durumlarda nedenini 400 ile açıklar
        if (!result.Success)
            return Problem(statusCode: 400, title: "Randevu oluşturulamadı.", detail: result.Error);

        var created = await ScopedQuery().FirstAsync(a => a.Id == result.Appointment!.Id);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ToDto(created));   // 201
    }

    private static AppointmentDto ToDto(Appointment a) => new(
        a.Id,
        a.Pet!.Name,
        a.VetService!.Name,
        a.Veterinarian!.FullName,
        a.StartTime,
        a.EndTime,
        a.DurationMinutes,
        a.Price,
        a.Status.ToString(),
        a.RejectionReason,
        a.ExaminationNote);
}
