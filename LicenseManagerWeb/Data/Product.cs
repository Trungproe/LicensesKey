using System;
using System.Collections.Generic;

namespace LicenseManagerWeb.Data;

public partial class Product
{
    public int Id { get; set; }

    public string ProductCode { get; set; } = null!;

    public string ProductName { get; set; } = null!;

    public int? GroupId { get; set; }

    public string? ShortDescription { get; set; }

    public string? Description { get; set; }

    public decimal? PriceVnd { get; set; }

    public decimal? PriceUsd { get; set; }

    public string? Currency { get; set; }

    public string? Author { get; set; }

    public string? LatestVersion { get; set; }

    public DateOnly? FirstReleaseDate { get; set; }

    public DateTime? LastUpdateTime { get; set; }

    public bool? IsFree { get; set; }

    public string? Status { get; set; }

    public string? ProductMeta { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? ImageUrl { get; set; }

    public virtual ProductGroup? Group { get; set; }

    public virtual ICollection<License> Licenses { get; set; } = new List<License>();

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}
