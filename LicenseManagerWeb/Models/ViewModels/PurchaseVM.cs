// ViewModels/PurchaseVM.cs
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using LicenseManagerWeb.Data;

namespace LicenseManagerWeb.ViewModels
{
    public class PurchaseVM
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        public string Phone { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn sản phẩm")]
        public int ProductId { get; set; }

        public string? HardwareId { get; set; }
        public int? SelectedProductId { get; set; }


        // Thông tin sản phẩm được load ra
        public decimal? PriceUsd { get; set; }
        public decimal? PriceVnd { get; set; }
        public string? Currency { get; set; }

        public List<Product> Products { get; set; } = new();
    }
}
