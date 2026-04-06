using AutoMapper;
using E_Commerece_Mall.DTOs.Offer;
using E_Commerece_Mall.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace E_Commerece_Mall.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OfferController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IMapper _mapper;

        public OfferController(AppDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        [HttpPost("add")]
        [Authorize(Roles = "Vendor")]
        public async Task<IActionResult> AddOffer([FromBody] OfferDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var product = await _context.Products
                .Include(p => p.Store)
                .FirstOrDefaultAsync(p => p.ProductID == dto.ProductID);

            if (product == null)
                return NotFound("Product not found.");

            if (product.Store.OwnerID != userId)
                return Unauthorized("You don't own this product.");

            var offer = _mapper.Map<Offer>(dto);
            _context.Offers.Add(offer);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Offer added successfully." });
        }

        [HttpPut("update/{offerId}")]
        [Authorize(Roles = "Vendor")]
        public async Task<IActionResult> UpdateOffer(int offerId, [FromBody] OfferDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var offer = await _context.Offers
                .Include(o => o.Product)
                .ThenInclude(p => p.Store)
                .FirstOrDefaultAsync(o => o.OfferID == offerId);

            if (offer == null)
                return NotFound("Offer not found.");

            if (offer.Product.Store.OwnerID != userId)
                return Unauthorized("You can't edit this offer.");

            offer.NewPrice = dto.NewPrice;
            offer.StartDate = dto.StartDate;
            offer.EndDate = dto.EndDate;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Offer updated successfully." });
        }

        [HttpDelete("delete/{offerId}")]
        [Authorize(Roles = "Vendor,Admin")]
        public async Task<IActionResult> DeleteOffer(int offerId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var offer = await _context.Offers
                .Include(o => o.Product)
                .ThenInclude(p => p.Store)
                .FirstOrDefaultAsync(o => o.OfferID == offerId);

            if (offer == null)
                return NotFound("Offer not found.");

            var isOwner = offer.Product.Store.OwnerID == userId;
            var isAdmin = User.IsInRole("Admin");

            if (!isOwner && !isAdmin)
                return Unauthorized("You can't delete this offer.");

            _context.Offers.Remove(offer);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Offer deleted successfully." });
        }

        [HttpGet("product/{productId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetOffersByProduct(int productId)
        {
            var offers = await _context.Offers
                .Include(o => o.Product)
                .Where(o => o.ProductID == productId)
                .OrderByDescending(o => o.StartDate)
                .ToListAsync();

            var response = _mapper.Map<List<OfferResponseDto>>(offers);
            return Ok(response);
        }

        [HttpGet("active")]
        [AllowAnonymous]
        public async Task<IActionResult> GetActiveOffers()
        {
            var now = DateTime.UtcNow;
            var offers = await _context.Offers
                .Include(o => o.Product)
                .Where(o => o.StartDate <= now && o.EndDate >= now)
                .OrderBy(o => o.EndDate)
                .ToListAsync();

            var response = _mapper.Map<List<OfferResponseDto>>(offers);
            return Ok(response);
        }

        [HttpGet("active/product/{productId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetActiveOfferForProduct(int productId)
        {
            var now = DateTime.UtcNow;
            var offer = await _context.Offers
                .Include(o => o.Product)
                .FirstOrDefaultAsync(o => o.ProductID == productId && o.StartDate <= now && o.EndDate >= now);

            if (offer == null)
                return Ok(null);

            var response = _mapper.Map<OfferResponseDto>(offer);
            return Ok(response);
        }
    }
}
