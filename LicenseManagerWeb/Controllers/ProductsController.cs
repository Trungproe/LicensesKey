using LicenseManagerWeb.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LicenseManagerWeb.Controllers
{
    [Authorize(Roles = "user,admin")] // Mặc định user và admin đều xem được
    public class ProductsController : Controller
    {
        private readonly LicenseManagerContext _context;

        public ProductsController(LicenseManagerContext context)
        {
            _context = context;
        }

        // Trang danh sách sản phẩm - user và admin đều xem được
        public IActionResult Index()
        {
            return View();
        }

        // API tìm kiếm sản phẩm - user và admin đều xem được
        [HttpGet]
        public async Task<IActionResult> GetProducts(string? search, string? status, string? type)
        {
            var query = _context.Products.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string lower = search.ToLower();
                query = query.Where(p =>
                    p.ProductName.ToLower().Contains(lower) ||
                    (p.ShortDescription ?? "").ToLower().Contains(lower) ||
                    (p.Author ?? "").ToLower().Contains(lower)
                );
            }

            if (!string.IsNullOrEmpty(status) && status != "all")
                query = query.Where(p => p.Status == status);

            if (!string.IsNullOrEmpty(type))
            {
                if (type == "free") query = query.Where(p => p.IsFree == true);
                else if (type == "paid") query = query.Where(p => p.IsFree == false);
            }

            var products = await query
                .OrderByDescending(p => p.UpdatedAt ?? p.CreatedAt)
                .ToListAsync();

            return Json(products);
        }

        // -----------------------------
        // 🟢 THÊM SẢN PHẨM — chỉ admin
        // -----------------------------
        [HttpGet]
        [Authorize(Roles = "admin")]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product)
        {
            if (ModelState.IsValid)
            {
                product.CreatedAt = DateTime.Now;
                product.UpdatedAt = DateTime.Now;
                _context.Add(product);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(product);
        }

        // -----------------------------
        // 🟠 CHỈNH SỬA SẢN PHẨM — chỉ admin
        // -----------------------------
        [HttpGet]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();
            return View(product);
        }

        [HttpPost]
        [Authorize(Roles = "admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product product)
        {
            if (id != product.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    product.UpdatedAt = DateTime.Now;
                    _context.Update(product);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Products.Any(p => p.Id == id))
                        return NotFound();
                    throw;
                }
            }
            return View(product);
        }

        // -----------------------------
        // 🔴 XÓA SẢN PHẨM — chỉ admin
        // -----------------------------
        [HttpPost]
        [Authorize(Roles = "admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products.FindAsync(id);

            if (product != null)
            {
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }


        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products
                .Include(p => p.Group)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
                return NotFound();

            return View(product);
        }









    }

}
