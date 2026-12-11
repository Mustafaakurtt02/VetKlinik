using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db)
    {
        _db = db;
    }

    // Ana sayfa: klinik bilgisi, hizmet fiyatları ve hekimler veritabanından gelir
    public async Task<IActionResult> Index()
    {
        var vm = new HomeViewModel
        {
            Clinic = await _db.Clinics.OrderBy(c => c.Id).FirstOrDefaultAsync(),
            Services = await _db.VetServices.OrderBy(s => s.Name).ToListAsync(),
            Veterinarians = await _db.Veterinarians.OrderBy(v => v.FullName).ToListAsync()
        };
        return View(vm);
    }

    // 404, 403 vb. durum kodlarının Türkçe sayfası.
    // Program.cs içindeki UseStatusCodePagesWithReExecute buraya yönlendirir (orijinal durum kodu korunur).
    public IActionResult HttpStatus(int code)
    {
        return View(code);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
