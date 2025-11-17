using System.Security.Claims;
using System.Threading.Tasks;
using LicenseManagerWeb.Data;
using LicenseManagerWeb.Helpers;
using LicenseManagerWeb.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LicenseManagerWeb.Controllers
{
    public class AccountController : Controller
    {
        private readonly LicenseManagerContext _context;

        public AccountController(LicenseManagerContext context)
        {
            _context = context;
        }

        // ===== LOGIN =====
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            return View(new LoginVM { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == model.Email);
            if (user == null || !PasswordHelper.VerifyPassword(model.Password, user.Salt ?? "", user.PasswordHash ?? ""))
            {
                ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");
                return View(model);
            }

            if (user.Status?.ToLower() != "active")
            {
                ModelState.AddModelError("", "Tài khoản của bạn đã bị khóa hoặc chưa được kích hoạt.");
                return View(model);
            }

            var claims = new[]
            {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.FullName ?? user.Email),
        new Claim(ClaimTypes.Email, user.Email),
        new Claim(ClaimTypes.Role, user.Role ?? "user"),
        new Claim("AvatarUrl", user.AvatarUrl ?? "/images/default-avatar.png")
    };

            var identity = new ClaimsIdentity(claims, "MyCookieAuth");
            var principal = new ClaimsPrincipal(identity);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                AllowRefresh = true
            };

            await HttpContext.SignInAsync("MyCookieAuth", principal, authProperties);

            // Case 1: Nếu có ReturnUrl → ưu tiên
            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);

            // Case 2: Điều hướng theo Role
            if (user.Role?.ToLower() == "admin")
            {
                return RedirectToAction("Index", "License"); // Admin
            }
            else
            {
                return RedirectToAction("Index", "Home");    // User
            }
        }


        // ===== REGISTER =====
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register() => View(new RegisterVM());

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterVM model)
        {
            if (!ModelState.IsValid) return View(model);

            if (await _context.Users.AnyAsync(u => u.Email == model.Email))
            {
                ModelState.AddModelError(nameof(model.Email), "Email đã được sử dụng.");
                return View(model);
            }

            var (salt, hash) = PasswordHelper.HashPassword(model.Password);

            var user = new User
            {
                FullName = model.FullName,
                Email = model.Email,
                PasswordHash = hash,
                Salt = salt,
                Role = "user",
                Status = "active",
                CreatedAt = DateTime.UtcNow,
                AvatarUrl = "/images/default-avatar.png"
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var loginVm = new LoginVM { Email = model.Email, Password = model.Password };
            return await Login(loginVm);
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied() => View();

        // ===== LOGOUT =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("MyCookieAuth");
            return RedirectToAction("Login", "Account");
        }

        // ===== PROFILE =====
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdClaim, out var userId))
                return RedirectToAction("Login");

            var user = await _context.Users.FindAsync(userId);
            if (user == null) return RedirectToAction("Login");

            return View(user);
        }

        // ===== EXTERNAL LOGIN =====
        [AllowAnonymous]
        public IActionResult ExternalLogin(string provider, string? returnUrl = null)
        {
            var redirectUrl = Url.Action("ExternalLoginCallback", "Account", new { ReturnUrl = returnUrl });
            var properties = new AuthenticationProperties { RedirectUri = redirectUrl };
            return Challenge(properties, provider);
        }

        [AllowAnonymous]
        public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null)
        {
            var info = await HttpContext.AuthenticateAsync();
            if (info?.Principal == null) return RedirectToAction("Login");

            var claims = info.Principal.Claims;
            var email = claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;
            var name = claims.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value;

            if (string.IsNullOrEmpty(email))
            {
                TempData["Error"] = "Không lấy được email từ tài khoản.";
                return RedirectToAction("Login");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
            {
                user = new User
                {
                    Email = email,
                    FullName = name ?? email,
                    Role = "user",
                    Status = "active",
                    CreatedAt = DateTime.UtcNow,
                    AvatarUrl = "/images/default-avatar.png"
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();
            }

            var userClaims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName ?? user.Email),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role ?? "user"),
                new Claim("AvatarUrl", user.AvatarUrl ?? "/images/default-avatar.png")
            };

            var identity = new ClaimsIdentity(userClaims, "MyCookieAuth");
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync("MyCookieAuth", principal);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            if (user.Role?.ToLower() == "admin")
                return RedirectToAction("Index", "License");
            else
                return RedirectToAction("Index", "Home");

        }
    }
}
