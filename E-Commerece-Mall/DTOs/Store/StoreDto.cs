namespace E_Commerece_Mall.DTOs.Store
{
    public class StoreDto
    {
        public string Name { get; set; } = string.Empty;
        public string LogoURL { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? PrimaryColor { get; set; }
        public string? SecondaryColor { get; set; }
        public List<string>? Keywords { get; set; }

        public int VendorID { get; set; }  
    }

}
