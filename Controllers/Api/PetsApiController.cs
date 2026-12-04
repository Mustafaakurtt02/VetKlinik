using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/pets")]
[Authorize]
public class PetsApiController : ControllerBase
{
    private readonly IVaccinationService _vaccinations;

    public PetsApiController(IVaccinationService vaccinations)
    {
        _vaccinations = vaccinations;
    }

    // GET /api/pets/1/vaccinations -> aşı geçmişi + yaklaşan + geciken aşılar
    [HttpGet("{id:int}/vaccinations")]
    public async Task<ActionResult<PetVaccinationHistoryDto>> GetVaccinations(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isStaff = User.IsInRole(SeedData.Roles.Admin) || User.IsInRole(SeedData.Roles.Veteriner);

        var schedule = await _vaccinations.GetScheduleAsync(id, userId, isStaff);

        // Hayvan yoksa da, başkasına aitse de 404: kaydın varlığı bile sızdırılmaz
        if (schedule == null)
            return Problem(statusCode: 404, title: "Hayvan bulunamadı.");

        return Ok(schedule);
    }
}
