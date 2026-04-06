namespace E_Commerece_Mall.DTOs.Store
{
    public class StoreResponseDto
    {
        public int StoreID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string LogoURL { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; }
        public string OwnerID { get; set; } = string.Empty; 
        public string OwnerEmail { get; set; } = string.Empty;
        public string? PrimaryColor { get; set; }
        public string? SecondaryColor { get; set; }
        public List<string>? Keywords { get; set; }
    }
}
