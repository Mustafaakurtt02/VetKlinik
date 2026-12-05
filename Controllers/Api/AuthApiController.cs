using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

public class TokenRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public record TokenResponse(string Token, DateTime ExpiresAtUtc);

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthApiController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly JwtSettings _jwt;

    public AuthApiController(UserManager<ApplicationUser> userManager,
                             SignInManager<ApplicationUser> signInManager,
                             JwtSettings jwt)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwt = jwt;
    }

    // POST /api/auth/token  { "email": "...", "password": "..." }
    // MCP istemcileri çerez kullanamaz; bu uçtan aldıkları token'ı "Authorization: Bearer ..." ile gönderir.
    [HttpPost("token")]
    public async Task<ActionResult<TokenResponse>> CreateToken([FromBody] TokenRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);

        // Kullanıcı yok mu şifre mi yanlış, belli etmeyiz (aynı cevap)
        if (user == null)
            return Problem(statusCode: 401, title: "E-posta veya şifre hatalı.");

        // Çerez oluşturmaz; sadece şifreyi doğrular, çok denemede hesabı kilitler
        var check = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!check.Succeeded)
            return Problem(statusCode: 401, title: "E-posta veya şifre hatalı.");

        var roles = await _userManager.GetRolesAsync(user);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.Email ?? user.UserName ?? user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty)
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var expires = DateTime.UtcNow.AddMinutes(_jwt.ExpiresMinutes);
        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience,
            Expires = expires,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)),
                SecurityAlgorithms.HmacSha256)
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);
        return Ok(new TokenResponse(token, expires));
    }
}
