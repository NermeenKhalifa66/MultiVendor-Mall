using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using E_Commerece_Mall.Models;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using E_Commerece_Mall.DTOs.Order;
using E_Commerece_Mall.DTOs.Review;
using E_Commerece_Mall.DTOs.orderItem;

namespace E_Commerece_Mall.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Customer")]
    public class CustomerController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CustomerController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // 1. عرض الطلبات الخاصة بالمستخدم
        [HttpGet("my-orders")]
        public async Task<IActionResult> GetMyOrders()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                return Unauthorized();

            var orders = await _context.Orders
                .Where(o => o.UserID == userId)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .Select(o => new OrderResponseDto
                {
                    OrderID = o.OrderID,
                    OrderDate = o.OrderDate,
                    TotalAmount = o.TotalAmount,
                    Status = o.Status,
                    PaymentMethod = o.PaymentMethod,
                    UserID = o.UserID,
                    OrderItems = o.OrderItems.Select(oi => new OrderItemResponseDto
                    {
                        ProductID = oi.ProductID,
                        ProductName = oi.Product.Name,
                        Quantity = oi.Quantity,
                        PriceAtTime = oi.PriceAtTime
                    }).ToList()
                })
                .ToListAsync();

            return Ok(orders);
        }

        // 2. إنشاء طلب جديد
        [HttpPost("place-order")]
        public async Task<IActionResult> PlaceOrder([FromBody] OrderDto orderDto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                return Unauthorized();

            // اجلب قائمة ال ProductIDs من الطلب
            var productIds = orderDto.Items.Select(i => i.ProductID).Distinct().ToList();

            // تحقق من وجود كل ال Products في قاعدة البيانات
            var existingProducts = await _context.Products
                .Where(p => productIds.Contains(p.ProductID))
                .Select(p => p.ProductID)
                .ToListAsync();

            // تحقق إذا كان هناك أي ProductID غير موجود
            var missingProducts = productIds.Except(existingProducts).ToList();

            if (missingProducts.Any())
            {
                return BadRequest(new { message = $"Some products are invalid: {string.Join(", ", missingProducts)}" });
            }

            var order = new Order
            {
                UserID = userId,
                OrderDate = DateTime.Now,
                Status = "Pending",
                PaymentMethod = orderDto.PaymentMethod,
                TotalAmount = orderDto.TotalAmount,
                OrderItems = orderDto.Items.Select(item => new OrderItem
                {
                    ProductID = item.ProductID,
                    Quantity = item.Quantity,
                    PriceAtTime = item.PriceAtTime
                }).ToList()
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Order placed successfully." });
        }


        // 3. إضافة تقييم
        [HttpPost("add-review")]
        public async Task<IActionResult> AddReview([FromBody] ReviewDto reviewDto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var hasPurchased = await _context.OrderItems
                .Include(oi => oi.Order)
                .AnyAsync(oi => oi.ProductID == reviewDto.ProductID && oi.Order.UserID == userId);

            if (!hasPurchased)
                return BadRequest("You can only review products you have purchased.");

            var alreadyReviewed = await _context.Reviews
                .AnyAsync(r => r.ProductID == reviewDto.ProductID && r.UserID == userId);

            if (alreadyReviewed)
                return BadRequest("You have already reviewed this product.");

            var review = new Review
            {
                ProductID = reviewDto.ProductID,
                UserID = userId,
                Rating = reviewDto.Rating,
                Comment = reviewDto.Comment,
                CreatedAt = DateTime.Now
            };

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Review added successfully." });
        }

        // 4. تعديل التقييم
        [HttpPut("update-review/{reviewId}")]
        public async Task<IActionResult> UpdateReview(int reviewId, [FromBody] ReviewDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var review = await _context.Reviews.FindAsync(reviewId);

            if (review == null) return NotFound("Review not found.");
            if (review.UserID != userId) return Unauthorized("You can only update your own review.");

            review.Rating = dto.Rating;
            review.Comment = dto.Comment;
            review.CreatedAt = DateTime.Now;

            await _context.SaveChangesAsync();
            return Ok(new { message = "Review updated successfully." });
        }

        // 5. حذف التقييم
        [HttpDelete("delete-review/{reviewId}")]
        public async Task<IActionResult> DeleteReview(int reviewId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var review = await _context.Reviews.FindAsync(reviewId);

            if (review == null) return NotFound("Review not found.");
            if (review.UserID != userId) return Unauthorized("You can only delete your own review.");

            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Review deleted successfully." });
        }

        // 6. عرض التقييمات حسب المنتج
        [HttpGet("product-reviews/{productId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetReviewsByProduct(int productId)
        {
            var reviews = await _context.Reviews
                .Include(r => r.User)
                .Where(r => r.ProductID == productId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new ReviewResponseDto
                {
                    ReviewID = r.ReviewID,
                    ProductID = r.ProductID,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt,
                    CustomerName = r.User.UserName
                })
                .ToListAsync();

            return Ok(reviews);
        }

        // 7. عرض متوسط تقييم المنتج
        [HttpGet("product-rating/{productId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAverageRating(int productId)
        {
            var reviews = await _context.Reviews
                .Where(r => r.ProductID == productId)
                .ToListAsync();

            if (!reviews.Any())
            {
                return Ok(new
                {
                    productId,
                    averageRating = 0,
                    totalReviews = 0
                });
            }

            var average = reviews.Average(r => r.Rating);

            return Ok(new
            {
                productId,
                averageRating = Math.Round(average, 2),
                totalReviews = reviews.Count
            });
        }
    }
}
