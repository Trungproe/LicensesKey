using LicenseManagerWeb.Data;
using LicenseManagerWeb.Models;

namespace LicenseManagerWeb.ViewModels
{
    public class LicenseIndexVM
    {
        public List<LicenseListItemVM> Licenses { get; set; } = new();
        public List<Product> Products { get; set; } = new();
        public LicenseStatsVM Stats { get; set; } = new();
        public string? Search { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }   // 👈 thêm dòng này



        public int? PreloadProductId { get; set; }
        public string? PreloadHardwareId { get; set; }
        public string? PreloadCustomerName { get; set; }
        public string? PreloadEmail { get; set; }
        public string? PreloadPhone { get; set; }
    }

    public class LicenseListItemVM
    {
        public int Id { get; set; }
        public string? OrderCode { get; set; }
        public string LicenseKey { get; set; }
        public string? HardwareId { get; set; }
        public string? ProductCode { get; set; }
        public decimal? PriceVnd { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? CustomerName { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? SendMailStatus { get; set; }
    }

    public class LicenseStatsVM
    {
        public int TotalLicenses { get; set; }
        public int ManualLicenses { get; set; }
        public decimal ManualRevenueVnd { get; set; }
        public int OrderLicenses { get; set; }
        public decimal RevenueVnd { get; set; }
        public decimal RevenueUsd { get; set; }
        public int PendingOrders { get; set; }


    }


}




