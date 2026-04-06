using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using E_Commerece_Mall.Models;

namespace E_Commerece_Mall.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Customer")]
    public class ShoppingCartController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ShoppingCartController(AppDbContext context)
        {
            _context = context;
        }

        private string GetUserId() =>
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        // 🛒 Get current user's cart
        [HttpGet]
        public async Task<IActionResult> GetMyCart()
        {
            var userId = GetUserId();
            if (userId == null)
                return Unauthorized();

            var cart = await _context.shoppingCarts
                .Include(c => c.CartItems)
                .ThenInclude(ci => ci.Product)
                .FirstOrDefaultAsync(c => c.ApplicationUserId == userId);

            if (cart == null)
                return Ok(new { message = "Cart is empty." });

            return Ok(cart);
        }

        // ➕ Add item to cart
        [HttpPost("add")]
        public async Task<IActionResult> AddToCart(int productId, int quantity)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            var cart = await _context.shoppingCarts
                .Include(c => c.CartItems)
                .FirstOrDefaultAsync(c => c.ApplicationUserId == userId);

            if (cart == null)
            {
                cart = new ShoppingCart
                {
                    ApplicationUserId = userId,
                    CartItems = new List<CartItem>()
                };
                _context.shoppingCarts.Add(cart);
            }

            var product = await _context.Products.FindAsync(productId);
            if (product == null)
                return NotFound("Product not found");

            var existingItem = cart.CartItems.FirstOrDefault(ci => ci.ProductId == productId);
            if (existingItem != null)
            {
                if (product.Quantity < quantity)
                    return BadRequest("Not enough stock available.");

                existingItem.Quantity += quantity;
            }
            else
            {
                cart.CartItems.Add(new CartItem
                {
                    ProductId = productId,
                    Quantity = quantity,
                    UnitPrice = product.Price
                });
            }

            await _context.SaveChangesAsync();
            return Ok(new { message = "Product added to cart." });
        }

        // 🗑️ Remove item from cart
        [HttpDelete("remove/{cartItemId}")]
        public async Task<IActionResult> RemoveFromCart(int cartItemId)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            var item = await _context.CartItems
                .Include(ci => ci.ShoppingCart)
                .FirstOrDefaultAsync(ci => ci.CartItemId == cartItemId && ci.ShoppingCart.ApplicationUserId == userId);

            if (item == null)
                return NotFound("Item not found");

            _context.CartItems.Remove(item);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Item removed from cart." });
        }

        // ✏️ Update item quantity
        [HttpPut("update")]
        public async Task<IActionResult> UpdateQuantity(int cartItemId, int newQuantity)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            var item = await _context.CartItems
                .Include(ci => ci.ShoppingCart)
                .FirstOrDefaultAsync(ci => ci.CartItemId == cartItemId && ci.ShoppingCart.ApplicationUserId == userId);

            if (item == null)
                return NotFound("Item not found");

            item.Quantity = newQuantity;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Item quantity updated." });
        }
    }
}
