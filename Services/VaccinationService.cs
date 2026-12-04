using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Aşı takvimi hesabı TEK yerde: REST API ve MCP aracı bunu kullanır.
public interface IVaccinationService
{
    // Hayvan yoksa ya da bu kullanıcı erişemiyorsa null döner
    Task<PetVaccinationHistoryDto?> GetScheduleAsync(int petId, string userId, bool isStaff);
}

public class VaccinationService : IVaccinationService
{
    private const int DueSoonDays = 30;
    private readonly ApplicationDbContext _db;

    public VaccinationService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<PetVaccinationHistoryDto?> GetScheduleAsync(int petId, string userId, bool isStaff)
    {
        // Üye ise sadece kendi hayvanı; personel ise herhangi bir hayvan
        var pet = await _db.Pets
            .Include(p => p.Vaccinations)
            .FirstOrDefaultAsync(p => p.Id == petId && (isStaff || p.OwnerId == userId));
        if (pet == null) return null;

        var today = DateOnly.FromDateTime(DateTime.Today);

        var history = pet.Vaccinations
            .OrderByDescending(v => v.DateGiven)
            .Select(v => ToDto(v, today))
            .ToList();

        var upcoming = pet.Vaccinations
            .Where(v => v.NextDoseDate.HasValue && v.NextDoseDate.Value >= today)
            .OrderBy(v => v.NextDoseDate)
            .Select(v => ToDto(v, today))
            .ToList();

        var overdue = pet.Vaccinations
            .Where(v => v.NextDoseDate.HasValue && v.NextDoseDate.Value < today)
            .OrderBy(v => v.NextDoseDate)
            .Select(v => ToDto(v, today))
            .ToList();

        return new PetVaccinationHistoryDto(pet.Id, pet.Name, history, upcoming, overdue);
    }

    private static VaccinationDto ToDto(Vaccination v, DateOnly today)
    {
        string status;
        if (v.NextDoseDate is null) status = "None";
        else if (v.NextDoseDate.Value < today) status = "Overdue";
        else if (v.NextDoseDate.Value <= today.AddDays(DueSoonDays)) status = "DueSoon";
        else status = "Scheduled";

        return new VaccinationDto(v.Id, v.VaccineName, v.DateGiven, v.NextDoseDate, status);
    }
}
