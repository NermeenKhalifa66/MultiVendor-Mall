using E_Commerece_Mall.DTOs;
using E_Commerece_Mall.DTOs.Store;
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
    public class StoresController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public StoresController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ✅ Get All Stores
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var stores = await _context.Stores
                .Include(s => s.Owner)
                .Include(s => s.Keywords)
                .ToListAsync();

            var result = stores.Select(s => new StoreResponseDto
            {
                StoreID = s.StoreID,
                Name = s.Name,
                LogoURL = s.LogoURL ?? string.Empty,
                Description = s.Description,
                CreatedAt = s.CreatedAt,
                OwnerID = s.OwnerID ?? string.Empty,
                OwnerEmail = s.Owner?.Email ?? string.Empty,
                PrimaryColor = s.PrimaryColor,
                SecondaryColor = s.SecondaryColor
            }).ToList();

            return Ok(result);
        }

        // ✅ Get Store by ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var store = await _context.Stores
                .Include(s => s.Owner)
                .FirstOrDefaultAsync(s => s.StoreID == id);

            if (store == null)
                return NotFound("Store not found");

            var result = new StoreResponseDto
            {
                StoreID = store.StoreID,
                Name = store.Name,
                LogoURL = store.LogoURL ?? string.Empty,
                Description = store.Description,
                CreatedAt = store.CreatedAt,
                OwnerID = store.OwnerID ?? string.Empty,
                OwnerEmail = store.Owner?.Email ?? string.Empty,
                PrimaryColor = store.PrimaryColor,
                SecondaryColor = store.SecondaryColor,
                Keywords = store.Keywords.Select(k => k.Keyword).ToList()
            };

            return Ok(result);
        }

        // ✅ Create New Store (with color support)

        [Authorize(Roles = "Vendor")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] StoreDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return Unauthorized();

            // ✅ تحقق من حالة البائع
            var vendor = await _context.Vendors.FirstOrDefaultAsync(v => v.UserID == userId);
            if (vendor == null || !vendor.IsVerified || !vendor.IsActive)
                return Forbid("Your account must be approved and active by the admin before creating a store.");

            var existingStore = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerID == userId);
            if (existingStore != null)
                return BadRequest("You already have a store. Please use the update endpoint to modify it.");

            var store = new Store
            {
                Name = dto.Name,
                Description = dto.Description,
                LogoURL = dto.LogoURL,
                PrimaryColor = dto.PrimaryColor,
                SecondaryColor = dto.SecondaryColor,
                OwnerID = userId,
                CreatedAt = DateTime.UtcNow
            };

            if (dto.Keywords != null && dto.Keywords.Any())
            {
                foreach (var keyword in dto.Keywords)
                {
                    store.Keywords.Add(new StoreKeyword { Keyword = keyword });
                }
            }

            _context.Stores.Add(store);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Store created successfully", store });
        }


        // ✅ Update Store
        [Authorize(Roles = "Vendor")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateStore(int id, [FromBody] StoreDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var store = await _context.Stores.FirstOrDefaultAsync(s => s.StoreID == id);
            if (store == null) return NotFound("Store not found.");

            if (store.OwnerID != userId)
                return Unauthorized("You can't update this store.");

            store.Name = dto.Name;
            store.Description = dto.Description;
            store.LogoURL = dto.LogoURL;
            store.PrimaryColor = dto.PrimaryColor;
            store.SecondaryColor = dto.SecondaryColor;

            // Update keywords
            var existingKeywords = await _context.StoreKeywords.Where(k => k.StoreID == store.StoreID).ToListAsync();
            _context.StoreKeywords.RemoveRange(existingKeywords);
            if (dto.Keywords != null && dto.Keywords.Any())
            {
                foreach (var keyword in dto.Keywords)
                {
                    store.Keywords.Add(new StoreKeyword { Keyword = keyword });
                }
            }

            await _context.SaveChangesAsync();
            return Ok(new { message = "Store updated successfully", store });
        }

        // ✅ Delete Store
        [Authorize]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var store = await _context.Stores.FirstOrDefaultAsync(s => s.StoreID == id);
            if (store == null) return NotFound("Store not found.");

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return Unauthorized();

            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
            if (store.OwnerID != userId && !isAdmin)
                return Unauthorized("You can't delete this store.");

            _context.Stores.Remove(store);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Store deleted successfully" });
        }
        [HttpGet("{id}/owner-id")]
        public async Task<IActionResult> GetStoreOwnerId(int id)
        {
            var store = await _context.Stores
                .Include(s => s.Owner)
                .FirstOrDefaultAsync(s => s.StoreID == id);

            if (store == null)
                return NotFound("Store not found");

            return Ok(new
            {
                StoreID = store.StoreID,
                OwnerID = store.OwnerID,
                OwnerEmail = store.Owner?.Email
            });
        }


        // Search stores by keyword
        [HttpGet("search-by-keyword")]
        public async Task<IActionResult> SearchStoresByKeyword([FromQuery] string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
                return BadRequest("Keyword is required.");

            var stores = await _context.Stores
                .Include(s => s.Owner)
                .Include(s => s.Keywords)
                .Where(s => s.Keywords.Any(k => k.Keyword.ToLower().Contains(keyword.ToLower())))
                .ToListAsync();

            var result = stores.Select(s => new StoreResponseDto
            {
                StoreID = s.StoreID,
                Name = s.Name,
                LogoURL = s.LogoURL ?? string.Empty,
                Description = s.Description,
                CreatedAt = s.CreatedAt,
                OwnerID = s.OwnerID ?? string.Empty,
                OwnerEmail = s.Owner?.Email ?? string.Empty,
                PrimaryColor = s.PrimaryColor,
                SecondaryColor = s.SecondaryColor,
                Keywords = s.Keywords.Select(k => k.Keyword).ToList()
            }).ToList();

            return Ok(result);
        }
        [HttpPost("upload-logo")]
        [Authorize(Roles = "Vendor")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadLogo([FromForm] LogoUploadDto dto)
        {
            var file = dto.File;

            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded.");

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "store-logos");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var logoUrl = $"{Request.Scheme}://{Request.Host}/uploads/store-logos/{fileName}";

            return Ok(new { logoUrl });
        }

    }
}