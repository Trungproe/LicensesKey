using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace LicenseManagerWeb.ViewModels
{
    public class ProductListItemVM
    {
        public int Id { get; set; }
        public string ProductCode { get; set; } = "";
        public string ProductName { get; set; } = "";
        public decimal? PriceVnd { get; set; }
        public decimal? PriceUsd { get; set; }
        public string? Status { get; set; }
    }

    public class ProductCreateEditVM
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Mã sản phẩm")]
        public string ProductCode { get; set; } = "";

        [Required]
        [StringLength(255)]
        [Display(Name = "Tên sản phẩm")]
        public string ProductName { get; set; } = "";

        [Display(Name = "Mô tả ngắn")]
        public string? ShortDescription { get; set; }

        [Display(Name = "Giá (VND)")]
        public decimal? PriceVnd { get; set; }

        [Display(Name = "Giá (USD)")]
        public decimal? PriceUsd { get; set; }

        [Display(Name = "Trạng thái")]
        public string? Status { get; set; } = "active";

        // Optional image upload if you want
        [Display(Name = "Ảnh sản phẩm")]
        public IFormFile? ImageFile { get; set; }
    }
}
