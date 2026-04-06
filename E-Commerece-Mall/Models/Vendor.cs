using E_Commerece_Mall.Models;

public class Vendor
{
    public int VendorID { get; set; }
    public string StoreName { get; set; }
    public string OwnerName { get; set; }
    public string Email { get; set; }
    public string PhoneNumber { get; set; }
    public bool IsVerified { get; set; }
    public bool IsActive { get; set; }
    public string? StripeAccountId { get; set; }
    public DateTime CreatedAt { get; set; }

    // Add User Relationship
    public string UserID { get; set; }         
    public ApplicationUser User { get; set; }  
}
