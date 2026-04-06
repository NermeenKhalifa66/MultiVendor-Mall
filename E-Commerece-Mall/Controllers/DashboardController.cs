//using E_Commerece_Mall.Models;

//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using System.Security.Claims;
//using E_Commerece_Mall.DTOs.dashboard;

//namespace E_Commerece_Mall.Controllers
//{
//    [Route("api/[controller]")]
//    [ApiController]
//    [Authorize(Roles = "Vendor")] // 🛡️ Vendor فقط
//    public class DashboardController : ControllerBase
//    {
//        private readonly AppDbContext _context;

//        public DashboardController(AppDbContext context)
//        {
//            _context = context;
//        }

//        // 📌 GET: /api/dashboard/my-store
//        [HttpGet("my-store")]
//        public async Task<ActionResult<StoreDashboardDto>> GetMyStore()
//        {
//            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

//            var store = await _context.Stores
//                .Where(s => s.OwnerID == userId)
//                .Select(s => new StoreDashboardDto
//                {
//                    StoreID = s.StoreID,
//                    Name = s.Name,
//                    LogoURL = s.LogoURL,
//                    Description = s.Description,
//                    CreatedAt = s.CreatedAt
//                })
//                .FirstOrDefaultAsync();

//            if (store == null)
//                return NotFound("You don't have a store yet.");

//            return store;
//        }

//        // 📌 GET: /api/dashboard/my-products
//        [HttpGet("my-products")]
//        public async Task<ActionResult<IEnumerable<ProductDashboardDto>>> GetMyProducts()
//        {
//            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

//            var products = await _context.Products
//                .Where(p => p.Store.OwnerID == userId)
//                .Select(p => new ProductDashboardDto
//                {
//                    ProductID = p.ProductID,
//                    Name = p.Name,
//                    Price = p.Price,
//                    Quantity = p.Quantity,
//                    CreatedAt = p.CreatedAt
//                })
//                .ToListAsync();

//            return products;
//        }

//        // 📌 GET: /api/dashboard/my-orders
//        [HttpGet("my-orders")]
//        public async Task<ActionResult<IEnumerable<OrderDashboardDto>>> GetMyOrders()
//        {
//            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

//            var orders = await _context.Orders
//                .Include(o => o.OrderItems)
//                    .ThenInclude(oi => oi.Product)
//                        .ThenInclude(p => p.Store)
//                .Where(o => o.OrderItems.Any(oi => oi.Product.Store.OwnerID == userId))
//                .Select(o => new OrderDashboardDto
//                {
//                    OrderID = o.OrderID,
//                    OrderDate = o.OrderDate,
//                    TotalAmount = o.TotalAmount,
//                    Status = o.Status,
//                    TotalProductsCount = o.OrderItems.Count(oi => oi.Product.Store.OwnerID == userId)
//                })
//                .ToListAsync();

//            return orders;
//        }
//    }
//}
