using System;
using System.Linq;
using System.Threading.Tasks;
using LicenseManagerWeb.Data;
using LicenseManagerWeb.Helpers;
using LicenseManagerWeb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LicenseManagerWeb.Controllers
{
    [Authorize(Roles = "admin")] // Chỉ admin mới được truy cập toàn bộ controller
    public class UserController : Controller
    {
        private readonly LicenseManagerContext _context;

        public UserController(LicenseManagerContext context)
        {
            _context = context;
        }

        // ================== [GET] Index ==================
        public async Task<IActionResult> Index(string? search, int page = 1, int pageSize = 10)
        {
            ViewBag.ActiveMenu = "Users";

            var query = _context.Users.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var kw = search.Trim().ToLower();
                query = query.Where(u =>
                    (u.Email != null && u.Email.ToLower().Contains(kw)) ||
                    (u.FullName != null && u.FullName.ToLower().Contains(kw)) ||
                    (u.Phone != null && u.Phone.ToLower().Contains(kw))
                );
            }

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            var users = await query
                .OrderByDescending(u => u.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(u => new UserListItemVM
                {
                    Id = u.Id,
                    Email = u.Email,
                    FullName = u.FullName,
                    Role = u.Role,
                    Status = u.Status,
                    CreatedAt = u.CreatedAt
                })
                .ToListAsync();

            var vm = new UserIndexVM
            {
                Users = users,
                Search = search,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages
            };

            return View(vm);
        }

        // ================== [GET] SearchPartial ==================
        [HttpGet]
        public async Task<IActionResult> SearchPartial(string? search)
        {
            var query = _context.Users.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var kw = search.Trim().ToLower();
                query = query.Where(u =>
                    (u.Email != null && u.Email.ToLower().Contains(kw)) ||
                    (u.FullName != null && u.FullName.ToLower().Contains(kw)) ||
                    (u.Phone != null && u.Phone.ToLower().Contains(kw))
                );
            }

            var users = await query
                .OrderByDescending(u => u.CreatedAt)
                .Take(10)
                .Select(u => new UserListItemVM
                {
                    Id = u.Id,
                    Email = u.Email,
                    FullName = u.FullName,
                    Role = u.Role,
                    Status = u.Status,
                    CreatedAt = u.CreatedAt
                })
                .ToListAsync();

            return PartialView("_UserTableBody", users);
        }

        // ================== [GET] GetForm ==================
        [HttpGet]
        public async Task<IActionResult> GetForm(int? id)
        {
            if (id == null)
                return PartialView("_FormModal", new UserFormVM());

            var user = await _context.Users.FindAsync(id.Value);
            if (user == null) return NotFound();

            var vm = new UserFormVM
            {
                Id = user.Id,
                Email = user.Email,
                FullName = user.FullName,
                Role = user.Role,
                Status = user.Status
            };

            return PartialView("_FormModal", vm);
        }

        // ================== [POST] CreateOrUpdate ==================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOrUpdate(UserFormVM model)
        {
            if (!ModelState.IsValid)
                return Json(new { success = false, message = "Dữ liệu không hợp lệ" });

            if (model.Id == 0)
            {
                // Tạo mới
                if (await _context.Users.AnyAsync(u => u.Email == model.Email))
                    return Json(new { success = false, message = "Email đã được sử dụng" });

                var (salt, hash) = PasswordHelper.HashPassword(model.Password ?? "");

                var user = new User
                {
                    Email = model.Email.Trim(),
                    FullName = model.FullName?.Trim(),
                    Role = string.IsNullOrWhiteSpace(model.Role) ? "user" : model.Role.Trim(),
                    Status = string.IsNullOrWhiteSpace(model.Status) ? "active" : model.Status.Trim(),
                    Salt = salt,
                    PasswordHash = hash,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Tạo tài khoản thành công" });
            }

            // Cập nhật
            var existingUser = await _context.Users.FindAsync(model.Id);
            if (existingUser == null)
                return Json(new { success = false, message = "Không tìm thấy user" });

            if (!string.Equals(existingUser.Email, model.Email, StringComparison.OrdinalIgnoreCase))
            {
                if (await _context.Users.AnyAsync(u => u.Email == model.Email && u.Id != model.Id))
                    return Json(new { success = false, message = "Email đã được sử dụng bởi user khác" });

                existingUser.Email = model.Email.Trim();
            }

            existingUser.FullName = model.FullName?.Trim();
            existingUser.Role = string.IsNullOrWhiteSpace(model.Role) ? existingUser.Role : model.Role.Trim();
            existingUser.Status = string.IsNullOrWhiteSpace(model.Status) ? existingUser.Status : model.Status.Trim();
            existingUser.UpdatedAt = DateTime.UtcNow;

            if (!string.IsNullOrWhiteSpace(model.Password))
            {
                if (model.Password != model.ConfirmPassword)
                    return Json(new { success = false, message = "Mật khẩu xác nhận không khớp" });

                var (salt, hash) = PasswordHelper.HashPassword(model.Password);
                existingUser.Salt = salt;
                existingUser.PasswordHash = hash;
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Cập nhật tài khoản thành công" });
        }

        // ================== [POST] Delete ==================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return Json(new { success = false, message = "Không tìm thấy user" });

            try
            {
                // Soft-delete: đánh dấu inactive thay vì xóa trực tiếp
                user.Status = "inactive";
                user.UpdatedAt = DateTime.UtcNow;
                _context.Update(user);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Người dùng đã bị vô hiệu hóa" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Xóa thất bại: " + ex.Message });
            }
        }
    }
}
