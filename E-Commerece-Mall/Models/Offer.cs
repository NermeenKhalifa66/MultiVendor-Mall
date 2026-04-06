namespace E_Commerece_Mall.Models
{
    public class Offer
    {
        public int OfferID { get; set; }
        public decimal NewPrice { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public int ProductID { get; set; }
        public Product Product { get; set; } = null!;
    }
}
