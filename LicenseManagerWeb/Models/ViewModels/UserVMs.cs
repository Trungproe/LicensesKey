using Microsoft.AspNetCore.Http;
using System;
using System.ComponentModel.DataAnnotations;


namespace LicenseManagerWeb.ViewModels
{
    public class UserListItemVM
    {
        public int Id { get; set; }
        public string? AvatarUrl { get; set; }
        public string Email { get; set; } = string.Empty;
        public string? FullName { get; set; }
        public string? Role { get; set; }
        public string? Status { get; set; }
        public DateTime? CreatedAt { get; set; }
    }


    public class UserIndexVM
    {
        public List<UserListItemVM> Users { get; set; } = new();
        public string? Search { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
    }


    public class UserFormVM
    {
        public int Id { get; set; }


        [Display(Name = "Email")]
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;


        [Display(Name = "Họ và tên")]
        public string? FullName { get; set; }


        [Display(Name = "Vai trò")]
        public string? Role { get; set; }


        [Display(Name = "Trạng thái")]
        public string? Status { get; set; }


        [Display(Name = "Avatar")]
        public IFormFile? AvatarFile { get; set; }


        [Display(Name = "Mật khẩu")]
        public string? Password { get; set; }


        [Display(Name = "Xác nhận mật khẩu")]
        public string? ConfirmPassword { get; set; }
    }
}