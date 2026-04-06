using AutoMapper;
using E_Commerece_Mall.DTOs.Order;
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
    public class OrderController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IMapper _mapper;

        public OrderController(AppDbContext context, UserManager<ApplicationUser> userManager, IMapper mapper)
        {
            _context = context;
            _userManager = userManager;
            _mapper = mapper;
        }

        [HttpPost("create")]
        public async Task<IActionResult> CreateOrder([FromBody] List<OrderItemRequestDto> items)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (items == null || items.Count == 0)
                return BadRequest("Order must contain at least one item.");

            var orderItems = new List<OrderItem>();
            decimal total = 0;

            foreach (var item in items)
            {
                var product = await _context.Products.FindAsync(item.ProductID);
                if (product == null)
                    return BadRequest($"Product with ID {item.ProductID} not found.");

                if (product.Quantity < item.Quantity)
                    return BadRequest($"Not enough quantity for product {product.Name}.");

                product.Quantity -= item.Quantity;

                var price = product.Price * item.Quantity;
                total += price;

                orderItems.Add(new OrderItem
                {
                    ProductID = product.ProductID,
                    Quantity = item.Quantity,
                    PriceAtTime = product.Price
                });
            }

            var order = new Order
            {
                UserID = userId,
                OrderDate = DateTime.UtcNow,
                TotalAmount = total,
                Status = "Pending",
                PaymentMethod = "Cash on Delivery",
                OrderItems = orderItems
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Order created successfully.", orderId = order.OrderID });
        }

        [HttpGet("my-orders")]
        public async Task<IActionResult> GetMyOrders()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .Where(o => o.UserID == userId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            var response = _mapper.Map<List<OrderResponseDto>>(orders);
            return Ok(response);
        }
        [HttpGet("my-orders-grouped")]
        [Authorize(Roles = "Admin,Vendor,Customer")]

        public async Task<IActionResult> GetMyOrdersGrouped()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                        .ThenInclude(p => p.Store)
                .Where(o => o.UserID == userId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            var result = orders.Select(order => new
            {
                order.OrderID,
                order.OrderDate,
                order.Status,
                order.TotalAmount,
                sellerGroups = order.OrderItems
                    .GroupBy(oi => oi.Product.Store)
                    .Select(g => new
                    {
                        seller = new
                        {
                            id = g.Key.StoreID,
                            name = g.Key.Name,
                            logo = g.Key.LogoURL
                        },
                        products = g.Select(oi => new
                        {
                            id = oi.Product.ProductID,
                            name = oi.Product.Name,
                            image = oi.Product.ImageURL,
                            price = oi.PriceAtTime,
                            quantity = oi.Quantity
                        }).ToList()
                    }).ToList()
            });

            return Ok(result);
        }

        [HttpGet("{orderId}")]
        public async Task<IActionResult> GetOrderById(int orderId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderID == orderId && o.UserID == userId);

            if (order == null)
                return NotFound("Order not found.");

            var response = _mapper.Map<OrderResponseDto>(order);
            return Ok(response);
        }

        [HttpPut("cancel/{orderId}")]
        public async Task<IActionResult> CancelOrder(int orderId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderID == orderId && o.UserID == userId);

            if (order == null)
                return NotFound("Order not found.");

            if (order.Status != "Pending")
                return BadRequest("You can only cancel orders that are still pending.");

            // Revert product quantities
            foreach (var item in order.OrderItems)
            {
                var product = item.Product;
                product.Quantity += item.Quantity;
            }

            order.Status = "Cancelled";
            await _context.SaveChangesAsync();

            return Ok(new { message = "Order cancelled successfully." });
        }

        [HttpPut("mark-as-delivered/{orderId}")]
        [Authorize(Roles = "Admin,Vendor")]
        public async Task<IActionResult> MarkOrderAsDelivered(int orderId)
        {
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.OrderID == orderId);
            if (order == null)
                return NotFound("Order not found.");

            if (order.Status != "Shipped")
                return BadRequest("Only shipped orders can be marked as delivered.");

            order.Status = "Delivered";
            await _context.SaveChangesAsync();

            return Ok(new { message = "Order marked as delivered." });
        }

        [HttpPut("mark-as-shipped/{orderId}")]
        [Authorize(Roles = "Admin,Vendor")]
        public async Task<IActionResult> MarkOrderAsShipped(int orderId)
        {
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.OrderID == orderId);
            if (order == null)
                return NotFound("Order not found.");

            if (order.Status != "Pending")
                return BadRequest("Only pending orders can be marked as shipped.");

            order.Status = "Shipped";
            await _context.SaveChangesAsync();

            return Ok(new { message = "Order marked as shipped." });
        }
    }
}