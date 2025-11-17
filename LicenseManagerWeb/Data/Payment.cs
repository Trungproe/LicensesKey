using System;
using System.Collections.Generic;

namespace LicenseManagerWeb.Data;

public partial class Payment
{
    public int Id { get; set; }

    public int? OrderId { get; set; }

    public string? ProviderTransactionId { get; set; }

    public decimal Amount { get; set; }

    public string? Currency { get; set; }

    public string? Provider { get; set; }

    public string? Status { get; set; }

    public DateTime? PaidAt { get; set; }

    public string? RawResponse { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual Order? Order { get; set; }
}
