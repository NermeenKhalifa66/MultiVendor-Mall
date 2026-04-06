namespace E_Commerece_Mall.DTOs.Order
{
    public class OrderItemRequestDto
    {
        public int OrderID { get; set; }
        public int ProductID { get; set; }
        public int Quantity { get; set; }
        public decimal PriceAtTime { get; set; }
    }
}
