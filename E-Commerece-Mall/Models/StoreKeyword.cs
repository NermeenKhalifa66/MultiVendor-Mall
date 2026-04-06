namespace E_Commerece_Mall.Models
{
    public class StoreKeyword
    {
        public int StoreKeywordId { get; set; }
        public string Keyword { get; set; } = null!;

        // Foreign key to Store
        public int StoreID { get; set; }
        public Store Store { get; set; } = null!;
    }
}
