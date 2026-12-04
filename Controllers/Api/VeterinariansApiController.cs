using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/veterinarians")]
[AllowAnonymous]   // Hekim listesi ve müsait saatler herkese açık bilgidir
public class VeterinariansApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IAppointmentService _appointments;

    public VeterinariansApiController(ApplicationDbContext db, IAppointmentService appointments)
    {
        _db = db;
        _appointments = appointments;
    }

    // GET /api/veterinarians            -> tüm hekimler
    // GET /api/veterinarians?serviceId=1 -> sadece o hizmeti verenler
    [HttpGet]
    public async Task<ActionResult<List<VeterinarianDto>>> GetAll([FromQuery] int? serviceId)
    {
        var query = _db.Veterinarians.AsQueryable();

        if (serviceId.HasValue)
            query = query.Where(v => v.VeterinarianServices.Any(vs => vs.VetServiceId == serviceId.Value));

        var list = await query
            .OrderBy(v => v.FullName)
            .Select(v => new VeterinarianDto(
                v.Id,
                v.FullName,
                v.Specialties,
                v.VeterinarianServices.Select(vs => vs.VetService!.Name).ToList()))
            .ToListAsync();

        return Ok(list);
    }

    // GET /api/veterinarians/available?serviceId=1&date=2026-12-07
    // Belirli tarihte, seçilen hizmet için uygun hekimleri ve boş saatlerini getirir
    [HttpGet("available")]
    public async Task<ActionResult<List<AvailableSlotsDto>>> GetAvailable([FromQuery] int serviceId, [FromQuery] DateOnly? date)
    {
        if (date is null)
            return Problem(statusCode: 400, title: "Geçersiz istek", detail: "date parametresi gereklidir (yyyy-MM-dd).");

        if (!await _db.VetServices.AnyAsync(s => s.Id == serviceId))
            return Problem(statusCode: 404, title: "Hizmet bulunamadı.");

        // O günün haftanın gününde müsaitlik girmiş ve bu hizmeti veren hekimler
        var day = date.Value.DayOfWeek;
        var vets = await _db.Veterinarians
            .Where(v => v.VeterinarianServices.Any(vs => vs.VetServiceId == serviceId)
                        && v.Availabilities.Any(a => a.DayOfWeek == day))
            .OrderBy(v => v.FullName)
            .Select(v => new { v.Id, v.FullName })
            .ToListAsync();

        var result = new List<AvailableSlotsDto>();
        foreach (var vet in vets)
        {
            // Çakışma ve süre hesabı servis katmanında (tek yerde)
            var slots = await _appointments.GetAvailableSlotsAsync(vet.Id, serviceId, date.Value);
            if (slots.Count > 0)
                result.Add(new AvailableSlotsDto(vet.Id, vet.FullName, ToSlotDtos(slots)));
        }
        return Ok(result);
    }

    // GET /api/veterinarians/3/slots?serviceId=1&date=2026-12-07  -> tek hekimin boş saatleri
    [HttpGet("{id:int}/slots")]
    public async Task<ActionResult<AvailableSlotsDto>> GetSlots(int id, [FromQuery] int serviceId, [FromQuery] DateOnly? date)
    {
        if (date is null)
            return Problem(statusCode: 400, title: "Geçersiz istek", detail: "date parametresi gereklidir (yyyy-MM-dd).");

        var vet = await _db.Veterinarians.Where(v => v.Id == id).Select(v => new { v.Id, v.FullName }).FirstOrDefaultAsync();
        if (vet == null)
            return Problem(statusCode: 404, title: "Veteriner bulunamadı.");
        if (!await _db.VetServices.AnyAsync(s => s.Id == serviceId))
            return Problem(statusCode: 404, title: "Hizmet bulunamadı.");

        var slots = await _appointments.GetAvailableSlotsAsync(id, serviceId, date.Value);
        return Ok(new AvailableSlotsDto(vet.Id, vet.FullName, ToSlotDtos(slots)));
    }

    private static List<SlotDto> ToSlotDtos(List<DateTime> slots) =>
        slots.Select(s => new SlotDto(
                s.ToString("yyyy-MM-dd'T'HH:mm", System.Globalization.CultureInfo.InvariantCulture),
                s.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture)))
             .ToList();
}
