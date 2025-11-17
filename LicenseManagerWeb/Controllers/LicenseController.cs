using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LicenseManagerWeb.Data;
using LicenseManagerWeb.ViewModels;
using Microsoft.AspNetCore.Authorization;

namespace LicenseManagerWeb.Controllers
{
    // Chỉ admin được truy cập toàn bộ controller này
    [Authorize(Roles = "admin")]
    public class LicenseController : Controller
    {
        private readonly LicenseManagerContext _context;

        public LicenseController(LicenseManagerContext context)
        {
            _context = context;
        }

        // ===============================
        // [GET] Index
        // ===============================
        public async Task<IActionResult> Index(string? search, int page = 1, int pageSize = 10, int? orderId = null)
        {
            ViewBag.ActiveMenu = "License";

            var query = _context.Licenses
                .Include(l => l.Product)
                .Include(l => l.User)
                .Include(l => l.Order)
                .Include(l => l.LicenseHwBindings)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var keyword = search.Trim().ToLower();
                query = query.Where(l =>
                    (l.LicenseKey != null && l.LicenseKey.ToLower().Contains(keyword)) ||
                    (l.LicenseHwBindings.Any(hw => hw.HardwareId.ToLower().Contains(keyword))) ||
                    (l.User != null && (
                        (l.User.Email != null && l.User.Email.ToLower().Contains(keyword)) ||
                        (l.User.Phone != null && l.User.Phone.ToLower().Contains(keyword)) ||
                        (l.User.FullName != null && l.User.FullName.ToLower().Contains(keyword))
                    )) ||
                    (l.Order != null && l.Order.OrderCode != null && l.Order.OrderCode.ToLower().Contains(keyword))
                );
            }

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            var licenses = await query
                .OrderByDescending(l => l.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(l => new LicenseListItemVM
                {
                    Id = l.Id,
                    OrderCode = l.Order != null ? l.Order.OrderCode : null,
                    LicenseKey = l.LicenseKey,
                    HardwareId = l.LicenseHwBindings
                        .Where(hw => hw.IsActive == true)
                        .Select(hw => hw.HardwareId)
                        .FirstOrDefault(),
                    ProductCode = l.Product != null ? l.Product.ProductCode : null,
                    PriceVnd = l.PriceVnd,
                    Email = l.User != null ? l.User.Email : null,
                    Phone = l.User != null ? l.User.Phone : null,
                    CustomerName = l.User != null ? l.User.FullName : null,
                    CreatedAt = l.CreatedAt ?? DateTime.UtcNow,
                    SendMailStatus = l.SendMailStatus
                })
                .ToListAsync();

            var products = await _context.Products.OrderBy(p => p.ProductName).ToListAsync();

            var totalLicenses = await _context.Licenses.CountAsync();
            var manualLicenses = await _context.Licenses.CountAsync(l => l.IsManual == true);
            var manualRevenue = await _context.Licenses
                .Where(l => l.IsManual == true)
                .SumAsync(l => (decimal?)l.PriceVnd ?? 0);
            var orderLicenses = totalLicenses - manualLicenses;
            var revenueVnd = await _context.Licenses.SumAsync(l => (decimal?)l.PriceVnd ?? 0);
            var revenueUsd = await _context.Licenses.SumAsync(l => (decimal?)l.PriceUsd ?? 0);
            var pendingOrders = await _context.Orders.CountAsync(o => o.PaymentStatus == "pending");

            var stats = new LicenseStatsVM
            {
                TotalLicenses = totalLicenses,
                ManualLicenses = manualLicenses,
                ManualRevenueVnd = manualRevenue,
                OrderLicenses = orderLicenses,
                RevenueVnd = revenueVnd,
                RevenueUsd = revenueUsd,
                PendingOrders = pendingOrders
            };

            // ===============================
            // PRELOAD DỮ LIỆU TỪ ORDER
            // ===============================
            int? preloadProductId = null;
            string? preloadHardwareId = null;
            string? preloadCustomerName = null;
            string? preloadEmail = null;
            string? preloadPhone = null;

            if (orderId.HasValue)
            {
                var order = await _context.Orders
                    .Include(o => o.OrderItems)
                        .ThenInclude(i => i.Product)
                    .Include(o => o.User)
                    .FirstOrDefaultAsync(o => o.Id == orderId.Value);

                if (order != null && order.OrderItems.Any())
                {
                    var item = order.OrderItems.First();
                    preloadProductId = item.ProductId;
                    preloadHardwareId = item.Meta; // HardwareId lưu trong Meta
                    preloadCustomerName = order.BillingName ?? order.User?.FullName;
                    preloadEmail = order.BillingEmail ?? order.User?.Email;
                    preloadPhone = order.BillingPhone ?? order.User?.Phone;
                }
            }

            var vm = new LicenseIndexVM
            {
                Licenses = licenses,
                Products = products,
                Stats = stats,
                Search = search,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages,
                PreloadProductId = preloadProductId,
                PreloadHardwareId = preloadHardwareId,
                PreloadCustomerName = preloadCustomerName,
                PreloadEmail = preloadEmail,
                PreloadPhone = preloadPhone
            };

            return View(vm);
        }

        // ===============================
        // [GET] EditPartial
        // ===============================
        [HttpGet]
        public async Task<IActionResult> EditPartial(int id)
        {
            var license = await _context.Licenses
                .Include(l => l.Product)
                .Include(l => l.User)
                .Include(l => l.LicenseHwBindings)
                .FirstOrDefaultAsync(l => l.Id == id);

            if (license == null) return NotFound();

            var vm = new LicenseEditVM
            {
                Id = license.Id,
                LicenseKey = license.LicenseKey ?? "",
                HardwareId = license.LicenseHwBindings.FirstOrDefault()?.HardwareId ?? "",
                CustomerName = license.User?.FullName ?? "",
                Email = license.User?.Email ?? "",
                Phone = license.User?.Phone ?? "",
                ProductCode = license.Product?.ProductCode ?? "",
                Products = await _context.Products.OrderBy(p => p.ProductName).ToListAsync()
            };

            return PartialView("_EditPartial", vm);
        }

        // ===============================
        // [POST] SaveEdit
        // ===============================
        [HttpPost]
        public async Task<IActionResult> SaveEdit(LicenseEditVM model)
        {
            if (model == null)
                return Json(new { success = false, message = "Dữ liệu trống." });

            if (string.IsNullOrWhiteSpace(model.LicenseKey) || string.IsNullOrWhiteSpace(model.HardwareId))
                return Json(new { success = false, message = "License Key và Hardware ID là bắt buộc." });

            try
            {
                var duplicateKey = await _context.Licenses.AnyAsync(l => l.Id != model.Id && l.LicenseKey == model.LicenseKey);
                if (duplicateKey)
                    return Json(new { success = false, message = "License Key đã tồn tại." });

                var duplicateHw = await _context.LicenseHwBindings
                    .AnyAsync(hw =>
                        hw.IsActive == true &&
                        hw.HardwareId == model.HardwareId &&
                        hw.LicenseId != model.Id
                    );

                if (duplicateHw)
                    return Json(new { success = false, message = "Hardware ID đã được sử dụng." });

                var license = await _context.Licenses
                    .Include(l => l.LicenseHwBindings)
                    .Include(l => l.User)
                    .FirstOrDefaultAsync(l => l.Id == model.Id);

                if (license == null)
                    return Json(new { success = false, message = "Không tìm thấy license." });

                // update license
                license.LicenseKey = model.LicenseKey.Trim();
                license.UpdatedAt = DateTime.UtcNow;

                var hw = license.LicenseHwBindings.FirstOrDefault();
                if (hw != null)
                    hw.HardwareId = model.HardwareId.Trim();
                else
                    _context.LicenseHwBindings.Add(new LicenseHwBinding
                    {
                        LicenseId = license.Id,
                        HardwareId = model.HardwareId.Trim(),
                        BoundAt = DateTime.UtcNow,
                        IsActive = true
                    });

                // xử lý User
                if (license.User != null)
                {
                    if (!string.IsNullOrWhiteSpace(model.CustomerName))
                        license.User.FullName = model.CustomerName.Trim();

                    if (!string.IsNullOrWhiteSpace(model.Email))
                    {
                        var email = model.Email.Trim();
                        var emailExistsOnOther = await _context.Users.AnyAsync(u => u.Email == email && u.Id != license.UserId);
                        if (emailExistsOnOther)
                            return Json(new { success = false, message = "Email đã tồn tại. Vui lòng sử dụng email khác." });
                        license.User.Email = email;
                    }

                    if (!string.IsNullOrWhiteSpace(model.Phone))
                        license.User.Phone = model.Phone.Trim();
                }
                else
                {
                    var wantsCreateUser = !string.IsNullOrWhiteSpace(model.CustomerName) ||
                                          !string.IsNullOrWhiteSpace(model.Email) ||
                                          !string.IsNullOrWhiteSpace(model.Phone);

                    if (wantsCreateUser)
                    {
                        if (string.IsNullOrWhiteSpace(model.Email))
                            return Json(new { success = false, message = "Vui lòng nhập Email để tạo khách hàng mới." });

                        var email = model.Email.Trim();
                        var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
                        if (existingUser != null)
                            return Json(new { success = false, message = "Email đã tồn tại. Không thể tạo user mới với email này." });

                        var newUser = new User
                        {
                            FullName = string.IsNullOrWhiteSpace(model.CustomerName) ? null : model.CustomerName.Trim(),
                            Email = email,
                            Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim(),
                            CreatedAt = DateTime.UtcNow
                        };

                        _context.Users.Add(newUser);
                        await _context.SaveChangesAsync();
                        license.UserId = newUser.Id;
                    }
                }

                // xử lý Product
                var formProductId = Request.Form["ProductId"].FirstOrDefault();
                if (!string.IsNullOrEmpty(formProductId) && int.TryParse(formProductId, out int parsedProductId))
                {
                    var product = await _context.Products.FindAsync(parsedProductId);
                    if (product == null)
                        return Json(new { success = false, message = "Sản phẩm không hợp lệ." });

                    license.ProductId = parsedProductId;
                }
                else if (!string.IsNullOrWhiteSpace(model.ProductCode))
                {
                    var product = await _context.Products.FirstOrDefaultAsync(p => p.ProductCode == model.ProductCode);
                    if (product == null)
                        return Json(new { success = false, message = "ProductCode không tồn tại." });

                    license.ProductId = product.Id;
                }
                else
                {
                    return Json(new { success = false, message = "Vui lòng chọn sản phẩm." });
                }

                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "Cập nhật thành công." });
            }
            catch (Exception ex)
            {
                var fullError =
                    ex.InnerException?.InnerException?.Message ??
                    ex.InnerException?.Message ??
                    ex.Message;

                return Json(new { success = false, message = "Lỗi chi tiết: " + fullError });
            }
        }

        // ===============================
        // [POST] Create (Manual)
        // ===============================
        [HttpPost]
        public async Task<IActionResult> Create(int ProductId, string LicenseKey, string HardwareId, string? CustomerName = null, string? Email = null, string? Phone = null)
        {
            if (ProductId <= 0 || string.IsNullOrWhiteSpace(LicenseKey) || string.IsNullOrWhiteSpace(HardwareId))
            {
                TempData["Error"] = "Vui lòng nhập đầy đủ dữ liệu!";
                return RedirectToAction(nameof(Index));
            }

            var existingHw = await _context.LicenseHwBindings
                .Include(hw => hw.License)
                .FirstOrDefaultAsync(hw => hw.HardwareId == HardwareId && hw.IsActive == true);

            if (existingHw != null)
            {
                TempData["Error"] = $"Hardware ID '{HardwareId}' đã được sử dụng cho License Key: {existingHw.License.LicenseKey}";
                return RedirectToAction(nameof(Index));
            }

            var license = new License
            {
                ProductId = ProductId,
                LicenseKey = LicenseKey,
                IsManual = true,
                CreatedAt = DateTime.UtcNow,
                Status = "active",
                SendMailStatus = "not_sent"
            };

            _context.Licenses.Add(license);
            await _context.SaveChangesAsync();

            var hw = new LicenseHwBinding
            {
                LicenseId = license.Id,
                HardwareId = HardwareId,
                BoundAt = DateTime.UtcNow,
                IsActive = true
            };
            _context.LicenseHwBindings.Add(hw);

            // Tạo User nếu có dữ liệu
            if (!string.IsNullOrWhiteSpace(CustomerName) || !string.IsNullOrWhiteSpace(Email) || !string.IsNullOrWhiteSpace(Phone))
            {
                if (string.IsNullOrWhiteSpace(Email))
                {
                    TempData["Error"] = "Email là bắt buộc để tạo khách hàng mới!";
                    return RedirectToAction(nameof(Index));
                }

                var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == Email);
                if (existingUser != null)
                {
                    license.UserId = existingUser.Id;
                }
                else
                {
                    var newUser = new User
                    {
                        FullName = CustomerName?.Trim(),
                        Email = Email.Trim(),
                        Phone = Phone?.Trim(),
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.Users.Add(newUser);
                    await _context.SaveChangesAsync();
                    license.UserId = newUser.Id;
                }
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Tạo License mới thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ===============================
        // [POST] Delete
        // ===============================
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var license = await _context.Licenses
                .Include(l => l.LicenseHwBindings)
                .FirstOrDefaultAsync(l => l.Id == id);

            if (license == null)
            {
                TempData["Error"] = "Không tìm thấy license!";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.LicenseHwBindings.RemoveRange(license.LicenseHwBindings);
                _context.Licenses.Remove(license);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Đã xóa license thành công!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Xóa thất bại: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // ===============================
        // [GET] Search API
        // ===============================
        [HttpGet]
        public async Task<IActionResult> Search(string keyword)
        {
            var query = _context.Licenses
                .Include(l => l.Product)
                .Include(l => l.User)
                .Include(l => l.Order)
                .Include(l => l.LicenseHwBindings)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim().ToLower();
                query = query.Where(l =>
                    (l.LicenseKey != null && l.LicenseKey.ToLower().Contains(kw)) ||
                    (l.LicenseHwBindings.Any(hw => hw.HardwareId.ToLower().Contains(kw))) ||
                    (l.User != null && (
                        (l.User.Email != null && l.User.Email.ToLower().Contains(kw)) ||
                        (l.User.Phone != null && l.User.Phone.ToLower().Contains(kw)) ||
                        (l.User.FullName != null && l.User.FullName.ToLower().Contains(kw))
                    )) ||
                    (l.Order != null && l.Order.OrderCode != null && l.Order.OrderCode.ToLower().Contains(kw))
                );
            }

            var result = await query
                .OrderByDescending(l => l.CreatedAt)
                .Take(30)
                .Select(l => new
                {
                    l.Id,
                    l.LicenseKey,
                    HardwareId = l.LicenseHwBindings
                        .Where(hw => hw.IsActive == true)
                        .Select(hw => hw.HardwareId)
                        .FirstOrDefault(),
                    ProductCode = l.Product != null ? l.Product.ProductCode : null,
                    l.PriceVnd,
                    CustomerName = l.User != null ? l.User.FullName : null,
                    Email = l.User != null ? l.User.Email : null,
                    Phone = l.User != null ? l.User.Phone : null,
                    CreatedAt = l.CreatedAt,
                    SendMailStatus = l.SendMailStatus,
                    OrderCode = l.Order != null ? l.Order.OrderCode : null
                })
                .ToListAsync();

            return Json(result);
        }

        // ===============================
        // [POST] SendMail
        // ===============================
        [HttpPost]
        public async Task<IActionResult> SendMail(int id, [FromServices] LicenseManagerWeb.Services.IEmailService emailService)
        {
            var license = await _context.Licenses
                .Include(l => l.User)
                .Include(l => l.Product)
                .Include(l => l.LicenseHwBindings)
                .FirstOrDefaultAsync(l => l.Id == id);

            if (license == null)
                return Json(new { success = false, message = "Không tìm thấy license." });

            if (license.User == null || string.IsNullOrWhiteSpace(license.User.Email))
                return Json(new { success = false, message = "License chưa có email khách hàng." });

            string subject = $"License Key cho sản phẩm {license.Product?.ProductName}";
            string body = $@"
            <p>Xin chào {license.User.FullName ?? "Quý khách"},</p>
            <p>Cảm ơn bạn đã sử dụng sản phẩm <b>{license.Product?.ProductName}</b>.</p>
            <p>Dưới đây là thông tin license:</p>
            <ul>
                <li><b>License Key:</b> {license.LicenseKey}</li>
                <li><b>Hardware ID:</b> {license.LicenseHwBindings.FirstOrDefault()?.HardwareId}</li>
            </ul>
            <p>Trân trọng,<br/>Đội ngũ License Manager</p>";

            var result = await emailService.SendEmailAsync(license.User.Email, subject, body);

            if (!result)
                return Json(new { success = false, message = "Gửi email thất bại." });

            license.SendMailStatus = "sent";
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Đã gửi license key." });
        }

        // ===============================
        // [GET] Tạo License từ Order
        // ===============================
        [HttpGet]
        public async Task<IActionResult> CreateFromOrder(int orderId)
        {
            ViewBag.ActiveMenu = "License";

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Product)
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng.";
                return RedirectToAction("Index");
            }

            if (order.OrderItems == null || !order.OrderItems.Any())
            {
                TempData["Error"] = "Đơn hàng không có sản phẩm.";
                return RedirectToAction("Index");
            }

            var item = order.OrderItems.First();
            var product = item.Product;
            if (product == null)
            {
                TempData["Error"] = "Sản phẩm trong đơn không tồn tại.";
                return RedirectToAction("Index");
            }

            // --- Tạo License Key ---
            string newKey = Guid.NewGuid().ToString("N").ToUpper();

            var license = new License
            {
                ProductId = product.Id,
                OrderId = order.Id,
                UserId = order.UserId,
                LicenseKey = newKey,
                PriceVnd = item.UnitPrice,
                CreatedAt = DateTime.UtcNow,
                IsManual = false,
                Status = "active",
                SendMailStatus = "not_sent"
            };

            _context.Licenses.Add(license);
            await _context.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(item.Meta))
            {
                _context.LicenseHwBindings.Add(new LicenseHwBinding
                {
                    LicenseId = license.Id,
                    HardwareId = item.Meta,
                    BoundAt = DateTime.UtcNow,
                    IsActive = true
                });
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = $"Đã tạo License mới từ đơn #{order.Id} ({product.ProductName})!";
            return RedirectToAction("Index", new { orderId = order.Id });
        }
    }
}
