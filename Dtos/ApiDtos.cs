using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos;

// API'den entity (veritabanı sınıfı) yerine bu sade sınıflar döner.
// Böylece iç yapı (ör. Identity alanları, navigasyonlar) dışarı sızmaz.

public record VeterinarianDto(int Id, string FullName, string Specialties, List<string> Services);

public record SlotDto(string Start, string Label);

public record AvailableSlotsDto(int VeterinarianId, string VeterinarianName, List<SlotDto> Slots);

public record VaccinationDto(int Id, string VaccineName, DateOnly DateGiven, DateOnly? NextDoseDate, string Status);

public record PetVaccinationHistoryDto(
    int PetId,
    string PetName,
    List<VaccinationDto> History,
    List<VaccinationDto> Upcoming,
    List<VaccinationDto> Overdue);

public record AppointmentDto(
    int Id,
    string PetName,
    string ServiceName,
    string VeterinarianName,
    DateTime StartTime,
    DateTime EndTime,
    int DurationMinutes,
    decimal Price,
    string Status,
    string? RejectionReason,
    string? ExaminationNote);

public record ServiceReportRowDto(
    int ServiceId,
    string ServiceName,
    int AppointmentCount,
    int CompletedCount,
    decimal Revenue);

public record ServiceReportDto(
    DateOnly? From,
    DateOnly? To,
    int TotalAppointments,
    decimal TotalRevenue,
    List<ServiceReportRowDto> Rows);

// POST /api/appointments gövdesi. [ApiController] geçersizse otomatik 400 döner.
public class CreateAppointmentRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "PetId geçerli olmalıdır.")]
    public int PetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "ServiceId geçerli olmalıdır.")]
    public int ServiceId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "VeterinarianId geçerli olmalıdır.")]
    public int VeterinarianId { get; set; }

    // Örn: "2026-12-07T09:00:00" (saat dilimi eki olmadan, klinik yerel saati)
    [Required]
    public DateTime StartTime { get; set; }
}
