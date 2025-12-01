using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechHub.Models;
using TechHub.ViewModels;

namespace TechHub.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly ApplicationDbContext _context;

    public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
    {
        _logger = logger;
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        // Get top popular products based on total quantity sold
        var popularProducts = await _context.Products
            .Where(p => p.IsActive)
            .Select(p => new
            {
                Product = p,
                TotalSold = _context.OrderItems
                    .Where(oi => oi.ProductId == p.Id && 
                           (oi.Order.Status == OrderStatus.Delivered || oi.Order.Status == OrderStatus.Shipped))
                    .Sum(oi => (int?)oi.Quantity) ?? 0
            })
            .OrderByDescending(x => x.TotalSold)
            .ThenByDescending(x => x.Product.CreatedDate)
            .Take(8)
            .Select(x => new ProductViewModel
            {
                Id = x.Product.Id,
                Name = x.Product.Name,
                Description = x.Product.Description,
                Price = x.Product.Price,
                StockQuantity = x.Product.StockQuantity,
                Category = x.Product.Category,
                ImageUrl = x.Product.ImageUrl,
                IsActive = x.Product.IsActive,
                CreatedDate = x.Product.CreatedDate
            })
            .ToListAsync();

        return View(popularProducts);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
