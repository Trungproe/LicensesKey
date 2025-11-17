using System;
using System.Collections.Generic;

namespace LicenseManagerWeb.Data;

public partial class LicenseHwBinding
{
    public int Id { get; set; }

    public int LicenseId { get; set; }

    public string HardwareId { get; set; } = null!;

    public DateTime? BoundAt { get; set; }

    public DateTime? UnboundAt { get; set; }

    public bool? IsActive { get; set; }

    public string? Notes { get; set; }

    public virtual License License { get; set; } = null!;
}
