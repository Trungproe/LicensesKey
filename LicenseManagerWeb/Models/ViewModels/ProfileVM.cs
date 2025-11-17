using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace LicenseManagerWeb.Models.ViewModels
{
    public class ProfileVM
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Họ tên không được để trống")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Email không được để trống")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; }

        public bool EmailVerified { get; set; }

        // OTP nhập vào
        public string? EmailOtp { get; set; }

        // Đổi mật khẩu
        public string? CurrentPassword { get; set; }
        public string? NewPassword { get; set; }
        public string? ConfirmPassword { get; set; }

        // Avatar
        public string? AvatarUrl { get; set; }
        public IFormFile? AvatarFile { get; set; }
    }
}
