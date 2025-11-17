using System.Collections.Generic;
using LicenseManagerWeb.Data;


namespace LicenseManagerWeb.ViewModels
{
    public class LicenseEditVM
    {
        public int Id { get; set; }
        public string LicenseKey { get; set; } = "";
        public string HardwareId { get; set; } = "";
        public string CustomerName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Phone { get; set; } = "";
        public string ProductCode { get; set; } = "";
        public List<Product> Products { get; set; } = new();
    }
}