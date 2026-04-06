namespace E_Commerece_Mall.DTOs.reportFilter
{
    public class ReportFilterRequestDto
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string ReportType { get; set; } // "TopSelling", "DailySales", "PendingOrders"
    }

}
