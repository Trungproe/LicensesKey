// ViewModels/OrderHistoryVM.cs
using System;
using System.Collections.Generic;

namespace LicenseManagerWeb.ViewModels
{
    public class OrderHistoryVM
    {
        public List<OrderHistoryItemVM> Orders { get; set; } = new();
    }

    public class OrderHistoryItemVM
    {
        public int Id { get; set; }
        public string OrderCode { get; set; }
        public string ProductName { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
