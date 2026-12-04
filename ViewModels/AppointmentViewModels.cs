using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class AppointmentCreateViewModel
{
    public List<Pet> Pets { get; set; } = new();
    public List<VetService> Services { get; set; } = new();
}

// Randevu durumunu Türkçe metin ve renkli rozet olarak göstermek için
public static class AppointmentDisplay
{
    public static string StatusText(AppointmentStatus s) => s switch
    {
        AppointmentStatus.Pending => "Bekliyor",
        AppointmentStatus.Approved => "Onaylandı",
        AppointmentStatus.Rejected => "Reddedildi",
        AppointmentStatus.Completed => "Tamamlandı",
        _ => "İptal Edildi"
    };

    public static string StatusBadge(AppointmentStatus s) => s switch
    {
        AppointmentStatus.Pending => "bg-warning text-dark",
        AppointmentStatus.Approved => "bg-success",
        AppointmentStatus.Rejected => "bg-danger",
        AppointmentStatus.Completed => "bg-primary",
        _ => "bg-secondary"
    };
}
