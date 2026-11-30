using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<VetService> VetServices => Set<VetService>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianService> VeterinarianServices => Set<VeterinarianService>();
    public DbSet<VeterinarianAvailability> VeterinarianAvailabilities => Set<VeterinarianAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<Vaccination> Vaccinations => Set<Vaccination>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Identity tablolarını kurar, silme

        // Hekim <-> Hizmet çoka-çok: bileşik anahtar
        builder.Entity<VeterinarianService>()
            .HasKey(vs => new { vs.VeterinarianId, vs.VetServiceId });

        // Hekim - Identity kullanıcısı: bire-bir
        builder.Entity<Veterinarian>()
            .HasOne(v => v.User)
            .WithOne()
            .HasForeignKey<Veterinarian>(v => v.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Randevusu olan hayvan/hekim/hizmet yanlışlıkla silinmesin
        builder.Entity<Appointment>()
            .HasOne(a => a.Pet).WithMany(p => p.Appointments)
            .HasForeignKey(a => a.PetId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.Veterinarian).WithMany(v => v.Appointments)
            .HasForeignKey(a => a.VeterinarianId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.VetService).WithMany()
            .HasForeignKey(a => a.VetServiceId).OnDelete(DeleteBehavior.Restrict);

        // Çakışma sorguları hep "hekim + zaman" ile yapılacak, indeks hızlandırır
        builder.Entity<Appointment>()
            .HasIndex(a => new { a.VeterinarianId, a.StartTime });

        // Para alanları
        builder.Entity<VetService>().Property(s => s.Price).HasPrecision(10, 2);
        builder.Entity<Appointment>().Property(a => a.Price).HasPrecision(10, 2);
        builder.Entity<Pet>().Property(p => p.Weight).HasPrecision(6, 2);
    }
}