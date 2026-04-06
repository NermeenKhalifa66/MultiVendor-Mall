namespace E_Commerece_Mall.DTOs.dashboard
{
    public class OrderDashboardDto
    {
        public int OrderID { get; set; }
        public DateTime OrderDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public int TotalProductsCount { get; set; }
    }

}
