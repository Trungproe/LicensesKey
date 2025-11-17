using LicenseManagerWeb.Data;
using LicenseManagerWeb.Helpers;
using LicenseManagerWeb.Models;
using LicenseManagerWeb.Models.ViewModels;
using LicenseManagerWeb.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace LicenseManagerWeb.Controllers
{
    [Authorize(Roles = "user,admin")]
    public class ProfileController : Controller
    {
        private readonly LicenseManagerContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly IEmailService _emailService;

        public ProfileController(
            LicenseManagerContext context,
            IWebHostEnvironment env,
            IEmailService emailService)
        {
            _context = context;
            _env = env;
            _emailService = emailService;
        }

        // GET PROFILE
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await GetCurrentUser();
            if (user == null)
                return RedirectToAction("Login", "Account");

            var vm = new ProfileVM
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                EmailVerified = user.EmailVerified ?? false,
                AvatarUrl = user.AvatarUrl ?? "/images/default-avatar.png"
            };

            return View("Profile", vm);
        }

        // POST - UPDATE PROFILE (AJAX)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(ProfileVM model)
        {
            var user = await GetCurrentUser();
            if (user == null)
                return Json(new { success = false, message = "Phiên đăng nhập hết hạn" });

            // --- Cập nhật Email (nếu thay đổi) ---
            if (model.Email != user.Email)
            {
                var otp = HttpContext.Session.GetString("EmailOtp");
                var tempEmail = HttpContext.Session.GetString("EmailTemp");

                if (otp == null || tempEmail != model.Email || model.EmailOtp != otp)
                    return Json(new { success = false, message = "Bạn phải xác minh email trước" });

                user.Email = model.Email;
                user.EmailVerified = true;

                HttpContext.Session.Remove("EmailOtp");
                HttpContext.Session.Remove("EmailTemp");
            }

            // --- Đổi mật khẩu ---
            if (!string.IsNullOrEmpty(model.CurrentPassword))
            {
                bool ok = PasswordHelper.VerifyPassword(model.CurrentPassword, user.Salt, user.PasswordHash);
                if (!ok)
                    return Json(new { success = false, message = "Mật khẩu hiện tại không đúng" });

                if (string.IsNullOrEmpty(model.NewPassword) || string.IsNullOrEmpty(model.ConfirmPassword))
                    return Json(new { success = false, message = "Vui lòng nhập đầy đủ mật khẩu mới" });

                if (model.NewPassword != model.ConfirmPassword)
                    return Json(new { success = false, message = "Mật khẩu mới không khớp" });

                var (salt, hash) = PasswordHelper.HashPassword(model.NewPassword);
                user.Salt = salt;
                user.PasswordHash = hash;
            }

            // --- Upload Avatar ---
            if (model.AvatarFile != null)
            {
                string folder = Path.Combine(_env.WebRootPath, "uploads", "avatars");
                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                // Xóa avatar cũ nếu có
                if (!string.IsNullOrEmpty(user.AvatarUrl) && user.AvatarUrl.StartsWith("/uploads/avatars/"))
                {
                    string oldPath = Path.Combine(_env.WebRootPath, user.AvatarUrl.TrimStart('/'));
                    if (System.IO.File.Exists(oldPath))
                        System.IO.File.Delete(oldPath);
                }

                string fileName = $"{Guid.NewGuid()}{Path.GetExtension(model.AvatarFile.FileName)}";
                string filePath = Path.Combine(folder, fileName);

                using var stream = new FileStream(filePath, FileMode.Create);
                await model.AvatarFile.CopyToAsync(stream);

                user.AvatarUrl = "/uploads/avatars/" + fileName;
            }

            // --- Cập nhật thông tin cơ bản ---
            user.FullName = model.FullName;
            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            // --- Cập nhật Claims ngay ---
            await UpdateUserClaims(user);

            return Json(new
            {
                success = true,
                message = "Cập nhật thành công!",
                fullName = user.FullName,
                email = user.Email,
                avatarUrl = user.AvatarUrl ?? "/images/default-avatar.png"
            });
        }

        // --- Gửi OTP ---
        [HttpPost]
        public async Task<IActionResult> SendEmailOtp(string email)
        {
            if (string.IsNullOrEmpty(email))
                return Json(new { success = false, message = "Email không được để trống" });

            // Nếu email trùng với email hiện tại thì không cần gửi OTP
            var currentUser = await GetCurrentUser();
            if (currentUser != null && currentUser.Email == email)
                return Json(new { success = false, message = "Đây là email hiện tại của bạn." });

            // Nếu email đã tồn tại (của người khác)
            var exist = await _context.Users.AnyAsync(x => x.Email == email);
            if (exist)
                return Json(new { success = false, message = "Email đã được sử dụng" });

            var otp = new Random().Next(100000, 999999).ToString();
            HttpContext.Session.SetString("EmailOtp", otp);
            HttpContext.Session.SetString("EmailTemp", email);

            await _emailService.SendEmailAsync(
                email,
                "Mã xác minh email",
                $"Mã OTP của bạn là <b>{otp}</b>"
            );

            return Json(new { success = true, message = "Đã gửi mã OTP!" });
        }

        // --- ✅ Cập nhật Claims không bị mất session / cookie ---
        private async Task UpdateUserClaims(User user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName ?? ""),
                new Claim(ClaimTypes.Email, user.Email ?? ""),
                new Claim(ClaimTypes.Role, user.Role ?? "user"), // ✅ Chuẩn hóa claim Role
                new Claim("AvatarUrl", user.AvatarUrl ?? "/images/default-avatar.png")
            };

            var identity = new ClaimsIdentity(claims, "MyCookieAuth");
            var principal = new ClaimsPrincipal(identity);

            // ✅ Không SignOut, chỉ SignIn lại (tránh 403)
            await HttpContext.SignInAsync("MyCookieAuth", principal, new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
            });
        }

        private async Task<User> GetCurrentUser()
        {
            var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (id == null) return null;
            return await _context.Users.FirstOrDefaultAsync(x => x.Id == int.Parse(id));
        }
    }
}
