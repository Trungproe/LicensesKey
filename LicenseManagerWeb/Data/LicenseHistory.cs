using System;
using System.Collections.Generic;

namespace LicenseManagerWeb.Data;

public partial class LicenseHistory
{
    public long Id { get; set; }

    public int LicenseId { get; set; }

    public string Action { get; set; } = null!;

    public int? PerformedBy { get; set; }

    public DateTime? PerformedAt { get; set; }

    public string? Details { get; set; }

    public virtual License License { get; set; } = null!;

    public virtual User? PerformedByNavigation { get; set; }
}
