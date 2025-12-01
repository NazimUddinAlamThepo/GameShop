/*
 * OwnerController - Admin/Owner management functionality
 * 
 * This controller handles all owner/admin operations including:
 * - Dashboard with statistics and overview
 * - Product management (CRUD operations)
 * - User management (Create, Read, Update, Delete users)
 * - Stock management and inventory control
 * 
 * All actions require owner authentication for security
 */

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechHub.Models;
using TechHub.ViewModels;
using TechHub.Services;

namespace TechHub.Controllers
{
    [Authorize] // Require user to be logged in
    public class OwnerController : Controller
    {
        // Database context for data operations
        private readonly ApplicationDbContext _context;
        // User manager for identity operations (login, registration, etc.)
        private readonly UserManager<ApplicationUser> _userManager;
        // Email service for sending group messages
        private readonly IEmailService _emailService;

        // Constructor - inject dependencies
        public OwnerController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IEmailService emailService)
        {
            _context = context;
            _userManager = userManager;
            _emailService = emailService;
        }

        // Helper method - Check if current user has owner privileges
        private async Task<bool> IsOwnerAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            return user?.IsOwner == true;
        }

        // Dashboard - Main owner homepage with key statistics
        public async Task<IActionResult> Index()
        {
            // Security check - only owners can access dashboard
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            // Calculate various business metrics for dashboard display
            var totalProducts = await _context.Products.CountAsync();
            var totalUsers = await _context.Users.CountAsync(u => !u.IsOwner); // Exclude owners from count
            var totalOrders = await _context.Orders.CountAsync();

            // Load orders with items/products so we can compute revenue and profit correctly
            var allOrders = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .ToListAsync();

            // Business rule: only Shipped or Delivered orders count towards Total Revenue
            var revenueOrders = allOrders.Where(o => o.Status == OrderStatus.Shipped || o.Status == OrderStatus.Delivered).ToList();
            var totalRevenue = revenueOrders.Sum(o => o.TotalAmount);

            // Compute total profit from those revenue-eligible orders (price - buyingPrice) * qty
            decimal totalProfit = 0m;
            foreach (var o in revenueOrders)
            {
                foreach (var oi in o.OrderItems)
                {
                    var buying = oi.Product?.BuyingPrice ?? 0m;
                    totalProfit += (oi.Price - buying) * oi.Quantity;
                }
            }

            // Compute total tax collected for revenue-eligible orders.
            // Checkout uses an 8% tax rate (see Checkout.cshtml), so assume orders' TotalAmount is pre-tax subtotal.
            // However, in this app TotalAmount was stored as cart.TotalAmount before tax; the checkout then adds 8%.
            // To compute tax collected, apply 8% to the order subtotal (we assume TotalAmount is the pre-tax subtotal).
            const decimal taxRate = 0.08m;
            decimal totalTax = 0m;
            foreach (var o in revenueOrders)
            {
                // If later orders included tax on TotalAmount, this would need adjustment. For now use subtotal * taxRate.
                totalTax += o.TotalAmount * taxRate;
            }

            // Inventory metrics
            var lowStockProducts = await _context.Products.CountAsync(p => p.StockQuantity <= 5); // Products needing restock
            // SQLite cannot aggregate decimals server-side with Sum on some expressions.
            // Load products into memory and aggregate on client to avoid NotSupportedException.
            var productsForAggregation = await _context.Products
                .Select(p => new { p.StockQuantity, p.BuyingPrice, p.Price })
                .ToListAsync();

            var stockValue = productsForAggregation.Sum(p => (decimal)p.StockQuantity * p.BuyingPrice);
            var potentialRevenue = productsForAggregation.Sum(p => (decimal)p.StockQuantity * p.Price);

            var recentOrders = allOrders.Count(o => o.OrderDate >= DateTime.Now.AddDays(-7)); // Last 7 days
            var activeProducts = await _context.Products.CountAsync(p => p.IsActive);
            var newUsersThisMonth = await _context.Users.CountAsync(u => !u.IsOwner && u.CreatedDate >= DateTime.Now.AddDays(-30));

            // Calculate Shop Sales metrics
            var allShopSales = await _context.ShopSales.ToListAsync();
            var totalShopSalesCount = allShopSales.Count;
            var totalShopSalesRevenue = allShopSales.Sum(s => s.TotalAmount);
            
            // Shop profit = shop revenue (no tax in shops, so full amount is profit)
            var totalShopSalesProfit = totalShopSalesRevenue;

            // Calculate combined sales (Online Orders + Shop Sales)
            var totalAllSalesCount = totalOrders + totalShopSalesCount;
            var totalAllSalesRevenue = totalRevenue + totalShopSalesRevenue;
            var totalAllSalesProfit = totalProfit + totalShopSalesProfit;

            // Pass statistics to view for display
            ViewBag.TotalProducts = totalProducts;
            ViewBag.TotalUsers = totalUsers;
            ViewBag.TotalOrders = totalOrders;
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.TotalProfit = totalProfit;
            ViewBag.TotalTax = totalTax;
            ViewBag.StockValue = stockValue;
            ViewBag.PotentialRevenue = potentialRevenue;
            ViewBag.LowStockProducts = lowStockProducts;
            ViewBag.RecentOrders = recentOrders;
            ViewBag.ActiveProducts = activeProducts;
            ViewBag.NewUsersThisMonth = newUsersThisMonth;
            
            // Shop Sales metrics
            ViewBag.TotalShopSalesCount = totalShopSalesCount;
            ViewBag.TotalShopSalesRevenue = totalShopSalesRevenue;
            ViewBag.TotalShopSalesProfit = totalShopSalesProfit;
            
            // Combined Sales metrics (Online + Shop)
            ViewBag.TotalAllSalesCount = totalAllSalesCount;
            ViewBag.TotalAllSalesRevenue = totalAllSalesRevenue;
            ViewBag.TotalAllSalesProfit = totalAllSalesProfit;

            return View();
        }

        // Stock Management - Display all products with inventory information and sales analysis
        public async Task<IActionResult> Stock(string? period)
        {
            // Security check
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }
            // Determine analysis month/year from optional period query string (format: yyyy-MM)
            int currentMonth = DateTime.Now.Month;
            int currentYear = DateTime.Now.Year;
            int analysisMonth = currentMonth;
            int analysisYear = currentYear;
            if (!string.IsNullOrEmpty(period))
            {
                // expected format: "yyyy-MM"
                var parts = period.Split('-');
                if (parts.Length == 2 && int.TryParse(parts[0], out var py) && int.TryParse(parts[1], out var pm))
                {
                    if (pm >= 1 && pm <= 12)
                    {
                        analysisYear = py;
                        analysisMonth = pm;
                    }
                }
            }

            // Get all products and convert to view models for display
            var products = await _context.Products.OrderBy(p => p.Name).ToListAsync();
            var productViewModels = products.Select(p => new ProductViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                Price = p.Price,
                BuyingPrice = p.BuyingPrice,
                StockQuantity = p.StockQuantity,
                Category = p.Category,
                ImageUrl = p.ImageUrl,
                Supplier = p.Supplier,
                PurchaseDate = p.PurchaseDate,
                IsActive = p.IsActive,
                CreatedDate = p.CreatedDate
            }).ToList();

            // Get current month's sales data for analysis
            var monthStart = new DateTime(analysisYear, analysisMonth, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            // Query for top-selling products this month (fix SQLite decimal aggregation issue)
            var orderItemsThisMonth = await _context.OrderItems
                .Include(oi => oi.Order)
                .Include(oi => oi.Product)
                .Where(oi => oi.Order.OrderDate >= monthStart && oi.Order.OrderDate <= monthEnd)
                .ToListAsync();

            // Perform aggregation on client side to avoid SQLite decimal Sum issues
            var topSellingProducts = orderItemsThisMonth
                .GroupBy(oi => new { oi.ProductId, oi.Product.Name, oi.Product.Category, oi.Product.ImageUrl, oi.Product.Price, oi.Product.StockQuantity, oi.Product.Supplier })
                .Select(g => new ProductSalesAnalysisViewModel
                {
                    ProductId = g.Key.ProductId,
                    ProductName = g.Key.Name,
                    Category = g.Key.Category.ToString(),
                    ImageUrl = g.Key.ImageUrl,
                    TotalSold = g.Sum(oi => oi.Quantity),
                    TotalRevenue = g.Sum(oi => oi.Price * oi.Quantity),
                    CurrentStock = g.Key.StockQuantity,
                    SellingPrice = g.Key.Price,
                    Supplier = g.Key.Supplier
                })
                .OrderByDescending(p => p.TotalSold)
                .Take(10) // Top 10 selling products
                .ToList();

            var stockViewModel = new StockManagementViewModel
            {
                Products = productViewModels,
                TopSellingProducts = topSellingProducts,
                AnalysisPeriod = monthStart.ToString("MMMM yyyy")
            };

            // pass selected period key (yyyy-MM) to view for the month picker
            ViewBag.SelectedPeriodKey = $"{analysisYear:D4}-{analysisMonth:D2}";

            return View(stockViewModel);
        }

        // Stock Analysis - dedicated analysis page (moved from Stock view)
        public async Task<IActionResult> StockAnalysis(string? period)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            // Reuse Stock() logic for analysis month selection and data aggregation
            // Determine analysis month/year from optional period query string (format: yyyy-MM)
            int currentMonth = DateTime.Now.Month;
            int currentYear = DateTime.Now.Year;
            int analysisMonth = currentMonth;
            int analysisYear = currentYear;
            if (!string.IsNullOrEmpty(period))
            {
                var parts = period.Split('-');
                if (parts.Length == 2 && int.TryParse(parts[0], out var py) && int.TryParse(parts[1], out var pm))
                {
                    if (pm >= 1 && pm <= 12)
                    {
                        analysisYear = py;
                        analysisMonth = pm;
                    }
                }
            }

            var products = await _context.Products.OrderBy(p => p.Name).ToListAsync();
            var productViewModels = products.Select(p => new ProductViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                Price = p.Price,
                BuyingPrice = p.BuyingPrice,
                StockQuantity = p.StockQuantity,
                Category = p.Category,
                ImageUrl = p.ImageUrl,
                Supplier = p.Supplier,
                PurchaseDate = p.PurchaseDate,
                IsActive = p.IsActive,
                CreatedDate = p.CreatedDate
            }).ToList();

            var monthStart = new DateTime(analysisYear, analysisMonth, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            var orderItemsThisMonth = await _context.OrderItems
                .Include(oi => oi.Order)
                .Include(oi => oi.Product)
                .Where(oi => oi.Order.OrderDate >= monthStart && oi.Order.OrderDate <= monthEnd)
                .ToListAsync();

            var topSellingProducts = orderItemsThisMonth
                .GroupBy(oi => new { oi.ProductId, oi.Product.Name, oi.Product.Category, oi.Product.ImageUrl, oi.Product.Price, oi.Product.StockQuantity, oi.Product.Supplier })
                .Select(g => new ProductSalesAnalysisViewModel
                {
                    ProductId = g.Key.ProductId,
                    ProductName = g.Key.Name,
                    Category = g.Key.Category.ToString(),
                    ImageUrl = g.Key.ImageUrl,
                    TotalSold = g.Sum(oi => oi.Quantity),
                    TotalRevenue = g.Sum(oi => oi.Price * oi.Quantity),
                    CurrentStock = g.Key.StockQuantity,
                    SellingPrice = g.Key.Price,
                    Supplier = g.Key.Supplier
                })
                .OrderByDescending(p => p.TotalSold)
                .Take(10)
                .ToList();

            var stockViewModel = new StockManagementViewModel
            {
                Products = productViewModels,
                TopSellingProducts = topSellingProducts,
                AnalysisPeriod = monthStart.ToString("MMMM yyyy")
            };

            ViewBag.SelectedPeriodKey = $"{analysisYear:D4}-{analysisMonth:D2}";
            return View(stockViewModel);
        }

        [HttpGet]
        public async Task<IActionResult> CreateProduct()
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateProduct(ProductViewModel model)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                var product = new Product
                {
                    Name = model.Name,
                    Description = model.Description,
                    Price = model.Price,
                    BuyingPrice = model.BuyingPrice,
                    StockQuantity = model.StockQuantity,
                    Category = model.Category,
                    ImageUrl = model.ImageUrl,
                    Supplier = model.Supplier,
                    PurchaseDate = model.PurchaseDate,
                    IsActive = model.IsActive
                };

                _context.Products.Add(product);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Product created successfully!";
                return RedirectToAction(nameof(Stock));
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EditProduct(int id)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            var viewModel = new ProductViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                BuyingPrice = product.BuyingPrice,
                StockQuantity = product.StockQuantity,
                Category = product.Category,
                ImageUrl = product.ImageUrl,
                Supplier = product.Supplier,
                PurchaseDate = product.PurchaseDate,
                IsActive = product.IsActive,
                CreatedDate = product.CreatedDate
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProduct(ProductViewModel model)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                var product = await _context.Products.FindAsync(model.Id);
                if (product == null)
                {
                    return NotFound();
                }

                product.Name = model.Name;
                product.Description = model.Description;
                product.Price = model.Price;
                product.BuyingPrice = model.BuyingPrice;
                product.StockQuantity = model.StockQuantity;
                product.Category = model.Category;
                product.ImageUrl = model.ImageUrl;
                product.Supplier = model.Supplier;
                product.PurchaseDate = model.PurchaseDate;
                product.IsActive = model.IsActive;

                await _context.SaveChangesAsync();
                TempData["Success"] = "Product updated successfully!";
                return RedirectToAction(nameof(Stock));
            }

            return View(model);
        }

        // Delete Product - Handle foreign key constraints safely
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            // Security check
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                try
                {
                    // Check if product is referenced in any cart items
                    var cartItemsWithProduct = await _context.CartItems
                        .Where(ci => ci.ProductId == id)
                        .ToListAsync();
                    
                    // Check if product is referenced in any order items
                    var orderItemsWithProduct = await _context.OrderItems
                        .Where(oi => oi.ProductId == id)
                        .ToListAsync();

                    // If product has references, mark as inactive instead of deleting
                    if (cartItemsWithProduct.Any() || orderItemsWithProduct.Any())
                    {
                        product.IsActive = false; // Soft delete - mark as inactive
                        await _context.SaveChangesAsync();
                        TempData["Success"] = $"Product '{product.Name}' has been deactivated because it's referenced in orders/carts. It will no longer appear in the store.";
                    }
                    else
                    {
                        // Safe to delete - no foreign key references
                        _context.Products.Remove(product);
                        await _context.SaveChangesAsync();
                        TempData["Success"] = $"Product '{product.Name}' deleted successfully!";
                    }
                }
                catch (Exception ex)
                {
                    // Handle any unexpected database errors
                    TempData["Error"] = $"Failed to delete product: {ex.Message}. The product has been deactivated instead.";
                    product.IsActive = false;
                    await _context.SaveChangesAsync();
                }
            }
            else
            {
                TempData["Error"] = "Product not found!";
            }

            return RedirectToAction(nameof(Stock));
        }

        // User Management
        public async Task<IActionResult> Users()
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var users = await _context.Users
                .Include(u => u.SalesHistory)
                .Include(u => u.Orders)
                .OrderByDescending(u => u.CreatedDate)
                .ToListAsync();

            return View(users);
        }

        // Recalculate all user tiers based on total spent
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecalculateAllTiers()
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            try
            {
                var users = await _context.Users
                    .Include(u => u.SalesHistory)
                    .Where(u => !u.IsOwner)
                    .ToListAsync();

                int updatedCount = 0;
                foreach (var user in users)
                {
                    // Calculate total spent from sales history
                    var totalSpent = user.SalesHistory.Any() 
                        ? user.SalesHistory.Sum(s => s.TotalRevenue) 
                        : user.PersistedTotalSpent;

                    // Update persisted total spent
                    user.PersistedTotalSpent = totalSpent;

                    // Recalculate tier based on total spent
                    var newTier = totalSpent switch
                    {
                        >= 500m => UserTier.Platinum,
                        >= 200m => UserTier.Gold,
                        >= 50m => UserTier.Silver,
                        _ => UserTier.Bronze
                    };

                    // Only update if tier has changed
                    if (user.PersistedUserTier != newTier)
                    {
                        user.PersistedUserTier = newTier;
                        updatedCount++;
                    }
                }

                await _context.SaveChangesAsync();
                TempData["Success"] = $"Successfully recalculated tiers for {updatedCount} users!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error recalculating tiers: {ex.Message}";
            }

            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(string id)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["Error"] = "User not found!";
                return RedirectToAction(nameof(Users));
            }

            if (user.Email == "owner@easygames.com")
            {
                TempData["Error"] = "Cannot delete the main owner account!";
                return RedirectToAction(nameof(Users));
            }

            try
            {
                // Delete all related records before deleting the user to avoid foreign key constraint errors

                // 1. Delete user's wishlist items
                var wishlistItems = await _context.WishlistItems.Where(w => w.UserId == id).ToListAsync();
                _context.WishlistItems.RemoveRange(wishlistItems);

                // 2. Delete user's cart (if exists)
                var cart = await _context.Carts.FirstOrDefaultAsync(c => c.UserId == id);
                if (cart != null)
                {
                    // Delete cart items first
                    var cartItems = await _context.CartItems.Where(ci => ci.CartId == cart.Id).ToListAsync();
                    _context.CartItems.RemoveRange(cartItems);
                    _context.Carts.Remove(cart);
                }

                // 3. Delete message reads
                var messageReads = await _context.MessageReads.Where(mr => mr.UserId == id).ToListAsync();
                _context.MessageReads.RemoveRange(messageReads);

                // 4. Delete messages sent by user
                var sentMessages = await _context.Messages.Where(m => m.SenderId == id).ToListAsync();
                _context.Messages.RemoveRange(sentMessages);

                // 5. Update messages received by user (set RecipientId to null)
                var receivedMessages = await _context.Messages.Where(m => m.RecipientId == id).ToListAsync();
                foreach (var msg in receivedMessages)
                {
                    msg.RecipientId = null;
                    msg.Recipient = null;
                }

                // 6. Delete user's orders
                var orders = await _context.Orders.Include(o => o.OrderItems).Where(o => o.UserId == id).ToListAsync();
                foreach (var order in orders)
                {
                    _context.OrderItems.RemoveRange(order.OrderItems);
                }
                _context.Orders.RemoveRange(orders);

                // 7. Delete user's sales history
                var salesHistory = await _context.UserSalesHistory.Where(s => s.UserId == id).ToListAsync();
                _context.UserSalesHistory.RemoveRange(salesHistory);

                // 8. Update shop sales where user is customer (set CustomerId to null - this is allowed)
                var customerSales = await _context.ShopSales.Where(s => s.CustomerId == id).ToListAsync();
                foreach (var sale in customerSales)
                {
                    sale.CustomerId = null;
                    sale.Customer = null;
                }

                // 9. Delete shop sales where user processed the sale (ProcessedById is required, so we must delete)
                var processedSales = await _context.ShopSales
                    .Include(s => s.SaleItems)
                    .Where(s => s.ProcessedById == id)
                    .ToListAsync();
                foreach (var sale in processedSales)
                {
                    _context.ShopSaleItems.RemoveRange(sale.SaleItems);
                }
                _context.ShopSales.RemoveRange(processedSales);

                // 10. Delete shops where user is proprietor (ProprietorId is required, so we must delete the shops)
                var shops = await _context.Shops
                    .Include(s => s.ShopStocks)
                    .Include(s => s.ShopSales)
                    .ThenInclude(ss => ss.SaleItems)
                    .Where(s => s.ProprietorId == id)
                    .ToListAsync();
                foreach (var shop in shops)
                {
                    // Delete shop sale items first
                    foreach (var sale in shop.ShopSales)
                    {
                        _context.ShopSaleItems.RemoveRange(sale.SaleItems);
                    }
                    // Delete shop sales
                    _context.ShopSales.RemoveRange(shop.ShopSales);
                    // Delete shop stocks
                    _context.ShopStocks.RemoveRange(shop.ShopStocks);
                }
                // Finally delete the shops
                _context.Shops.RemoveRange(shops);

                // Save all the changes to related records
                await _context.SaveChangesAsync();

                // Finally, delete the user
                var result = await _userManager.DeleteAsync(user);
                if (result.Succeeded)
                {
                    TempData["Success"] = "User and all related data deleted successfully!";
                }
                else
                {
                    TempData["Error"] = $"Failed to delete user: {string.Join(", ", result.Errors.Select(e => e.Description))}";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error deleting user: {ex.Message}";
            }

            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleAdminRole(string id)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user != null && user.Email != "owner@easygames.com")
            {
                user.IsOwner = !user.IsOwner;
                await _userManager.UpdateAsync(user);
                
                var action = user.IsOwner ? "granted admin privileges to" : "removed admin privileges from";
                TempData["Success"] = $"Successfully {action} {user.FullName}!";
            }
            else
            {
                TempData["Error"] = "Cannot modify the main owner account!";
            }

            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserLock(string id)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user != null && user.Email != "owner@easygames.com")
            {
                if (user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.Now)
                {
                    // Unlock user
                    await _userManager.SetLockoutEndDateAsync(user, null);
                    TempData["Success"] = $"User {user.FullName} has been unlocked!";
                }
                else
                {
                    // Lock user for 30 days
                    await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.Now.AddDays(30));
                    TempData["Success"] = $"User {user.FullName} has been locked!";
                }
            }
            else
            {
                TempData["Error"] = "Cannot modify the main owner account!";
            }

            return RedirectToAction(nameof(Users));
        }

        // Create User
        public async Task<IActionResult> CreateUser()
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(RegisterViewModel model)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                var user = new ApplicationUser
                {
                    UserName = model.Email,
                    Email = model.Email,
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    Address = model.Address,
                    IsOwner = false,
                    EmailConfirmed = true
                };

                var result = await _userManager.CreateAsync(user, model.Password);
                
                if (result.Succeeded)
                {
                    TempData["Success"] = $"User {user.FullName} created successfully!";
                    return RedirectToAction(nameof(Users));
                }
                
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        // Edit User
        public async Task<IActionResult> EditUser(string id)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["Error"] = "User not found!";
                return RedirectToAction(nameof(Users));
            }

            var model = new EditUserViewModel
            {
                Id = user.Id,
                FirstName = user.FirstName ?? string.Empty,
                LastName = user.LastName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                Address = user.Address ?? string.Empty,
                IsOwner = user.IsOwner
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(EditUserViewModel model)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByIdAsync(model.Id);
                if (user == null)
                {
                    TempData["Error"] = "User not found!";
                    return RedirectToAction(nameof(Users));
                }

                // Prevent editing the main owner account
                if (user.Email == "owner@easygames.com")
                {
                    TempData["Error"] = "Cannot modify the main owner account!";
                    return RedirectToAction(nameof(Users));
                }

                user.FirstName = model.FirstName;
                user.LastName = model.LastName;
                user.Email = model.Email;
                user.UserName = model.Email;
                user.Address = model.Address;
                user.IsOwner = model.IsOwner;

                var result = await _userManager.UpdateAsync(user);
                
                if (result.Succeeded)
                {
                    TempData["Success"] = $"User {user.FullName} updated successfully!";
                    return RedirectToAction(nameof(Users));
                }
                
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        // User Details
        public async Task<IActionResult> UserDetails(string id)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["Error"] = "User not found!";
                return RedirectToAction(nameof(Users));
            }

            return View(user);
        }

        // User Analytics - View user sales history and tier information
        public async Task<IActionResult> UserAnalytics()
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var users = await _context.Users
                .Include(u => u.SalesHistory)
                .Include(u => u.Orders)
                .Where(u => !u.IsOwner)
                .ToListAsync();


            // Materialize sales history for each user to avoid SQLite decimal aggregation issues
            var analytics = users.Select(u => {
                var salesHistory = u.SalesHistory.ToList();
                return new UserSalesAnalyticsViewModel
                {
                    UserId = u.Id,
                    FullName = u.FullName,
                    Email = u.Email ?? "",
                    UserTier = u.UserTier,
                    TierDisplayName = u.TierDisplayName,
                    TotalSpent = u.TotalSpent,
                    TotalProfitGenerated = u.TotalProfitGenerated,
                    TotalOrders = u.TotalOrders,
                    TotalItems = salesHistory.Sum(s => s.Quantity),
                    LastOrderDate = u.Orders.Any() ? u.Orders.Max(o => o.OrderDate) : u.CreatedDate,
                    CreatedDate = u.CreatedDate,
                    AverageOrderValue = u.TotalOrders > 0 ? u.TotalSpent / u.TotalOrders : 0,
                    ProfitPerOrder = u.TotalOrders > 0 ? u.TotalProfitGenerated / u.TotalOrders : 0
                };
            }).OrderByDescending(a => a.TotalProfitGenerated).ToList();

            return View(analytics);
        }

        // User Tier Summary - Overview of user distribution by tiers
        public async Task<IActionResult> TierSummary()
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var users = await _context.Users
                .Include(u => u.SalesHistory)
                .Where(u => !u.IsOwner)
                .ToListAsync();

            var tierSummary = Enum.GetValues<UserTier>()
                .Select(tier =>
                {
                    var tierUsers = users.Where(u => u.UserTier == tier).ToList();
                    return new UserTierSummaryViewModel
                    {
                        Tier = tier,
                        TierName = tier.ToString(),
                        UserCount = tierUsers.Count,
                        TotalProfit = tierUsers.Sum(u => u.TotalProfitGenerated),
                        TotalRevenue = tierUsers.Sum(u => u.TotalSpent),
                        AverageSpentPerUser = tierUsers.Count > 0 ? tierUsers.Average(u => u.TotalSpent) : 0,
                        AverageProfitPerUser = tierUsers.Count > 0 ? tierUsers.Average(u => u.TotalProfitGenerated) : 0,
                        TierColor = tier switch
                        {
                            UserTier.Platinum => "text-primary",
                            UserTier.Gold => "text-warning",
                            UserTier.Silver => "text-secondary",
                            UserTier.Bronze => "text-danger",
                            _ => "text-muted"
                        }
                    };
                }).ToList();

            return View(tierSummary);
        }

        // Send Email - Form to send emails to user groups
        [HttpGet]
        public async Task<IActionResult> SendEmail()
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var users = await _context.Users
                .Include(u => u.SalesHistory)
                .Where(u => !u.IsOwner)
                .ToListAsync();

            // Calculate estimated recipients for each tier
            ViewBag.AllUsersCount = users.Count;
            ViewBag.PlatinumCount = users.Count(u => u.UserTier == UserTier.Platinum);
            ViewBag.GoldCount = users.Count(u => u.UserTier == UserTier.Gold);
            ViewBag.SilverCount = users.Count(u => u.UserTier == UserTier.Silver);
            ViewBag.BronzeCount = users.Count(u => u.UserTier == UserTier.Bronze);
            ViewBag.GmailCount = users.Count(u => !string.IsNullOrEmpty(u.Email) && u.Email.ToLower().EndsWith("@gmail.com"));

            return View(new SendEmailViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendEmail(SendEmailViewModel model)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                var users = await _context.Users
                    .Include(u => u.SalesHistory)
                    .Where(u => !u.IsOwner)
                    .ToListAsync();

                ViewBag.AllUsersCount = users.Count;
                ViewBag.PlatinumCount = users.Count(u => u.UserTier == UserTier.Platinum);
                ViewBag.GoldCount = users.Count(u => u.UserTier == UserTier.Gold);
                ViewBag.SilverCount = users.Count(u => u.UserTier == UserTier.Silver);
                ViewBag.BronzeCount = users.Count(u => u.UserTier == UserTier.Bronze);
                ViewBag.GmailCount = users.Count(u => !string.IsNullOrEmpty(u.Email) && u.Email.ToLower().EndsWith("@gmail.com"));

                return View(model);
            }

            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null)
                {
                    TempData["Error"] = "Unable to identify current user.";
                    return RedirectToAction(nameof(SendEmail));
                }

                // Create message record in database instead of sending email
                var message = new Message
                {
                    Subject = model.Subject,
                    Content = model.Message,
                    SenderId = currentUser.Id,
                    SentDate = DateTime.Now
                };

                switch (model.RecipientType)
                {
                    case EmailRecipientType.AllUsers:
                        message.MessageType = MessageType.AllUsers;
                        break;
                    case EmailRecipientType.PlatinumTier:
                        message.MessageType = MessageType.TierBased;
                        message.TargetTier = UserTier.Platinum;
                        break;
                    case EmailRecipientType.GoldTier:
                        message.MessageType = MessageType.TierBased;
                        message.TargetTier = UserTier.Gold;
                        break;
                    case EmailRecipientType.SilverTier:
                        message.MessageType = MessageType.TierBased;
                        message.TargetTier = UserTier.Silver;
                        break;
                    case EmailRecipientType.BronzeTier:
                        message.MessageType = MessageType.TierBased;
                        message.TargetTier = UserTier.Bronze;
                        break;
                    case EmailRecipientType.GmailUsers:
                        message.MessageType = MessageType.GmailUsers;
                        break;
                }

                _context.Messages.Add(message);
                await _context.SaveChangesAsync();

                // Count recipients for success message
                var recipientCount = 0;
                switch (model.RecipientType)
                {
                    case EmailRecipientType.AllUsers:
                        recipientCount = await _context.Users.CountAsync(u => !u.IsOwner);
                        break;
                    case EmailRecipientType.PlatinumTier:
                        recipientCount = await _context.Users.CountAsync(u => !u.IsOwner && u.UserTier == UserTier.Platinum);
                        break;
                    case EmailRecipientType.GoldTier:
                        recipientCount = await _context.Users.CountAsync(u => !u.IsOwner && u.UserTier == UserTier.Gold);
                        break;
                    case EmailRecipientType.SilverTier:
                        recipientCount = await _context.Users.CountAsync(u => !u.IsOwner && u.UserTier == UserTier.Silver);
                        break;
                    case EmailRecipientType.BronzeTier:
                        recipientCount = await _context.Users.CountAsync(u => !u.IsOwner && u.UserTier == UserTier.Bronze);
                        break;
                    case EmailRecipientType.GmailUsers:
                        recipientCount = await _context.Users.CountAsync(u => !u.IsOwner && !string.IsNullOrEmpty(u.Email) && u.Email.ToLower().EndsWith("@gmail.com"));
                        // Add custom Gmail addresses if provided
                        if (!string.IsNullOrWhiteSpace(model.CustomGmailAddresses))
                        {
                            var customEmails = model.CustomGmailAddresses.Split(new[] { '\n', ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                                .Select(p => p.Trim())
                                .Where(p => p.Length > 0 && p.ToLower().EndsWith("@gmail.com"))
                                .Distinct(StringComparer.OrdinalIgnoreCase);
                            recipientCount += customEmails.Count();
                        }
                        break;
                }

                TempData["Success"] = $"Message sent successfully to {recipientCount} {model.RecipientType} user(s)! Users can view it in their Messages inbox.";
                return RedirectToAction(nameof(SendEmail));
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Failed to send email: {ex.Message}";
                return RedirectToAction(nameof(SendEmail));
            }
        }

        // User Sales History - View detailed sales history for a specific user
        public async Task<IActionResult> UserSalesHistory(string userId)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var user = await _context.Users
                .Include(u => u.SalesHistory)
                .ThenInclude(s => s.Order)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                TempData["Error"] = "User not found!";
                return RedirectToAction(nameof(UserAnalytics));
            }

            var salesHistory = user.SalesHistory
                .OrderByDescending(s => s.SaleDate)
                .Select(s => new SalesHistoryViewModel
                {
                    Id = s.Id,
                    ProductName = s.ProductName,
                    Quantity = s.Quantity,
                    SellingPrice = s.SellingPrice,
                    BuyingPrice = s.BuyingPrice,
                    ProfitPerUnit = s.ProfitPerUnit,
                    TotalProfit = s.TotalProfit,
                    TotalRevenue = s.TotalRevenue,
                    SaleDate = s.SaleDate,
                    OrderNumber = s.Order != null ? s.Order.OrderNumber : "(manual/pos)",
                    ProfitMarginPercentage = s.ProfitMarginPercentage
                }).ToList();

            ViewBag.User = user;
            return View(salesHistory);
        }

        // Order Management - View and manage all orders
        public async Task<IActionResult> OrderManagement()
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var orders = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        // Update Order Status
        [HttpPost]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, OrderStatus newStatus)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
            {
                TempData["Error"] = "Order not found!";
                return RedirectToAction(nameof(OrderManagement));
            }

            var previousStatus = order.Status;
            order.Status = newStatus;

            // If order is being marked as delivered, ensure sales history is updated
            if (newStatus == OrderStatus.Delivered && previousStatus != OrderStatus.Delivered)
            {
                await UpdateSalesHistoryForCompletedOrder(order);
            }
            // If order was delivered but now changed to another status, remove from sales history
            else if (previousStatus == OrderStatus.Delivered && newStatus != OrderStatus.Delivered)
            {
                await RemoveSalesHistoryForOrder(order);
            }

            // If order is being cancelled, restock items; if it was cancelled and now reopened, remove restock
            if (newStatus == OrderStatus.Cancelled && previousStatus != OrderStatus.Cancelled)
            {
                await RestockOrderItems(order);
            }
            else if (previousStatus == OrderStatus.Cancelled && newStatus != OrderStatus.Cancelled)
            {
                await UnrestockOrderItems(order);
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Order #{order.OrderNumber} status updated to {newStatus}";
            return RedirectToAction(nameof(OrderManagement));
        }

        // Private method to update sales history when order is completed
        private async Task UpdateSalesHistoryForCompletedOrder(Order order)
        {
            // Remove existing sales history for this order (if any)
            var existingHistory = await _context.UserSalesHistory
                .Where(ush => ush.OrderId == order.Id)
                .ToListAsync();
            
            _context.UserSalesHistory.RemoveRange(existingHistory);

            // Add new sales history entries
            foreach (var orderItem in order.OrderItems)
            {
                var product = orderItem.Product;
                if (product != null)
                {
                    var salesHistoryEntry = new UserSalesHistory
                    {
                        UserId = order.UserId,
                        OrderId = order.Id,
                        ProductId = orderItem.ProductId,
                        ProductName = orderItem.ProductName,
                        Quantity = orderItem.Quantity,
                        SellingPrice = orderItem.Price,
                        BuyingPrice = product.BuyingPrice,
                        ProfitPerUnit = orderItem.Price - product.BuyingPrice,
                        TotalProfit = (orderItem.Price - product.BuyingPrice) * orderItem.Quantity,
                        SaleDate = DateTime.Now
                    };

                    _context.UserSalesHistory.Add(salesHistoryEntry);
                }
            }
        }

        // Private method to remove sales history when order status changes from delivered
        private async Task RemoveSalesHistoryForOrder(Order order)
        {
            var salesHistoryEntries = await _context.UserSalesHistory
                .Where(ush => ush.OrderId == order.Id)
                .ToListAsync();

            _context.UserSalesHistory.RemoveRange(salesHistoryEntries);
        }

        // View Order Details
        public async Task<IActionResult> OrderDetails(int id)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                TempData["Error"] = "Order not found!";
                return RedirectToAction(nameof(OrderManagement));
            }

            return View(order);
        }

        // When order is cancelled, return the items to product stock
        private async Task RestockOrderItems(Order order)
        {
            foreach (var orderItem in order.OrderItems)
            {
                var product = await _context.Products.FindAsync(orderItem.ProductId);
                if (product != null)
                {
                    product.StockQuantity += orderItem.Quantity;
                    _context.Products.Update(product);
                }
            }
            await _context.SaveChangesAsync();
        }

        // When order is reopened from cancelled state, remove the previously restocked quantities
        private async Task UnrestockOrderItems(Order order)
        {
            foreach (var orderItem in order.OrderItems)
            {
                var product = await _context.Products.FindAsync(orderItem.ProductId);
                if (product != null)
                {
                    product.StockQuantity = Math.Max(0, product.StockQuantity - orderItem.Quantity);
                    _context.Products.Update(product);
                }
            }
            await _context.SaveChangesAsync();
        }
    }
}
