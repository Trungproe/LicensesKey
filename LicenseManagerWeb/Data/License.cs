using System;
using System.Collections.Generic;

namespace LicenseManagerWeb.Data;

public partial class License
{
    public int Id { get; set; }

    public string LicenseKey { get; set; } = null!;

    public int ProductId { get; set; }

    public int? UserId { get; set; }

    public int? OrderId { get; set; }

    public string? LicenseType { get; set; }

    public string? Status { get; set; }

    public DateTime? IssueDate { get; set; }

    public DateTime? ExpiryDate { get; set; }

    public int? MaxActivations { get; set; }

    public int? ActivationsCount { get; set; }

    public decimal? PriceVnd { get; set; }

    public decimal? PriceUsd { get; set; }

    public bool? IsManual { get; set; }

    public string? SendMailStatus { get; set; }

    public string? Notes { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<LicenseHistory> LicenseHistories { get; set; } = new List<LicenseHistory>();

    public virtual ICollection<LicenseHwBinding> LicenseHwBindings { get; set; } = new List<LicenseHwBinding>();

    public virtual Product Product { get; set; } = null!;

    public virtual User? User { get; set; }

    public virtual Order? Order { get; set; }
}
