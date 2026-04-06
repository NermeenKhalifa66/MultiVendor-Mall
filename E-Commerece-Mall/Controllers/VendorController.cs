using Microsoft.AspNetCore.Authorization;
using ProductModel = E_Commerece_Mall.Models.Product;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stripe;
using System.Security.Claims;
using E_Commerece_Mall.Models;
using E_Commerece_Mall.DTOs.Product;
using E_Commerece_Mall.DTOs.Store;
using E_Commerece_Mall.DTOs.Offer;
using AutoMapper;
using E_Commerece_Mall.DTOs;

namespace E_Commerece_Mall.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Vendor")]
    public class VendorController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly IMapper _mapper;

        public VendorController(UserManager<ApplicationUser> userManager, AppDbContext context, IWebHostEnvironment env, IMapper mapper)
        {
            _userManager = userManager;
            _context = context;
            _env = env;
            _mapper = mapper;
        }

        // == STORE METHODS ==

        [HttpGet("my-store")]
        public async Task<IActionResult> GetMyStore()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var store = await _context.Stores
                .Include(s => s.Keywords)
                .FirstOrDefaultAsync(s => s.OwnerID == userId);

            if (store == null) return NotFound("Store not found.");

            return Ok(new
            {
                store.StoreID,
                store.Name,
                store.Description,
                store.LogoURL,
                store.PrimaryColor,
                store.SecondaryColor,
                Keywords = store.Keywords?.Select(k => k.Keyword).ToList(),
                store.CreatedAt
            });
        }

        // == PRODUCT METHODS ==

        [HttpGet("products")]
        public async Task<IActionResult> GetMyProducts()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerID == userId);
            if (store == null) return NotFound("Store not found.");

            var products = await _context.Products
                .Include(p => p.Offers)
                .Include(p => p.Store)
                .Where(p => p.StoreID == store.StoreID)
                .ToListAsync();

            var response = _mapper.Map<List<ProductResponseDto>>(products);
            return Ok(response);
        }

        [HttpGet("products/{id}")]
        public async Task<IActionResult> GetProductById(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerID == userId);
            if (store == null) return NotFound("Store not found.");

            var product = await _context.Products
                .Include(p => p.Offers)
                .Include(p => p.Store)
                .FirstOrDefaultAsync(p => p.ProductID == id && p.StoreID == store.StoreID);

            if (product == null)
                return NotFound("Product not found.");

            var response = _mapper.Map<ProductResponseDto>(product);
            return Ok(response);
        }

        [HttpPost("products")]
        public async Task<IActionResult> CreateProduct([FromBody] ProductDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized("User not found.");

            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerID == userId);
            if (store == null)
                return BadRequest("You don't own a store.");

            var product = _mapper.Map<ProductModel>(dto);
            product.StoreID = store.StoreID;
            product.CreatedAt = DateTime.UtcNow;

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            var response = _mapper.Map<ProductResponseDto>(product);
            return Ok(new { message = "Product created successfully.", product = response });
        }

        [HttpPut("products/{id}")]
        public async Task<IActionResult> UpdateProduct(int id, [FromBody] ProductDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized("User not found.");

            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerID == userId);
            if (store == null)
                return BadRequest("You don't own a store.");

            var product = await _context.Products
                .Include(p => p.Store)
                .FirstOrDefaultAsync(p => p.ProductID == id && p.StoreID == store.StoreID);

            if (product == null)
                return NotFound("Product not found.");

            _mapper.Map(dto, product); // update fields using AutoMapper
            await _context.SaveChangesAsync();

            var response = _mapper.Map<ProductResponseDto>(product);
            return Ok(new { message = "Product updated successfully.", product = response });
        }

        [HttpDelete("products/{id}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized("User not found.");

            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerID == userId);
            if (store == null)
                return BadRequest("You don't own a store.");

            var product = await _context.Products
                .Include(p => p.Store)
                .FirstOrDefaultAsync(p => p.ProductID == id && p.StoreID == store.StoreID);

            if (product == null)
                return NotFound("Product not found.");

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Product deleted successfully." });
        }

        [HttpPost("products/upload-image")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadProductImage([FromForm] ProductImageUploadDto dto)
        {
            try
            {
                Console.WriteLine("Received upload request. Content-Type: " + Request.ContentType);
                if (dto == null || dto.File == null || dto.File.Length == 0)
                {
                    Console.WriteLine("No file uploaded or file is empty.");
                    return BadRequest(new { message = "No file uploaded or file is empty." });
                }

                var validExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                var extension = Path.GetExtension(dto.File.FileName).ToLower();
                if (!validExtensions.Contains(extension))
                {
                    Console.WriteLine($"Invalid file type: {extension}");
                    return BadRequest(new { message = "Invalid file type. Only JPG, PNG, and GIF are allowed." });
                }

                if (dto.File.Length > 5 * 1024 * 1024)
                {
                    Console.WriteLine($"File size too large: {dto.File.Length} bytes");
                    return BadRequest(new { message = "File size exceeds 5MB limit." });
                }

                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "products");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                    Console.WriteLine($"Created uploads folder: {uploadsFolder}");
                }

                var fileName = Guid.NewGuid().ToString() + extension;
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await dto.File.CopyToAsync(stream);
                }

                var imageUrl = $"{Request.Scheme}://{Request.Host}/uploads/products/{fileName}";
                Console.WriteLine($"Image uploaded successfully: {imageUrl}");
                return Ok(new { imageUrl });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error uploading image: {ex.Message}");
                return StatusCode(500, new { message = $"Failed to upload image: {ex.Message}" });
            }
        }

        public class ProductImageUploadDto
        {
            public IFormFile File { get; set; }
        }

        // == ORDER METHODS ==

        [HttpGet("orders")]
        public async Task<IActionResult> GetMyOrders()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerID == userId);
            if (store == null) return NotFound("Store not found.");

            var orders = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems).ThenInclude(oi => oi.Product)
                .Where(o => o.OrderItems.Any(oi => oi.Product.StoreID == store.StoreID))
                .Select(o => new
                {
                    o.OrderID,
                    o.OrderDate,
                    o.Status,
                    o.TotalAmount,
                    o.PaymentMethod,
                    Customer = o.User.UserName,
                    Items = o.OrderItems
                        .Where(oi => oi.Product.StoreID == store.StoreID)
                        .Select(oi => new
                        {
                            oi.Product.Name,
                            oi.Quantity,
                            oi.PriceAtTime
                        }).ToList()
                }).ToListAsync();

            return Ok(orders);
        }

        [HttpPut("orders/{orderId}/status")]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, [FromBody] string newStatus)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null) return NotFound("Order not found.");

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerID == userId);
            if (store == null) return Unauthorized("You don't have access to this store.");

            bool hasProductInStore = await _context.OrderItems
                .AnyAsync(oi => oi.OrderID == orderId && oi.Product.StoreID == store.StoreID);
            if (!hasProductInStore) return Unauthorized("You cannot update this order.");

            var allowedStatuses = new List<string> { "Pending", "Processing", "Delivered", "Cancelled" };
            if (!allowedStatuses.Contains(newStatus))
            {
                return BadRequest("Invalid order status or shipping status not supported.");
            }

            order.Status = newStatus;

            if (newStatus == "Delivered")
            {
                await UpdateProductQuantitiesOnOrder(orderId);
            }

            await _context.SaveChangesAsync();

            return Ok(new { message = "Order status updated successfully." });
        }

        // == OFFER METHODS ==

        [HttpPost("offers")]
        public async Task<IActionResult> AddOffer([FromBody] OfferDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerID == userId);
            if (store == null) return Unauthorized("Store not found.");

            var product = await _context.Products
                .Include(p => p.Offers)
                .FirstOrDefaultAsync(p => p.ProductID == dto.ProductID && p.StoreID == store.StoreID);
            if (product == null) return Unauthorized("This product does not belong to your store.");

            var now = DateTime.UtcNow;
            if (product.Offers.Any(o => o.StartDate <= now && o.EndDate >= now))
            {
                return BadRequest("This product already has an active offer.");
            }

            var offer = new Offer
            {
                ProductID = dto.ProductID,
                NewPrice = dto.NewPrice,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate
            };

            _context.Offers.Add(offer);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Offer added successfully." });
        }

        [HttpDelete("offers/{offerId}")]
        public async Task<IActionResult> DeleteOffer(int offerId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerID == userId);
            if (store == null) return Unauthorized("Store not found.");

            var offer = await _context.Offers
                .Include(o => o.Product)
                .FirstOrDefaultAsync(o => o.OfferID == offerId && o.Product.StoreID == store.StoreID);

            if (offer == null) return Unauthorized("Offer not found or doesn't belong to your store.");

            _context.Offers.Remove(offer);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Offer deleted successfully." });
        }

        // == STRIPE METHODS ==

        [HttpPost("stripe-account/{vendorId}")]
        public async Task<IActionResult> CreateStripeAccount(int vendorId)
        {
            var vendor = await _context.Vendors.FindAsync(vendorId);
            if (vendor == null)
                return NotFound();

            var options = new AccountCreateOptions
            {
                Type = "express",
                Country = "EG",
                Email = vendor.Email,
                Capabilities = new AccountCapabilitiesOptions
                {
                    Transfers = new AccountCapabilitiesTransfersOptions { Requested = true }
                }
            };

            var service = new AccountService();
            var account = await service.CreateAsync(options);

            vendor.StripeAccountId = account.Id;
            await _context.SaveChangesAsync();

            var accountLinkOptions = new AccountLinkCreateOptions
            {
                Account = account.Id,
                RefreshUrl = "http://localhost:5110/reauth",
                ReturnUrl = "http://localhost:5110/dashboard",
                Type = "account_onboarding"
            };

            var accountLinkService = new AccountLinkService();
            var accountLink = await accountLinkService.CreateAsync(accountLinkOptions);

            return Ok(new { url = accountLink.Url });
        }

        // == PRIVATE HELPER METHODS ==

        private async Task UpdateProductQuantitiesOnOrder(int orderId)
        {
            var orderItems = await _context.OrderItems
                .Include(oi => oi.Product)
                .Where(oi => oi.OrderID == orderId)
                .ToListAsync();

            foreach (var item in orderItems)
            {
                if (item.Product != null)
                {
                    item.Product.Quantity -= item.Quantity;
                    if (item.Product.Quantity < 0) item.Product.Quantity = 0;
                }
            }

            await _context.SaveChangesAsync();
        }
    }
}