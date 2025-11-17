using System;
using System.Collections.Generic;

namespace LicenseManagerWeb.Data;

public partial class Order
{
    public int Id { get; set; }

    public string OrderCode { get; set; } = null!;

    public int? UserId { get; set; }

    public decimal? TotalAmount { get; set; }

    public string? Currency { get; set; }

    public string? PaymentStatus { get; set; }

    public string? PaymentMethod { get; set; }

    public string? BillingEmail { get; set; }

    public string? BillingName { get; set; }

    public string? BillingPhone { get; set; }

    public string? BillingAddress { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public virtual User? User { get; set; }

}
