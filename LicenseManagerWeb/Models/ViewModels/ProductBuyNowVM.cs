namespace LicenseManagerWeb.ViewModels
{
    public class ProductBuyNowVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string ShortDescription { get; set; } = "";
        public string ImageUrl { get; set; } = "";
        public decimal Price { get; set; }
    }
}
