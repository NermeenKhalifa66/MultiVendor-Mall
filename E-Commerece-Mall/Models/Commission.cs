namespace E_Commerece_Mall.Models
{

    public class Commission
    {
        public int CommissionID { get; set; }
        public int? VendorID { get; set; }
        public int? CategoryID { get; set; }
        public decimal Percentage { get; set; }
        public DateTime UpdatedAt { get; set; }
    }


}
