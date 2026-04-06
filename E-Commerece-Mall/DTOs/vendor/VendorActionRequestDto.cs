namespace E_Commerece_Mall.DTOs.vendor
{
    public class VendorActionRequestDto
    {
        public int VendorID { get; set; }
        public string Action { get; set; } // Approve, Reject, Suspend
    }

}
