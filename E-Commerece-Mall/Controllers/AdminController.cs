using E_Commerece_Mall.DTOs.Admin;
using E_Commerece_Mall.DTOs.Order;
using E_Commerece_Mall.DTOs.orderItem;
using E_Commerece_Mall.DTOs.reportFilter;
using E_Commerece_Mall.DTOs.Store;
using E_Commerece_Mall.DTOs.vendor;
using E_Commerece_Mall.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace E_Commerece_Mall.Controllers
{
    [ApiController]
    [Route("api/admin")]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public AdminController(
            AppDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
        }
        #region store
        [HttpGet("stores/all")]
        public async Task<IActionResult> GetAllStores()
        {
            var stores = await _context.Stores
                .Include(s => s.Owner) // لو حابب تجيب صاحب المتجر (Vendor)
                .ToListAsync();

            return Ok(stores);
        }
        [HttpDelete("stores/{id}")]
        public async Task<IActionResult> DeleteStore(int id)
        {
            var store = await _context.Stores.FindAsync(id);
            if (store == null)
                return NotFound("Store not found");

            _context.Stores.Remove(store);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Store deleted successfully." });
        }
        [HttpPut("stores/{id}")]
        public async Task<IActionResult> UpdateStore(int id, [FromBody] StoreDto dto)
        {
            var store = await _context.Stores.FindAsync(id);
            if (store == null)
                return NotFound("Store not found");

            store.Name = dto.Name;
            store.LogoURL = dto.LogoURL;
            store.Description = dto.Description;
            store.PrimaryColor = dto.PrimaryColor;
            store.SecondaryColor = dto.SecondaryColor;
            //store.Keywords = dto.Keywords != null ? string.Join(",", dto.Keywords) : null;
            store.VendorID = dto.VendorID;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Store updated successfully", store });
        }

        #endregion
        #region Users Management

        [HttpGet("users/all")]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await _userManager.Users.ToListAsync();
            var result = new List<object>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                result.Add(new
                {
                    user.Id,
                    user.UserName,
                    user.Email,
                    user.PhoneNumber,
                    Roles = roles
                });
            }

            return Ok(result);
        }

        [HttpGet("users/{id}")]
        public async Task<IActionResult> GetUserById(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound("User not found.");

            var roles = await _userManager.GetRolesAsync(user);

            return Ok(new
            {
                user.Id,
                user.UserName,
                user.Email,
                user.PhoneNumber,
                Roles = roles
            });
        }

        [HttpPost("users/update-role")]
        public async Task<IActionResult> UpdateUserRole([FromBody] UpdateUserRoleDto dto)
        {
            var user = await _userManager.FindByIdAsync(dto.UserId);
            if (user == null) return NotFound("User not found.");

            var currentRoles = await _userManager.GetRolesAsync(user);
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, dto.NewRole);

            return Ok(new { message = $"User role updated to {dto.NewRole}" });
        }

        [HttpDelete("users/{id}")]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound("User not found.");

            await _userManager.DeleteAsync(user);
            return Ok(new { message = "User deleted successfully." });
        }

        [HttpPost("users/toggle-activation")]
        public async Task<IActionResult> ToggleUserActivation(string userId, bool isActive)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return NotFound("User not found.");

            user.IsActive = isActive;
            await _userManager.UpdateAsync(user);

            return Ok(new
            {
                message = $"User is now {(isActive ? "active" : "deactivated")}."
            });
        }

        #endregion

        #region Vendors Management

        [HttpGet("vendors")]
        public async Task<ActionResult<IEnumerable<Vendor>>> GetVendors()
        {
            return await _context.Vendors.ToListAsync();
        }

        [HttpPost("vendors/action")]
        public async Task<IActionResult> PerformVendorAction([FromBody] VendorActionRequestDto request)
        {
            var vendor = await _context.Vendors.FindAsync(request.VendorID);
            if (vendor == null)
                return NotFound("Vendor not found");

            switch (request.Action.ToLower())
            {
                case "approve":
                    vendor.IsVerified = true;
                    vendor.IsActive = true;
                    break;
                case "reject":
                    vendor.IsVerified = false;
                    break;
                case "suspend":
                    vendor.IsActive = false;
                    break;
                default:
                    return BadRequest("Invalid action");
            }

            await _context.SaveChangesAsync();
            return Ok(vendor);
        }

        #endregion

        #region Orders Management

        [HttpGet("orders/all")]
        public async Task<ActionResult<IEnumerable<OrderResponseDto>>> GetAllOrders()
        {
            var orders = await _context.Orders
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
                        ProductImageUrl = oi.Product.ImageURL,
                        Quantity = oi.Quantity,
                        PriceAtTime = oi.PriceAtTime
                    }).ToList()
                })
                .ToListAsync();

            return Ok(orders);
        }

        [HttpGet("orders/{id}")]
        public async Task<ActionResult<OrderResponseDto>> GetOrderById(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderID == id);

            if (order == null)
                return NotFound("Order not found");

            var dto = new OrderResponseDto
            {
                OrderID = order.OrderID,
                OrderDate = order.OrderDate,
                TotalAmount = order.TotalAmount,
                Status = order.Status,
                PaymentMethod = order.PaymentMethod,
                UserID = order.UserID,
                OrderItems = order.OrderItems.Select(oi => new OrderItemResponseDto
                {
                    ProductID = oi.ProductID,
                    ProductName = oi.Product.Name,
                    ProductImageUrl = oi.Product.ImageURL,
                    Quantity = oi.Quantity,
                    PriceAtTime = oi.PriceAtTime
                }).ToList()
            };

            return Ok(dto);
        }

        [HttpPut("orders/{id}/status")]
        public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] string newStatus)
        {
            if (string.IsNullOrWhiteSpace(newStatus))
                return BadRequest("Please provide a valid status");

            var order = await _context.Orders.FindAsync(id);
            if (order == null)
                return NotFound("Order not found");

            order.Status = newStatus;
            await _context.SaveChangesAsync();

            return Ok("Order status updated successfully");
        }

        [HttpDelete("orders/{id}")]
        public async Task<IActionResult> DeleteOrder(int id)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null)
                return NotFound("Order not found");

            _context.Orders.Remove(order);
            await _context.SaveChangesAsync();

            return Ok("Order deleted successfully");
        }

        [HttpGet("orders/{id}/grouped")]
        public async Task<ActionResult<List<AdminOrderGroupedBySellerDto>>> GetOrderGroupedBySeller(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                        .ThenInclude(p => p.Store)
                .FirstOrDefaultAsync(o => o.OrderID == id);

            if (order == null)
                return NotFound("Order not found");

            var grouped = order.OrderItems
                .Where(oi => oi.Product.Store != null)
                .GroupBy(oi => oi.Product.Store)
                .Select(group => new AdminOrderGroupedBySellerDto
                {
                    Seller = new SellerDto
                    {
                        Id = group.Key.StoreID,
                        Name = group.Key.Name,
                        Logo = group.Key.LogoURL
                    },
                    Products = group.Select(oi => new AdminOrderProductDto
                    {
                        Id = oi.ProductID,
                        Name = oi.Product.Name,
                        Image = oi.Product.ImageURL,
                        Price = oi.PriceAtTime,
                        Quantity = oi.Quantity
                    }).ToList()
                })
                .ToList();

            return Ok(grouped);
        }

        #endregion

        #region Products Management

        [HttpGet("products/all")]
        public async Task<IActionResult> GetAllProducts()
        {
            var products = await _context.Products
                .Include(p => p.Store)
                .ToListAsync();
            return Ok(products);
        }

        #endregion

        #region Reports & Analytics

        [HttpGet("reports/commissions/by-store")]
        public async Task<IActionResult> GetCommissionByStore()
        {
            var result = await _context.Stores
                .Select(s => new
                {
                    StoreID = s.StoreID,
                    StoreName = s.Name,
                    TotalSales = s.Products
                                  .SelectMany(p => p.OrderItems)
                                  .Sum(oi => oi.PriceAtTime * oi.Quantity),
                    CommissionAmount = s.Products
                                  .SelectMany(p => p.OrderItems)
                                  .Sum(oi => oi.PriceAtTime * oi.Quantity * 0.1m) // 10% commission
                })
                .ToListAsync();

            return Ok(result);
        }

        [HttpGet("reports/daily-sales")]
        public async Task<ActionResult<IEnumerable<DailySalesDto>>> GetDailySales()
        {
            var sales = await _context.Orders
                .GroupBy(o => o.OrderDate.Date)
                .Select(g => new DailySalesDto
                {
                    Date = g.Key,
                    TotalSales = g.Sum(o => o.TotalAmount)
                })
                .ToListAsync();

            return Ok(sales);
        }

        [HttpGet("reports/top-products")]
        public async Task<ActionResult<IEnumerable<TopProductDto>>> GetTopSellingProducts()
        {
            var products = await _context.OrderItems
                .GroupBy(oi => new { oi.ProductID, oi.Product.Name })
                .Select(g => new TopProductDto
                {
                    ProductID = g.Key.ProductID,
                    ProductName = g.Key.Name,
                    TotalSold = g.Sum(x => x.Quantity)
                })
                .OrderByDescending(p => p.TotalSold)
                .Take(10)
                .ToListAsync();

            return Ok(products);
        }

        #endregion

        #region Notifications

        [HttpPost("notifications/send")]
        public IActionResult SendNotification(string message)
        {
            // Just a simulation - no real notification system
            return Ok(new { message = $"Notification sent to all users: {message}" });
        }

        #endregion
    }

    public class UpdateUserRoleDto
    {
        public string UserId { get; set; } = string.Empty;
        public string NewRole { get; set; } = string.Empty;
    }
}