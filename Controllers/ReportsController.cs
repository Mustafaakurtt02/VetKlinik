using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;

namespace VetKlinik.Controllers;

// Rapor sayfası sadece sayfayı sunar; veriyi sayfadaki jQuery, REST API'den (/api/reports/service-summary) çeker.
[Authorize(Roles = SeedData.Roles.Admin)]
public class ReportsController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
