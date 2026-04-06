namespace E_Commerece_Mall.Models
{
    public class Order
    {
        public int OrderID { get; set; }
        public DateTime OrderDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;

        public string UserID { get; set; } = string.Empty;  
        public ApplicationUser User { get; set; } = null!;  

        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}
