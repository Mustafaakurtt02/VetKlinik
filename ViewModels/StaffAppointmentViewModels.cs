using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class StaffAppointmentDetailsViewModel
{
    public Appointment Appointment { get; set; } = null!;

    // Aynı hayvanın daha önce tamamlanmış muayeneleri (hekim geçmişi görsün diye)
    public List<Appointment> History { get; set; } = new();
}
