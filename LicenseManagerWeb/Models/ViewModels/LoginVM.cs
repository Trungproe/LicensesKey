using System.ComponentModel.DataAnnotations;

namespace LicenseManagerWeb.ViewModels
{
    public class LoginVM
    {
        [Required, EmailAddress]
        public string Email { get; set; } = "";

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = "";

        public bool RememberMe { get; set; } = false;

        public string? ReturnUrl { get; set; }
    }
}
