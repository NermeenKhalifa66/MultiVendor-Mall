namespace E_Commerece_Mall.Models
{
    public class ShoppingCart
    {
        public int ShoppingCartId { get; set; }

        // ربط السلة بالمستخدم
        public string ApplicationUserId { get; set; }
        public ApplicationUser ApplicationUser { get; set; }

        public ICollection<CartItem> CartItems { get; set; }
    }
}
