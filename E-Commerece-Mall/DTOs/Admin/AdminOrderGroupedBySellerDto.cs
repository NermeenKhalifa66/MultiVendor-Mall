namespace E_Commerece_Mall.DTOs.Admin
{
    public class AdminOrderGroupedBySellerDto
    {
        public SellerDto Seller { get; set; } = null!;
        public List<AdminOrderProductDto> Products { get; set; } = new();
    }


  

}
