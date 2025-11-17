using System;
using System.Collections.Generic;

namespace LicenseManagerWeb.Data;

public partial class Notification
{
    public long Id { get; set; }

    public int UserId { get; set; }

    public string Title { get; set; } = null!;

    public string Message { get; set; } = null!;

    public string? Channel { get; set; }

    public string? Status { get; set; }

    public string? Metadata { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
