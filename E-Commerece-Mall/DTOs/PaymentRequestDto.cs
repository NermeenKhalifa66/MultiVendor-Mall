namespace E_Commerece_Mall.DTOs
{
    public class PaymentRequestDto
    {
        public decimal Amount { get; set; }
        public List<int> ProductIds { get; set; } = new List<int>();
    }

    public class PaymentConfirmationDto
    {
        public string PaymentIntentId { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }
}