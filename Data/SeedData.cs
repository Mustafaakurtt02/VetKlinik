using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public static class SeedData
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Veteriner = "Veteriner";
        public const string Uye = "Uye";
    }

    // !!! ÖDEVDE İSTENEN ADMİN BİLGİLERİNİ BURAYA YAZ !!!
    private const string AdminEmail = "mustafa.kurt17@ogr.sakarya.edu.tr";
    private const string AdminPassword = "b201210052";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        await db.Database.MigrateAsync();   // migration'ları otomatik uygular

        // 1) Roller
        foreach (var role in new[] { Roles.Admin, Roles.Veteriner, Roles.Uye })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // 2) Admin kullanıcısı
        if (await userManager.FindByEmailAsync(AdminEmail) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = AdminEmail,
                Email = AdminEmail,
                EmailConfirmed = true,
                FullName = "Sistem Yöneticisi"
            };
            var result = await userManager.CreateAsync(admin, AdminPassword);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, Roles.Admin);
            else
                throw new Exception("Admin oluşturulamadı: " +
                    string.Join(", ", result.Errors.Select(e => e.Description)));
        }

        // 3) Örnek klinik + hizmetler (yoksa)
        if (!await db.Clinics.AnyAsync())
        {
            var clinic = new Clinic
            {
                Name = "Patili Dostlar Veteriner Kliniği",
                Address = "Sakarya",
                Phone = "0264 000 00 00",
                OpeningTime = new TimeOnly(9, 0),
                ClosingTime = new TimeOnly(18, 0),
                Services =
                {
                    new VetService { Name = "Genel Muayene", DurationMinutes = 30, Price = 500, Description = "Genel sağlık kontrolü" },
                    new VetService { Name = "Aşı",           DurationMinutes = 15, Price = 300, Description = "Rutin aşı uygulaması" },
                    new VetService { Name = "Kısırlaştırma", DurationMinutes = 90, Price = 3500, Description = "Operasyon" },
                    new VetService { Name = "Tıraş ve Bakım", DurationMinutes = 45, Price = 600, Description = "Tüy bakımı" }
                }
            };
            db.Clinics.Add(clinic);
            await db.SaveChangesAsync();
        }

        // 4) Test için örnek veteriner (yoksa)
        const string vetEmail = "vet@vetklinik.com";
        if (await userManager.FindByEmailAsync(vetEmail) is null)
        {
            var vetUser = new ApplicationUser
            {
                UserName = vetEmail,
                Email = vetEmail,
                EmailConfirmed = true,
                FullName = "Dr. Ayşe Yılmaz"
            };
            var result = await userManager.CreateAsync(vetUser, "Vet123!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(vetUser, Roles.Veteriner);

                var clinic = await db.Clinics.Include(c => c.Services).FirstAsync();
                var vet = new Veterinarian
                {
                    ClinicId = clinic.Id,
                    UserId = vetUser.Id,
                    FullName = vetUser.FullName,
                    Specialties = "Küçük hayvan, Dahiliye"
                };

                // Tüm hizmetleri verebilsin
                foreach (var s in clinic.Services)
                    vet.VeterinarianServices.Add(new VeterinarianService { VetServiceId = s.Id });

                // Pazartesi-Cuma 09:00-12:00 ve 13:00-17:00
                foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                                            DayOfWeek.Thursday, DayOfWeek.Friday })
                {
                    vet.Availabilities.Add(new VeterinarianAvailability
                        { DayOfWeek = day, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(12, 0) });
                    vet.Availabilities.Add(new VeterinarianAvailability
                        { DayOfWeek = day, StartTime = new TimeOnly(13, 0), EndTime = new TimeOnly(17, 0) });
                }

                db.Veterinarians.Add(vet);
                await db.SaveChangesAsync();
            }
        }
    }
}
