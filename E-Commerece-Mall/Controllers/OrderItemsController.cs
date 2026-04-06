using E_Commerece_Mall.DTOs.Order;
using E_Commerece_Mall.DTOs.orderItem;
using E_Commerece_Mall.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace E_Commerece_Mall.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrderItemsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public OrderItemsController(AppDbContext context)
        {
            _context = context;
        }

        // ✅ Get all order items for a specific order
        [Authorize(Roles = "Admin,Vendor")]
        [HttpGet("by-order/{orderId}")]
        public async Task<ActionResult<IEnumerable<OrderItemResponseDto>>> GetOrderItemsByOrder(int orderId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var itemsQuery = _context.OrderItems
                .Include(oi => oi.Product)
                    .ThenInclude(p => p.Store)
                .Where(oi => oi.OrderID == orderId);

            if (!User.IsInRole("Admin"))
            {
                itemsQuery = itemsQuery
                    .Where(oi => oi.Product.Store.OwnerID == userId);
            }

            var items = await itemsQuery
                .Select(oi => new OrderItemResponseDto
                {
                    OrderItemID = oi.OrderItemID,
                    Quantity = oi.Quantity,
                    PriceAtTime = oi.PriceAtTime,
                    ProductName = oi.Product.Name,
                    StoreName = oi.Product.Store.Name,
                    OrderID = oi.OrderID,
                    ProductID = oi.ProductID
                })
                .ToListAsync();

            if (!items.Any())
                return NotFound("لم يتم العثور على عناصر لهذا الطلب.");

            return Ok(items);
        }

        // ✅ Get a single order item by ID
        [Authorize(Roles = "Admin")]
        [HttpGet("{id}")]
        public async Task<ActionResult<OrderItemResponseDto>> GetOrderItem(int id)
        {
            var item = await _context.OrderItems
                .Include(oi => oi.Product)
                    .ThenInclude(p => p.Store)
                .Where(oi => oi.OrderItemID == id)
                .Select(oi => new OrderItemResponseDto
                {
                    OrderItemID = oi.OrderItemID,
                    Quantity = oi.Quantity,
                    PriceAtTime = oi.PriceAtTime,
                    ProductName = oi.Product.Name,
                    StoreName = oi.Product.Store.Name,
                    OrderID = oi.OrderID,
                    ProductID = oi.ProductID
                })
                .FirstOrDefaultAsync();

            if (item == null)
                return NotFound("لم يتم العثور على عنصر بهذا المعرف.");

            return Ok(item);
        }

        // ✅ Create a new order item
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<ActionResult<OrderItemResponseDto>> CreateOrderItem(OrderItemRequestDto requestDto)
        {
            var product = await _context.Products
                .Include(p => p.Store)
                .FirstOrDefaultAsync(p => p.ProductID == requestDto.ProductID);

            if (product == null)
                return NotFound("المنتج غير موجود.");

            var order = await _context.Orders.FindAsync(requestDto.OrderID);
            if (order == null)
                return NotFound("الطلب غير موجود.");

            var orderItem = new OrderItem
            {
                ProductID = requestDto.ProductID,
                Quantity = requestDto.Quantity,
                PriceAtTime = product.Price,
                OrderID = requestDto.OrderID
            };

            _context.OrderItems.Add(orderItem);
            await _context.SaveChangesAsync();

            var responseDto = new OrderItemResponseDto
            {
                OrderItemID = orderItem.OrderItemID,
                Quantity = orderItem.Quantity,
                PriceAtTime = orderItem.PriceAtTime,
                ProductName = product.Name,
                StoreName = product.Store.Name,
                OrderID = orderItem.OrderID,
                ProductID = orderItem.ProductID
            };

            return CreatedAtAction(nameof(GetOrderItem), new { id = orderItem.OrderItemID }, responseDto);
        }

        // ✅ Update an existing order item
        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateOrderItem(int id, OrderItemRequestDto requestDto)
        {
            var orderItem = await _context.OrderItems.FindAsync(id);
            if (orderItem == null)
                return NotFound("العنصر غير موجود.");

            var product = await _context.Products.FindAsync(requestDto.ProductID);
            if (product == null)
                return NotFound("المنتج غير موجود.");

            orderItem.ProductID = requestDto.ProductID;
            orderItem.Quantity = requestDto.Quantity;
            orderItem.PriceAtTime = product.Price;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // ✅ Delete an order item
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteOrderItem(int id)
        {
            var item = await _context.OrderItems.FindAsync(id);
            if (item == null)
                return NotFound("العنصر غير موجود.");

            _context.OrderItems.Remove(item);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
