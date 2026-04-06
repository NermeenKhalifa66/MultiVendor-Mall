using AutoMapper;
using E_Commerece_Mall.DTOs;
using E_Commerece_Mall.DTOs.Product;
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
  
    public class ProductsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IMapper _mapper;

        public ProductsController(AppDbContext context, UserManager<ApplicationUser> userManager, IMapper mapper)
        {
            _context = context;
            _userManager = userManager;
            _mapper = mapper;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var products = await _context.Products
                .Include(p => p.Offers)
                .Include(p => p.Store)
                .ToListAsync();
            var response = _mapper.Map<List<ProductResponseDto>>(products);
            return Ok(response);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var product = await _context.Products
                .Include(p => p.Offers)
                .Include(p => p.Store)
                .FirstOrDefaultAsync(p => p.ProductID == id);
            if (product == null)
                return NotFound("Product not found.");

            var response = _mapper.Map<ProductResponseDto>(product);
            return Ok(response);
        }

        [HttpGet("store/{id}")]
        public async Task<IActionResult> GetByStoreId(int id)
        {
            var products = await _context.Products
                .Include(p => p.Offers)
                .Include(p => p.Store)
                .Where(p => p.StoreID == id)
                .ToListAsync();

            var response = _mapper.Map<List<ProductResponseDto>>(products);
            return Ok(response);
        }

        [HttpPost]
        [Authorize(Roles = "Vendor")]
        public async Task<IActionResult> Create([FromBody] ProductDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized("User not found.");

            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerID == userId);
            if (store == null)
                return BadRequest("You don't own a store.");

            var product = _mapper.Map<Product>(dto);
            product.StoreID = store.StoreID;
            product.CreatedAt = DateTime.UtcNow;

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            var response = _mapper.Map<ProductResponseDto>(product);
            return Ok(new { message = "Product created successfully.", product = response });
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Vendor")]
        public async Task<IActionResult> Update(int id, [FromBody] ProductDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized("User not found.");

            var product = await _context.Products.Include(p => p.Store).FirstOrDefaultAsync(p => p.ProductID == id);
            if (product == null)
                return NotFound("Product not found.");

            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerID == userId);
            if (store == null || product.StoreID != store.StoreID)
                return Unauthorized("You can't update this product.");

            _mapper.Map(dto, product); // update fields using AutoMapper
            await _context.SaveChangesAsync();

            var response = _mapper.Map<ProductResponseDto>(product);
            return Ok(new { message = "Product updated successfully.", product = response });
        }

        [HttpDelete("{id}")]
        [Authorize]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized("User not found.");

            var product = await _context.Products.Include(p => p.Store).FirstOrDefaultAsync(p => p.ProductID == id);
            if (product == null)
                return NotFound("Product not found.");

            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerID == userId);
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return Unauthorized("User not found.");

            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");

            if ((store == null && !isAdmin) || (store != null && product.StoreID != store.StoreID && !isAdmin))
                return Unauthorized("You can't delete this product.");

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Product deleted successfully." });
        }
        [HttpPost("upload-image")]
        [Authorize(Roles = "Vendor")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadImage([FromForm] ProductImageUploadDto dto)
        {
            var file = dto.File;

            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded.");

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "products");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var imageUrl = $"{Request.Scheme}://{Request.Host}/uploads/products/{fileName}";

            return Ok(new { imageUrl });
        }

    }
}
