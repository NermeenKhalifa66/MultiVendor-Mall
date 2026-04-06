namespace E_Commerece_Mall.DTOs.dashboard
{
    public class ProductDashboardDto
    {
        public int ProductID { get; set; }
        public string Name { get; set; } = null!;
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public DateTime CreatedAt { get; set; }
    }

}
