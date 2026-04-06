namespace E_Commerece_Mall.DTOs.Order
{
    public class OrderDto
    {
        public string PaymentMethod { get; set; }
        public decimal TotalAmount { get; set; }
        public List<OrderItemRequestDto> Items { get; set; }
    }
}
