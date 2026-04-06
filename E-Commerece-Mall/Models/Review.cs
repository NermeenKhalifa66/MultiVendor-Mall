namespace E_Commerece_Mall.Models
{
    public class Review
    {
        public int ReviewID { get; set; }
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }

        public int ProductID { get; set; }
        public Product Product { get; set; } = null!;

        public string UserID { get; set; }
        public ApplicationUser User { get; set; } = null!;
    }
}
