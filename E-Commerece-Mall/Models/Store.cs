
using E_Commerece_Mall.Models;

public class Store
{
    public int StoreID { get; set; }
    public string Name { get; set; } = null!;
    public string? LogoURL { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }

    public string? OwnerID { get; set; }
    public ApplicationUser Owner { get; set; } = null!;

    public int? VendorID { get; set; }  // العلاقة الجديدة
    public Vendor? Vendor { get; set; }  // العلاقة الجديدة
    public string? PrimaryColor { get; set; }   // جديد
    public string? SecondaryColor { get; set; } // جديد

    public ICollection<Product> Products { get; set; } = new List<Product>();

    // Navigation property for keywords
    public ICollection<StoreKeyword> Keywords { get; set; } = new List<StoreKeyword>();
}
