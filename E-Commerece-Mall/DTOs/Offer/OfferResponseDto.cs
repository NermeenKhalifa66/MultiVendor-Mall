namespace E_Commerece_Mall.DTOs.Offer
{
    public class OfferResponseDto
    {
        public int OfferID { get; set; }
        public decimal NewPrice { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public int ProductID { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal OriginalPrice { get; set; }
    }
}
