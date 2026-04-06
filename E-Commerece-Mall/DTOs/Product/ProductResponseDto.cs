namespace E_Commerece_Mall.DTOs.Product
{
    public class ProductResponseDto
    {
        public int ProductID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ImageURL { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public decimal? Discount { get; set; }
        public string StoreName { get; set; } = string.Empty;
    }
}
