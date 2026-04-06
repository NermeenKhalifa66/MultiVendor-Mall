namespace E_Commerece_Mall.DTOs.commision
{
    public class CommissionDto
    {
        public int StoreID { get; set; }
        public string StoreName { get; set; } = string.Empty;
        public int TotalOrders { get; set; }
        public decimal TotalSales { get; set; }
        public decimal CommissionPercentage { get; set; } // e.g., 0.1 for 10%
        public decimal CommissionAmount { get; set; } // Calculated = TotalSales * CommissionPercentage
    }

}
