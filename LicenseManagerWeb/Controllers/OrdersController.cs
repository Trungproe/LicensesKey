
using LicenseManagerWeb.Data;
using LicenseManagerWeb.Extensions;
using LicenseManagerWeb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QRCoder;
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;


namespace LicenseManagerWeb.Controllers
{
    [Authorize(Roles = "user,admin")] // Chỉ user và admin mới truy cập các action mặc định
    public class OrdersController : Controller
    {
        private readonly LicenseManagerContext _context;

        public OrdersController(LicenseManagerContext context)
        {
            _context = context;
        }

        // =========================
        // [GET] Trang mua sản phẩm
        // =========================
        // [GET] /Orders/Purchase?productId=123
        // =========================
        // [GET] Trang mua sản phẩm
        // =========================
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Purchase(int? productId = null)
        {
            var vm = new PurchaseVM
            {
                Products = await _context.Products
         .Where(p => p.Status == "active")
         .OrderBy(p => p.ProductName)
         .ToListAsync(),

                // GÁN THẲNG – KHÔNG DÙNG REFLECTION
                // ProductId trong VM là int (non-nullable), nên gán an toàn bằng ?? 0
                ProductId = productId ?? 0,
                SelectedProductId = productId
            };

            // Tự điền thông tin người dùng nếu đã đăng nhập
            if (User?.Identity?.IsAuthenticated == true)
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (int.TryParse(userIdClaim, out var userId))
                {
                    var user = await _context.Users.FindAsync(userId);
                    if (user != null)
                    {
                        vm.FullName = user.FullName;
                        vm.Email = user.Email;
                        vm.Phone = user.Phone;
                    }
                }
            }

            return View(vm);
        }



        // =========================
        // [POST] Tạo HardwareId ngẫu nhiên
        // =========================
        [HttpPost]
        [AllowAnonymous]
        public IActionResult GenerateHardwareId(int length = 8)
        {
            if (length <= 0) length = 8;
            var rnd = new Random();
            var chars = new char[length];
            for (int i = 0; i < length; i++)
                chars[i] = (char)('0' + rnd.Next(0, 10));
            var hw = new string(chars);
            return Json(new { hardwareId = hw });
        }

        // =========================
        // [POST] Tạo Order
        // =========================
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOrder(PurchaseVM model)
        {
            // Nếu ProductId chưa có (0) nhưng SelectedProductId có giá trị → dùng SelectedProductId
            if (model.ProductId == 0 && model.SelectedProductId.HasValue)
            {
                model.ProductId = model.SelectedProductId.Value;
            }

            if (model.ProductId <= 0)
                return BadRequest(new { message = "Thiếu ProductId." });

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var product = await _context.Products.FindAsync(model.ProductId);
            if (product == null)
                return BadRequest("Sản phẩm không tồn tại.");

            if (!string.IsNullOrWhiteSpace(model.HardwareId))
            {
                bool hardwareExists = await _context.LicenseHwBindings
                    .AnyAsync(b => b.HardwareId == model.HardwareId);
                if (hardwareExists)
                    return Json(new { success = false, message = "Hardware ID này đã tồn tại trong hệ thống. Vui lòng dùng ID khác." });
            }

            var orderCode = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString()[..6].ToUpper()}";

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                

                var currentUserId = User.GetUserId(); // sẽ null nếu chưa đăng nhập

                var order = new Order
                {
                    OrderCode = orderCode,
                    UserId = currentUserId, // gán nếu user đã đăng nhập
                    TotalAmount = product.PriceUsd ?? 0.00m,
                    Currency = product.Currency ?? "USD",
                    PaymentStatus = "pending",
                    PaymentMethod = "momo",
                    BillingEmail = model.Email,
                    BillingName = model.FullName,
                    BillingPhone = model.Phone,
                    CreatedAt = DateTime.UtcNow
                };


                _context.Orders.Add(order);
                await SafeSaveChangesAsync("Thêm order");

                var item = new OrderItem
                {
                    OrderId = order.Id,
                    ProductId = product.Id,
                    Quantity = 1,
                    UnitPrice = product.PriceUsd ?? 0.00m,
                    TotalPrice = product.PriceUsd ?? 0.00m,
                    Meta = string.IsNullOrWhiteSpace(model.HardwareId) ? null : model.HardwareId.Trim()
                };
                _context.OrderItems.Add(item);
                await SafeSaveChangesAsync("Thêm order item");

                await tx.CommitAsync();

                var payload = $"PAYMENT|ORDER:{order.OrderCode}|AMT:{order.TotalAmount}|CUR:{order.Currency}";
                var qrBase64 = GenerateQrBase64(payload);

                return Json(new
                {
                    success = true,
                    resetForm = true,
                    orderId = order.Id,
                    orderCode = order.OrderCode,
                    amount = order.TotalAmount,
                    currency = order.Currency,
                    qrImageBase64 = qrBase64,
                    createdAt = order.CreatedAt,
                    status = order.PaymentStatus
                });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                LogError("Lỗi khi tạo đơn hàng", ex);
                return Json(new { success = false, message = ex.Message, inner = ex.InnerException?.Message });
            }
        }

        // =========================
        // [GET] Lịch sử đơn hàng theo email
        // =========================
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetOrderHistory(string? email)
        {
            IQueryable<Order> query = _context.Orders
     .Include(o => o.OrderItems).ThenInclude(i => i.Product)
     .OrderByDescending(o => o.CreatedAt);

            // Lấy user hiện tại & role
            var currentUserId = User.GetUserId();
            var isAdmin = User.IsInRole("admin");

            // Nếu là user thường, chỉ trả về order của họ (nếu login)
            if (!isAdmin)
            {
                if (currentUserId.HasValue)
                {
                    query = query.Where(o => o.UserId == currentUserId.Value);
                }
                else
                {
                    // Nếu chưa login, fallback: lọc theo email nếu người dùng nhập email
                    if (string.IsNullOrWhiteSpace(email))
                    {
                        // không có email và không phải admin → trả rỗng
                        return Json(new { success = true, data = new object[] { } });
                    }
                    query = query.Where(o => o.BillingEmail.Contains(email));
                }
            }

            if (!string.IsNullOrWhiteSpace(email))
                query = query.Where(o => o.BillingEmail.Contains(email));

            var orders = await query.ToListAsync();

            var data = orders.Select(o => new
            {
                id = o.Id,
                orderCode = o.OrderCode,
                billingName = o.BillingName,
                billingEmail = o.BillingEmail,
                totalAmount = o.TotalAmount ?? 0,
                currency = o.Currency ?? "",
                status = o.PaymentStatus ?? "",
                createdAt = o.CreatedAt
            });

            return Json(new { success = true, data });
        }

        // =========================
        // [GET] Chi tiết đơn hàng
        // =========================
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Detail(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems).ThenInclude(i => i.Product)
                .Include(o => o.User)
                .Include(o => o.Payments)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return Json(new { success = false, message = "Không tìm thấy đơn hàng." });

            var items = order.OrderItems.Select(i => new
            {
                productName = i.Product?.ProductName ?? "(Không có)",
                quantity = i.Quantity,
                totalPrice = i.TotalPrice,
                hardwareId = i.Meta
            });

            var licenses = await _context.Licenses
                .Where(l => l.OrderId == id)
                .Select(l => new
                {
                    l.LicenseKey,
                    l.Status,
                    HardwareIds = _context.LicenseHwBindings
                        .Where(b => b.LicenseId == l.Id)
                        .Select(b => b.HardwareId)
                        .ToList()
                }).ToListAsync();

            return Json(new
            {
                success = true,
                order = new
                {
                    order.Id,
                    order.OrderCode,
                    order.BillingName,
                    order.BillingEmail,
                    order.BillingPhone,
                    order.TotalAmount,
                    order.Currency,
                    order.PaymentStatus,
                    order.CreatedAt
                },
                items,
                licenses
            });
        }

         //=========================
         //[POST] Xử lý đơn hàng(chỉ user/admin)
         //=========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessOrder(int id)
        {
            try
            {
                if (id <= 0)
                    return Json(new { success = false, message = "Id không hợp lệ." });

                var order = await _context.Orders
                    .Include(o => o.OrderItems).ThenInclude(i => i.Product)
                    .Include(o => o.User)
                    .FirstOrDefaultAsync(o => o.Id == id);

                if (order == null)
                {
                    var allIds = await _context.Orders.Select(o => o.Id).ToListAsync();
                    Console.WriteLine($"ProcessOrder: Không tìm thấy đơn hàng Id={id}. Orders hiện có: {string.Join(",", allIds)}");
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng." });
                }

                order.PaymentStatus = "paid";
                order.UpdatedAt = DateTime.UtcNow;
                _context.Update(order);
                await _context.SaveChangesAsync();

                var item = order.OrderItems.FirstOrDefault();
                if (item == null || item.Product == null)
                    return Json(new { success = false, message = "Đơn hàng không có sản phẩm hợp lệ." });

                int? userId = order.UserId;
                if (!userId.HasValue && !string.IsNullOrWhiteSpace(order.BillingEmail))
                {
                    var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == order.BillingEmail);
                    if (existingUser != null)
                        userId = existingUser.Id;
                    else
                    {
                        var newUser = new User
                        {
                            FullName = order.BillingName?.Trim(),
                            Email = order.BillingEmail.Trim(),
                            Phone = order.BillingPhone?.Trim(),
                            CreatedAt = DateTime.UtcNow
                        };
                        _context.Users.Add(newUser);
                        await _context.SaveChangesAsync();
                        userId = newUser.Id;
                    }
                }

                var license = new License
                {
                    ProductId = item.ProductId,
                    OrderId = order.Id,
                    UserId = userId,
                    LicenseKey = Guid.NewGuid().ToString("N").ToUpper(),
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
                        HardwareId = item.Meta.Trim(),
                        BoundAt = DateTime.UtcNow,
                        IsActive = true
                    });
                    await _context.SaveChangesAsync();
                }

                return Json(new
                {
                    success = true,
                    redirect = Url.Action("Index", "License", new { orderId = order.Id })
                });
            }
            catch (Exception ex)
            {
                var fullError = ex.InnerException?.InnerException?.Message ??
                                ex.InnerException?.Message ??
                                ex.Message;
                Console.WriteLine($"ProcessOrder Exception: {fullError}");
                return Json(new { success = false, message = "Lỗi khi xử lý đơn hàng: " + fullError });
            }
        }

        // =========================
        // Helpers
        // ==========================
        private string GenerateQrBase64(string payload)
        {
            using var qrGen = new QRCodeGenerator();
            using var data = qrGen.CreateQrCode(payload, QRCodeGenerator.ECCLevel.Q);
            using var qr = new PngByteQRCode(data);
            var bytes = qr.GetGraphic(20);
            return "data:image/png;base64," + Convert.ToBase64String(bytes);
        }

        private async Task SafeSaveChangesAsync(string step)
        {
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                LogError($"Lỗi tại bước: {step}", ex);
                throw;
            }
        }
        public async Task<IActionResult> BuyNow(int productId)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == productId);

            if (product == null)
                return NotFound("Không tìm thấy sản phẩm.");

            // Tạo OrderItem tạm để render view
            var orderItem = new OrderItem
            {
                Product = product,
                ProductId = product.Id,
                Quantity = 1,
                UnitPrice = product.PriceVnd,
                TotalPrice = product.PriceVnd
            };

            return View(orderItem);
        }


        private void LogError(string title, Exception ex)
        {
            var path = Path.Combine(Directory.GetCurrentDirectory(), "error_log.txt");
            var text = $@"
===============================
🕒 {DateTime.Now:yyyy-MM-dd HH:mm:ss}
📍 {title}
❌ {ex.Message}
🔍 {ex.InnerException?.Message}
🧩 {ex.InnerException?.InnerException?.Message}
===============================
";
            System.IO.File.AppendAllText(path, text);
        }
    }
}
