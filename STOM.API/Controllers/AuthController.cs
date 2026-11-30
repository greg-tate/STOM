using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using STOM.API.Models;

namespace STOM.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public AuthController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (request == null)
            return Unauthorized(new { error = "Invalid username or password" });

        var username = request.Username?.Trim();
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(request.Password))
            return Unauthorized(new { error = "Invalid username or password" });

        var account = _configuration
            .GetSection("Authentication:DemoAccounts")
            .GetChildren()
            .FirstOrDefault(section =>
                section.Key.Equals(username, StringComparison.OrdinalIgnoreCase));

        var password = account?.GetValue<string>("Password");
        var role = account?.GetValue<string>("Role");

        if (account == null
            || password != request.Password
            || role is not ("Scorer" or "Admin" or "SuperAdmin"))
        {
            return Unauthorized(new { error = "Invalid username or password" });
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, username),
            new Claim(ClaimTypes.Role, role!)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                AllowRefresh = true
            });

        return Ok(new
        {
            username,
            role
        });
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        var username = User.Identity?.Name;
        var role = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(role))
            return Unauthorized();

        return Ok(new { username, role });
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok();
    }

    [AllowAnonymous]
    [HttpGet("forbidden")]
    public IActionResult Forbidden() => StatusCode(StatusCodes.Status403Forbidden);
}
