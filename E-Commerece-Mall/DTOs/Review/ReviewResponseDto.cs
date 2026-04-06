namespace E_Commerece_Mall.DTOs.Review
{
    public class ReviewResponseDto
    {
        public int ReviewID { get; set; }
        public int ProductID { get; set; }
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }

        public string CustomerName { get; set; }
    }
}
