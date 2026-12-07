using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class AdminDashboardViewModel
{
    public int PendingCount { get; set; }
    public int TodayCount { get; set; }
    public decimal MonthRevenue { get; set; }
    public int MemberCount { get; set; }
    public int PetCount { get; set; }
    public int VetCount { get; set; }
    public int ServiceCount { get; set; }
    public int ClinicCount { get; set; }

    public List<Appointment> PendingAppointments { get; set; } = new();
    public List<Appointment> UpcomingAppointments { get; set; } = new();
}
