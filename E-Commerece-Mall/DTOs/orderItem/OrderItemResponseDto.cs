
namespace E_Commerece_Mall.DTOs.orderItem
{
 
        public class OrderItemResponseDto
        {
            public int OrderItemID { get; set; }
            public int OrderID { get; set; }         // لربط العنصر بالطلب
            public int ProductID { get; set; }       // للتعرف على المنتج
            public string ProductName { get; set; } = string.Empty;
            public string ProductImageUrl { get; set; } = string.Empty;  // ← صورة المنتج
            public int Quantity { get; set; }
            public decimal PriceAtTime { get; set; }
            public string StoreName { get; set; } = string.Empty;         // ← اسم المتجر
        }
    }
