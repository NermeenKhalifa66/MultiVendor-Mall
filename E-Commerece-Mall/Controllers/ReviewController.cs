using AutoMapper;
using E_Commerece_Mall.DTOs.Review;
using E_Commerece_Mall.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace E_Commerece_Mall.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Customer")]
    public class ReviewController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IMapper _mapper;

        public ReviewController(AppDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        [HttpPost("add")]
        public async Task<IActionResult> AddReview([FromBody] ReviewDto dto)
        {
            var userId = (User.FindFirstValue(ClaimTypes.NameIdentifier));

            // Check if user has ordered this product before
            bool hasOrdered = await _context.Orders
                .Include(o => o.OrderItems)
                .AnyAsync(o => o.UserID == userId && o.OrderItems.Any(oi => oi.ProductID == dto.ProductID));

            if (!hasOrdered)
                return BadRequest("You can only review products you've ordered.");

            var review = new Review
            {
                ProductID = dto.ProductID,
                UserID = userId,
                Rating = dto.Rating,
                Comment = dto.Comment,
                CreatedAt = DateTime.UtcNow
            };

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Review added successfully." });
        }

        [HttpGet("product/{productId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetReviewsByProduct(int productId)
        {
            var reviews = await _context.Reviews
                .Where(r => r.ProductID == productId)
                .Include(r => r.User)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            var response = _mapper.Map<List<ReviewResponseDto>>(reviews);
            return Ok(response);
        }

        [HttpDelete("{reviewId}")]
        public async Task<IActionResult> DeleteReview(int reviewId)
        {
            var userId = (User.FindFirstValue(ClaimTypes.NameIdentifier));
            var review = await _context.Reviews.FindAsync(reviewId);

            if (review == null)
                return NotFound("Review not found.");

            if (review.UserID != userId)
                return Unauthorized("You can only delete your own reviews.");

            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Review deleted successfully." });
        }

        [HttpGet("product-rating/{productId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetProductAverageRating(int productId)
        {
            var reviews = await _context.Reviews
                .Where(r => r.ProductID == productId)
                .ToListAsync();

            if (reviews.Count == 0)
                return Ok(new { productId, averageRating = 0, totalReviews = 0 });

            var average = reviews.Average(r => r.Rating);
            return Ok(new { productId, averageRating = Math.Round(average, 2), totalReviews = reviews.Count });
        }

    }
}
