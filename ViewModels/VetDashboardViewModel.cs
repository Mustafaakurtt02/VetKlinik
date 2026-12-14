using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class VetDashboardViewModel
{
    // Giriş yapan kullanıcıya bağlı veteriner kaydı yoksa true
    public bool NoProfile { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;

    public int PendingCount { get; set; }
    public int TodayCount { get; set; }
    public int WeekApprovedCount { get; set; }
    public int MonthCompletedCount { get; set; }

    public List<Appointment> Today { get; set; } = new();
    public List<Appointment> Pending { get; set; } = new();
}
