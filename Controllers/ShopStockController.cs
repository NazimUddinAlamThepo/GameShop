/*
 * ShopStockController - Shop Stock Management Screen
 * 
 * Allows shop proprietors to:
 * - View their shop's current stock
 * - Add items from owner's inventory to their shop
 * - Update stock quantities and minimum levels
 * - Remove items from their shop inventory
 * 
 * Proprietors can only manage their assigned shop
 */

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechHub.Models;

namespace TechHub.Controllers
{
    [Authorize]
    public class ShopStockController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ShopStockController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Helper method - Get shop for current user (proprietor or owner)
        private async Task<Shop?> GetUserShopAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return null;

            // Owners can access any shop (for admin purposes)
            if (user.IsOwner)
            {
                var shopId = Request.Query["shopId"].FirstOrDefault();
                if (int.TryParse(shopId, out var id))
                {
                    return await _context.Shops.FirstOrDefaultAsync(s => s.Id == id);
                }
                return null; // Owners must specify shop via query parameter
            }

            // Regular users can only access their assigned shop
            return await _context.Shops.FirstOrDefaultAsync(s => s.ProprietorId == user.Id);
        }

        // GET: ShopStock - View current shop stock
        public async Task<IActionResult> Index()
        {
            var shop = await GetUserShopAsync();
            if (shop == null)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user?.IsOwner == true)
                {
                    return RedirectToAction("SelectShop");
                }
                return Forbid(); // User is not a shop proprietor
            }

            var shopStocks = await _context.ShopStocks
                .Include(ss => ss.Product)
                .Where(ss => ss.ShopId == shop.Id)
                .AsQueryable()
                .OrderBy(ss => ss.Product != null ? ss.Product.Name : string.Empty)
                .ToListAsync();

            ViewBag.ShopName = shop.Name;
            ViewBag.ShopId = shop.Id;
            return View(shopStocks);
        }

        // GET: ShopStock/SelectShop - Owner selects which shop to manage
        public async Task<IActionResult> SelectShop()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user?.IsOwner != true)
            {
                return Forbid();
            }

            var shops = await _context.Shops
                .Include(s => s.Proprietor)
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .ToListAsync();

            return View(shops);
        }

        // GET: ShopStock/AddStock - Show available products to add to shop
        public async Task<IActionResult> AddStock()
        {
            var shop = await GetUserShopAsync();
            if (shop == null)
            {
                return Forbid();
            }

            // Get products from owner's inventory that are not already in this shop
            var existingProductIds = await _context.ShopStocks
                .Where(ss => ss.ShopId == shop.Id)
                .Select(ss => ss.ProductId)
                .ToListAsync();

            var availableProducts = await _context.Products
                .Where(p => p.IsActive && !existingProductIds.Contains(p.Id))
                .OrderBy(p => p.Name)
                .ToListAsync();

            ViewBag.ShopName = shop.Name;
            ViewBag.ShopId = shop.Id;
            return View(availableProducts);
        }

        // POST: ShopStock/AddToShop - Add product to shop inventory
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToShop(int productId, int quantity, int minimumLevel)
        {
            var shop = await GetUserShopAsync();
            if (shop == null)
            {
                return Forbid();
            }

            var product = await _context.Products.FindAsync(productId);
            if (product == null || !product.IsActive)
            {
                TempData["Error"] = "Product not found or inactive.";
                return RedirectToAction(nameof(AddStock));
            }

            // Check if product already exists in shop
            var existingStock = await _context.ShopStocks
                .FirstOrDefaultAsync(ss => ss.ShopId == shop.Id && ss.ProductId == productId);

            if (existingStock != null)
            {
                TempData["Error"] = "Product is already in shop inventory.";
                return RedirectToAction(nameof(AddStock));
            }

            // Validate quantity
            if (quantity <= 0)
            {
                TempData["Error"] = "Quantity must be greater than 0.";
                return RedirectToAction(nameof(AddStock));
            }

            // Create new shop stock entry
            var shopStock = new ShopStock
            {
                ShopId = shop.Id,
                ProductId = productId,
                StockQuantity = quantity,
                MinimumStockLevel = minimumLevel > 0 ? minimumLevel : 5,
                DateAdded = DateTime.Now,
                LastUpdated = DateTime.Now,
                IsActive = true
            };

            _context.ShopStocks.Add(shopStock);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Added {quantity} units of '{product.Name}' to shop inventory.";
            return RedirectToAction(nameof(Index));
        }

        // GET: ShopStock/Edit/5 - Edit shop stock item
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var shopStock = await _context.ShopStocks
                .Include(ss => ss.Product)
                .Include(ss => ss.Shop)
                .FirstOrDefaultAsync(ss => ss.Id == id);

            if (shopStock == null)
            {
                return NotFound();
            }

            // Verify user can access this shop (owner or the shop's proprietor)
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Forbid();
            }

            var shop = shopStock.Shop;
            if (shop == null)
            {
                return NotFound();
            }

            var canAccess = currentUser.IsOwner || shop.ProprietorId == currentUser.Id;
            if (!canAccess)
            {
                return Forbid();
            }

            return View(shopStock);
        }

        // POST: ShopStock/Edit/5 - Update shop stock item
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,ShopId,ProductId,StockQuantity,MinimumStockLevel,DateAdded,IsActive")] ShopStock shopStock)
        {
            if (id != shopStock.Id)
            {
                return NotFound();
            }

            // Verify user can access this shop (owner or the shop's proprietor)
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Forbid();
            }

            var shop = await _context.Shops.FindAsync(shopStock.ShopId);
            if (shop == null)
            {
                return NotFound();
            }

            var canAccess = currentUser.IsOwner || shop.ProprietorId == currentUser.Id;
            if (!canAccess)
            {
                return Forbid();
            }

            // Debug: Log ModelState validation
            Console.WriteLine($"ModelState.IsValid: {ModelState.IsValid}");
            if (!ModelState.IsValid)
            {
                foreach (var kvp in ModelState)
                {
                    var errors = kvp.Value?.Errors;
                    if (errors == null) continue;
                    foreach (var error in errors)
                    {
                        Console.WriteLine($"ModelState Error - Key: {kvp.Key}, Error: {error.ErrorMessage}");
                    }
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    shopStock.LastUpdated = DateTime.Now;
                    _context.Update(shopStock);
                    await _context.SaveChangesAsync();

                    Console.WriteLine($"Successfully updated ShopStock ID: {shopStock.Id}");

                    // If AJAX (fetch) request, return JSON instead of redirect
                    if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    {
                        return Json(new { success = true, message = "Stock item updated successfully.", redirectUrl = Url.Action(nameof(Index), new { shopId = shopStock.ShopId }) });
                    }

                    TempData["Success"] = "Stock item updated successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ShopStockExists(shopStock.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error updating ShopStock: {ex.Message}");
                    if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    {
                        return StatusCode(500, new { success = false, message = "Error updating stock: " + ex.Message });
                    }
                    throw;
                }
            }

            // ModelState is invalid - return errors for AJAX
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                var errorList = new List<object>();
                foreach (var kvp in ModelState)
                {
                    var key = kvp.Key;
                    var val = kvp.Value;
                    if (val?.Errors == null || val.Errors.Count == 0) continue;
                    var messages = val.Errors.Select(e => e?.ErrorMessage ?? string.Empty).ToList();
                    errorList.Add(new { Field = key, Errors = messages });
                }

                return StatusCode(400, new { success = false, message = "Validation failed", errors = errorList });
            }

            // Reload related data if validation fails (do not assign to non-nullable parameter)
            var reloaded = await _context.ShopStocks
                .Include(ss => ss.Product)
                .Include(ss => ss.Shop)
                .FirstOrDefaultAsync(ss => ss.Id == id);

            return View(reloaded ?? shopStock);
        }

        // POST: ShopStock/Remove/5 - Remove item from shop inventory
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int id)
        {
            var shopStock = await _context.ShopStocks
                .Include(ss => ss.Product)
                .FirstOrDefaultAsync(ss => ss.Id == id);

            if (shopStock == null)
            {
                return NotFound();
            }

            // Verify user can access this shop
            var userShop = await GetUserShopAsync();
            if (userShop == null || userShop.Id != shopStock.ShopId)
            {
                return Forbid();
            }

            var productName = shopStock.Product?.Name ?? "(unknown)";
            _context.ShopStocks.Remove(shopStock);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{productName}' removed from shop inventory.";
            return RedirectToAction(nameof(Index));
        }

        // GET: ShopStock/LowStock - Show low stock items
        public async Task<IActionResult> LowStock()
        {
            var shop = await GetUserShopAsync();
            if (shop == null)
            {
                return Forbid();
            }

            var lowStockItems = await _context.ShopStocks
                .Include(ss => ss.Product)
                .Where(ss => ss.ShopId == shop.Id && ss.IsActive)
                .ToListAsync();

            // Filter for low stock on client side (due to computed property)
            lowStockItems = lowStockItems.Where(ss => ss.IsLowStock).ToList();

            ViewBag.ShopName = shop.Name;
            return View(lowStockItems);
        }

        private bool ShopStockExists(int id)
        {
            return _context.ShopStocks.Any(e => e.Id == id);
        }
    }
}