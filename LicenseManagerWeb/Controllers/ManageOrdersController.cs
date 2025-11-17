using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LicenseManagerWeb.Data;
using LicenseManagerWeb.Models;
using Microsoft.AspNetCore.Authorization;

namespace LicenseManagerWeb.Controllers
{
    [Authorize]
    [Authorize(Roles = "admin")] // Chỉ admin truy cập
    public class ManageOrdersController : Controller
    {
        private readonly LicenseManagerContext _context;

        public ManageOrdersController(LicenseManagerContext context)
        {
            _context = context;
        }

        // ========================
        // [GET] Trang quản lý đơn hàng (hợp nhất 2 action Index)
        // ========================
        [HttpGet]
        public async Task<IActionResult> Index(string search, string status)
        {
            var orders = _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Product)
                .Include(o => o.User)
                .AsQueryable();

            // ======== Search ========
            if (!string.IsNullOrWhiteSpace(search))
            {
                orders = orders.Where(o =>
                    o.OrderCode.Contains(search) ||
                    o.BillingName.Contains(search) ||
                    o.BillingEmail.Contains(search) ||
                    o.OrderItems.Any(i => i.Product.ProductName.Contains(search))
                );
            }

            // ======== Filter Status ========
            if (!string.IsNullOrWhiteSpace(status))
            {
                if (status == "processed")
                    orders = orders.Where(o => o.PaymentStatus == "processed" || o.PaymentStatus == "paid");
                else if (status == "pending")
                    orders = orders.Where(o => o.PaymentStatus != "processed" && o.PaymentStatus != "paid");
            }

            orders = orders.OrderByDescending(o => o.CreatedAt);

            ViewBag.Search = search;
            ViewBag.Status = status;

            return View(await orders.ToListAsync());
        }


        [HttpGet]
        public async Task<IActionResult> LoadData(string search, string status)
        {
            var orders = _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Product)
                .Include(o => o.User)
                .AsQueryable();

            // ======== Search ========
            if (!string.IsNullOrWhiteSpace(search))
            {
                orders = orders.Where(o =>
                    o.OrderCode.Contains(search) ||
                    o.BillingName.Contains(search) ||
                    o.BillingEmail.Contains(search) ||
                    o.OrderItems.Any(i => i.Product.ProductName.Contains(search))
                );
            }

            // ======== Filter Status ========
            if (!string.IsNullOrWhiteSpace(status))
            {
                if (status == "processed")
                    orders = orders.Where(o => o.PaymentStatus == "processed" || o.PaymentStatus == "paid");
                else if (status == "pending")
                    orders = orders.Where(o => o.PaymentStatus != "processed" && o.PaymentStatus != "paid");
            }

            var result = await orders
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return PartialView("_OrdersTable", result);
        }


        // ========================
        // [POST] Xử lý đơn hàng + tạo License + gắn HardwareId
        // ========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Process(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Product)
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return NotFound();

            // Cập nhật trạng thái
            order.PaymentStatus = "processed";
            order.UpdatedAt = DateTime.UtcNow;
            _context.Update(order);
            await _context.SaveChangesAsync();

            // Lấy item đầu tiên (mỗi đơn hàng có 1 sản phẩm)
            var item = order.OrderItems.FirstOrDefault();
            if (item != null && item.Product != null)
            {
                string newKey = Guid.NewGuid().ToString("N").ToUpper();
                int? userId = order.UserId;

                // Nếu UserId null -> tìm User theo email, hoặc tạo User mới
                if (!userId.HasValue && !string.IsNullOrWhiteSpace(order.BillingEmail))
                {
                    var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == order.BillingEmail);
                    if (existingUser != null)
                    {
                        userId = existingUser.Id;
                    }
                    else
                    {
                        var newUser = new User
                        {
                            FullName = order.BillingName,
                            Email = order.BillingEmail,
                            Phone = order.BillingPhone,
                            CreatedAt = DateTime.UtcNow
                        };
                        _context.Users.Add(newUser);
                        await _context.SaveChangesAsync();
                        userId = newUser.Id;
                    }
                }

                // Tạo License
                var license = new License
                {
                    ProductId = item.ProductId,
                    OrderId = order.Id,
                    UserId = userId,
                    LicenseKey = newKey,
                    PriceVnd = item.UnitPrice,
                    CreatedAt = DateTime.UtcNow,
                    IsManual = false,
                    Status = "active",
                    SendMailStatus = "not_sent"
                };

                _context.Licenses.Add(license);
                await _context.SaveChangesAsync();

                // Gắn HardwareId nếu có trong Meta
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
            }

            // Redirect sang License Index để hiển thị license vừa tạo
            return RedirectToAction("Index", "License", new { orderId = order.Id });
        }
    }
}
