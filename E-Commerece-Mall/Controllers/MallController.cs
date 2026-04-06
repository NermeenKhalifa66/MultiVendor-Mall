using Microsoft.EntityFrameworkCore;

using E_Commerece_Mall.Models;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class PublicController : ControllerBase
{
    private readonly AppDbContext _context;

    public PublicController(AppDbContext context)
    {
        _context = context;
    }

    // ✅ 1. Get all stores
    [HttpGet("stores")]
    public async Task<IActionResult> GetAllStores()
    {
        var stores = await _context.Stores
            .Select(s => new {
                s.StoreID,
                s.Name,
                s.LogoURL,
                s.Description,
                s.PrimaryColor
            }).ToListAsync();

        return Ok(stores);
    }

    // ✅ 2. Get products in a store
    [HttpGet("store/{storeId}/products")]
    public async Task<IActionResult> GetProductsByStore(int storeId)
    {
        var products = await _context.Products
            .Where(p => p.StoreID == storeId)
            .Select(p => new {
                p.ProductID,
                p.Name,
                p.ImageURL,
                p.Price,
                p.Discount
            }).ToListAsync();

        return Ok(products);
    }

    // ✅ 3. Get product details
    [HttpGet("product/{productId}")]
    public async Task<IActionResult> GetProductDetails(int productId)
    {
        var product = await _context.Products
            .Include(p => p.Store)
            .FirstOrDefaultAsync(p => p.ProductID == productId);

        if (product == null) return NotFound("Product not found.");

        return Ok(new
        {
            product.ProductID,
            product.Name,
            product.Description,
            product.ImageURL,
            product.Price,
            product.Discount,
            product.Quantity,
            product.CreatedAt,
            Store = new
            {
                product.Store.StoreID,
                product.Store.Name,
                product.Store.LogoURL
            }
        });
    }
}
