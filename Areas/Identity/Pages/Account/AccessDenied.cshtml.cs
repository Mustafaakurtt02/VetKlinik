using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VetKlinik.Areas.Identity.Pages.Account;

// Rolü yetersiz kullanıcılar buraya yönlendirilir
[AllowAnonymous]
public class AccessDeniedModel : PageModel
{
    public void OnGet()
    {
    }
}
