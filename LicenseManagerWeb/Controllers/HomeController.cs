using LicenseManagerWeb.Data;
using LicenseManagerWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace LicenseManagerWeb.Controllers
{
    [AllowAnonymous] // ✅ Cho phép truy cập mà không cần đăng nhập
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly LicenseManagerContext _context;

        public HomeController(ILogger<HomeController> logger, LicenseManagerContext context)
        {
            _logger = logger;
            _context = context;
        }

        public IActionResult Index()
        {
            var products = _context.Products
     .Where(p => p.Status == "active")
     .ToList();



            return View(products);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
