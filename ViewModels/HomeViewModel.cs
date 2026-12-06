using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class HomeViewModel
{
    public Clinic? Clinic { get; set; }
    public List<VetService> Services { get; set; } = new();
    public List<Veterinarian> Veterinarians { get; set; } = new();
}
