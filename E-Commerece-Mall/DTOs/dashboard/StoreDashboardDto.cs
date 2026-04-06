namespace E_Commerece_Mall.DTOs.dashboard
{
    public class StoreDashboardDto
    {
        public int StoreID { get; set; }
        public string Name { get; set; } = null!;
        public string? LogoURL { get; set; }
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; }
    }

}
