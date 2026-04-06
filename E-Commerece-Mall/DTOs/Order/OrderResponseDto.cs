using E_Commerece_Mall.DTOs.Order;
using E_Commerece_Mall.DTOs.orderItem;

namespace E_Commerece_Mall.DTOs.Order
{
    public class OrderResponseDto
    {
        public int OrderID { get; set; }
        public DateTime OrderDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;

        public string UserID { get; set; } = string.Empty;

        public List<OrderItemResponseDto> OrderItems { get; set; } = new();
    }
}
