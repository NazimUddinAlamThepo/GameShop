/*
 * PointOfSaleController - Shop Point of Sale Screen
 * 
 * Handles shop sales transactions:
 * - Customer lookup by phone number
 * - Apply tier-based discounts
 * - Process sales with stock updates
 * - Handle new customer registration during checkout
 * - Show low stock warnings
 * 
 * Assumes all sales are NO CASH
 */

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechHub.Models;

namespace TechHub.Controllers
{
    [Authorize]
    public class PointOfSaleController : Controller
    {
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _config;
    private readonly Dictionary<UserTier, decimal> _tierDiscounts = new();

        public PointOfSaleController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IConfiguration config)
        {
            _context = context;
            _userManager = userManager;
            _config = config;

            // Load tier discounts from configuration (appsettings.json -> TierDiscounts)
            try
            {
                var section = _config.GetSection("TierDiscounts");
                _tierDiscounts[UserTier.Platinum] = section.GetValue<decimal>("Platinum", 20m);
                _tierDiscounts[UserTier.Gold] = section.GetValue<decimal>("Gold", 15m);
                _tierDiscounts[UserTier.Silver] = section.GetValue<decimal>("Silver", 10m);
                _tierDiscounts[UserTier.Bronze] = section.GetValue<decimal>("Bronze", 5m);
            }
            catch
            {
                // Fallback defaults
                _tierDiscounts[UserTier.Platinum] = 20m;
                _tierDiscounts[UserTier.Gold] = 15m;
                _tierDiscounts[UserTier.Silver] = 10m;
                _tierDiscounts[UserTier.Bronze] = 5m;
            }
        }

        // Helper method - Get shop for current user
        private async Task<Shop?> GetUserShopAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return null;

            if (user.IsOwner)
            {
                var shopId = Request.Query["shopId"].FirstOrDefault();
                if (int.TryParse(shopId, out var id))
                {
                    return await _context.Shops.FirstOrDefaultAsync(s => s.Id == id);
                }
                return null;
            }

            return await _context.Shops.FirstOrDefaultAsync(s => s.ProprietorId == user.Id);
        }

        // GET: PointOfSale - Main POS interface
        public async Task<IActionResult> Index()
        {
            var shop = await GetUserShopAsync();
            if (shop == null)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user?.IsOwner == true)
                {
                    return RedirectToAction("SelectShop", "ShopStock");
                }
                return Forbid();
            }

            var shopStocks = await _context.ShopStocks
                .Include(ss => ss.Product)
                .Where(ss => ss.ShopId == shop.Id && ss.IsActive)
                .AsQueryable()
                .OrderBy(ss => ss.Product != null ? ss.Product.Name : string.Empty)
                .ToListAsync();

            ViewBag.ShopName = shop.Name;
            ViewBag.ShopId = shop.Id;
            return View(shopStocks);
        }

        // POST: PointOfSale/LookupCustomer - Find customer by phone
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LookupCustomer(string phoneNumber)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber))
            {
                return Json(new { success = false, message = "Phone number is required" });
            }

            // Clean phone number
            phoneNumber = phoneNumber.Trim().Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");

            var customer = await _context.Users
                .FirstOrDefaultAsync(u => !u.IsOwner && u.PhoneNumber == phoneNumber);

            if (customer != null)
            {
                return Json(new
                {
                    success = true,
                    customer = new
                    {
                        id = customer.Id,
                        name = customer.FullName,
                        email = customer.Email,
                        phoneNumber = customer.PhoneNumber,
                        tier = customer.UserTier.ToString(),
                        discountPercentage = GetDiscountPercentage(customer.UserTier)
                    }
                });
            }

            return Json(new { success = false, message = "Customer not found" });
        }

        // POST: PointOfSale/CreateCustomerAccount - Create new customer with default password
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCustomerAccount([FromBody] CreateCustomerRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.PhoneNumber))
            {
                return Json(new { success = false, message = "Phone number is required" });
            }

            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Json(new { success = false, message = "Customer name is required" });
            }

            if (string.IsNullOrWhiteSpace(request.Email))
            {
                return Json(new { success = false, message = "Email is required" });
            }

            // Clean phone number
            var phoneNumber = request.PhoneNumber.Trim().Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");

            // Check if user already exists with this phone or email
            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.PhoneNumber == phoneNumber || u.Email == request.Email);

            if (existingUser != null)
            {
                return Json(new { success = false, message = "A customer with this phone number or email already exists" });
            }

            // Parse name into first and last name
            var nameParts = request.Name.Trim().Split(' ', 2);
            var firstName = nameParts[0];
            var lastName = nameParts.Length > 1 ? nameParts[1] : "";

            // Create new customer account
            var newCustomer = new ApplicationUser
            {
                UserName = request.Email,
                Email = request.Email,
                FirstName = firstName,
                LastName = lastName,
                PhoneNumber = phoneNumber,
                IsOwner = false,
                EmailConfirmed = true // Auto-confirm email
            };

            // Create user with default password "123456"
            var result = await _userManager.CreateAsync(newCustomer, request.Password ?? "123456");

            if (result.Succeeded)
            {
                return Json(new
                {
                    success = true,
                    message = "Customer account created successfully",
                    customer = new
                    {
                        id = newCustomer.Id,
                        name = newCustomer.FullName,
                        email = newCustomer.Email,
                        phoneNumber = newCustomer.PhoneNumber,
                        tier = newCustomer.UserTier.ToString(),
                        discountPercentage = GetDiscountPercentage(newCustomer.UserTier)
                    }
                });
            }

            // If creation failed, return error
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            return Json(new { success = false, message = $"Failed to create account: {errors}" });
        }

        // POST: PointOfSale/ProcessSale - Process the sale transaction
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessSale([FromBody] SaleRequest request)
        {
            var shop = await GetUserShopAsync();
            if (shop == null)
            {
                return Json(new { success = false, message = "Shop not found" });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { success = false, message = "User not authenticated" });
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Enforce phone requirement: do not process sale without a customer phone
                if (string.IsNullOrWhiteSpace(request.CustomerPhone))
                {
                    return Json(new { success = false, message = "Please provide a customer phone number before processing the sale." });
                }
                // Validate sale items and check stock
                var saleItems = new List<(ShopStock stock, int quantity)>();
                decimal subTotal = 0;

                foreach (var item in request.Items)
                {
                    var shopStock = await _context.ShopStocks
                        .Include(ss => ss.Product)
                        .FirstOrDefaultAsync(ss => ss.Id == item.ShopStockId && ss.ShopId == shop.Id);

                    if (shopStock == null)
                    {
                        return Json(new { success = false, message = $"Product not found in shop inventory" });
                    }

                    // Defensive: ensure Product navigation is loaded; if not, try to load product separately
                    if (shopStock.Product == null)
                    {
                        var fetched = await _context.Products.FindAsync(shopStock.ProductId);
                        if (fetched == null)
                        {
                            return Json(new { success = false, message = $"Product (ID {shopStock.ProductId}) data missing from inventory." });
                        }
                        shopStock.Product = fetched!; // safe: checked above
                    }

                    if (item.Quantity <= 0)
                    {
                        return Json(new { success = false, message = $"Invalid quantity for {shopStock.Product.Name}" });
                    }

                    // Allow selling even if stock shows zero (as per requirements)
                    saleItems.Add((shopStock, item.Quantity));
                    subTotal += shopStock.Product.Price * item.Quantity;
                }

                // Handle customer lookup (no auto-creation for walk-ins)
                ApplicationUser? customer = null;
                UserTier customerTier = UserTier.Bronze;

                if (!string.IsNullOrWhiteSpace(request.CustomerPhone))
                {
                    var cleanPhone = request.CustomerPhone.Trim().Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");
                    customer = await _context.Users.FirstOrDefaultAsync(u => u.PhoneNumber == cleanPhone);

                    if (customer != null)
                    {
                        customerTier = customer.UserTier;
                    }
                    // If no customer found, we keep customer = null and use Bronze tier for walk-ins
                }

                // Calculate sale profit to determine tier for walk-ins
                decimal saleProfit = 0m;
                foreach (var (stock, quantity) in saleItems)
                {
                    var prod = stock.Product ?? await _context.Products.FindAsync(stock.ProductId);
                    if (prod != null)
                    {
                        saleProfit += (prod.Price - prod.BuyingPrice) * quantity;
                    }
                }

                // If no registered customer was found, determine the customer's tier from this sale's amount (subTotal)
                if (customer == null)
                {
                    // Map subTotal to a tier using the same thresholds as ApplicationUser.UserTier
                    customerTier = subTotal switch
                    {
                        >= 500m => UserTier.Platinum,
                        >= 200m => UserTier.Gold,
                        >= 50m => UserTier.Silver,
                        _ => UserTier.Bronze
                    };
                }

                // Calculate discount using the determined customerTier (registered or walk-in)
                decimal discountPercentage = GetDiscountPercentage(customerTier);
                decimal discountAmount = subTotal * (discountPercentage / 100);
                decimal totalAmount = subTotal - discountAmount;

                // Create sale record
                var sale = new ShopSale
                {
                    ShopId = shop.Id,
                    CustomerId = customer?.Id,
                    CustomerPhone = request.CustomerPhone,
                    // Prefer the proprietor-entered name; otherwise use linked customer's full name or phone
                    CustomerName = !string.IsNullOrWhiteSpace(request.CustomerName)
                        ? request.CustomerName
                        : (customer?.FullName ?? request.CustomerPhone),
                    SubTotal = subTotal,
                    DiscountAmount = discountAmount,
                    TotalAmount = totalAmount,
                    CustomerTier = customerTier,
                    SaleDate = DateTime.Now,
                    ProcessedById = user.Id
                };

                _context.ShopSales.Add(sale);
                await _context.SaveChangesAsync();

                // Create sale items and update stock
                var lowStockWarnings = new List<string>();
                foreach (var (stock, quantity) in saleItems)
                {
                    var prod = stock.Product ?? await _context.Products.FindAsync(stock.ProductId);
                    if (prod == null)
                    {
                        return Json(new { success = false, message = $"Product (ID {stock.ProductId}) not found when creating sale items." });
                    }

                    var saleItem = new ShopSaleItem
                    {
                        ShopSaleId = sale.Id,
                        ProductId = stock.ProductId,
                        Quantity = quantity,
                        UnitPrice = prod.Price,
                        TotalPrice = prod.Price * quantity
                    };

                    _context.ShopSaleItems.Add(saleItem);

                    // Update stock (can go negative)
                    stock.StockQuantity -= quantity;
                    stock.LastUpdated = DateTime.Now;

                    // Check for low stock warning
                    if (stock.StockQuantity <= stock.MinimumStockLevel)
                    {
                        var prodName = prod?.Name ?? (stock.Product?.Name ?? $"Product {stock.ProductId}");
                        lowStockWarnings.Add($"{prodName} is now at {stock.StockQuantity} units (below minimum of {stock.MinimumStockLevel})");
                    }

                    _context.ShopStocks.Update(stock);

                    // Update customer sales history if customer exists
                    // If we have a customer (existing or newly created) add sales history entries
                    if (customer != null)
                    {
                        var salesHistory = new UserSalesHistory
                        {
                            UserId = customer.Id,
                            ProductId = stock.ProductId,
                            Quantity = quantity,
                            SellingPrice = prod!.Price,
                            BuyingPrice = prod!.BuyingPrice,
                            ProfitPerUnit = prod!.Price - prod!.BuyingPrice,
                            TotalProfit = (prod!.Price - prod!.BuyingPrice) * quantity,
                            SaleDate = DateTime.Now,
                            ProductName = prod!.Name
                        };
                        _context.UserSalesHistory.Add(salesHistory);
                    }
                }

                await _context.SaveChangesAsync();

                // For registered customers, update their persisted totals
                UserTier? updatedTier = null;
                if (customer != null)
                {
                    // Refresh user including sales history
                    var refreshed = await _context.Users
                        .Include(u => u.SalesHistory)
                        .FirstOrDefaultAsync(u => u.Id == customer.Id);

                    if (refreshed != null)
                    {
                        // Persist totals: add this sale's profit and revenue to persisted totals
                        // saleProfit was calculated earlier; subTotal contains revenue before discount
                        refreshed.PersistedTotalProfit += saleProfit;
                        refreshed.PersistedTotalSpent += subTotal;

                        // No need to persist tier - it will be calculated dynamically from PersistedTotalSpent
                        // Just save persisted totals
                        _context.Users.Update(refreshed);
                        await _context.SaveChangesAsync();

                        // Get the dynamically calculated tier to return to client and persist on sale
                        updatedTier = refreshed.UserTier;
                        sale.CustomerTier = updatedTier.Value;
                        _context.ShopSales.Update(sale);
                        await _context.SaveChangesAsync();
                    }
                }
                // For walk-ins without accounts, we don't persist anything - just use the calculated tier for this sale

                await transaction.CommitAsync();

                // Prepare response values using updated tier when available
                var responseTier = updatedTier ?? customerTier;
                var responseDiscount = GetDiscountPercentage(responseTier);

                return Json(new
                {
                    success = true,
                    orderNumber = sale.Id,
                    saleId = sale.Id,
                    subTotal = subTotal,
                    discountAmount = discountAmount,
                    totalAmount = totalAmount,
                    customerName = sale.CustomerName ?? (customer?.FullName ?? "Walk-in Customer"),
                    discountPercentage = responseDiscount,
                    customerTier = responseTier.ToString(),
                    lowStockWarnings = lowStockWarnings
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = $"Error processing sale: {ex.Message}" });
            }
        }

        // POST: PointOfSale/CreateCustomer - Create a customer from POS lookup flow
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCustomer([FromForm] string phone, [FromForm] string name, [FromForm] string? gmail)
        {
            if (string.IsNullOrWhiteSpace(phone) || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(gmail))
            {
                return Json(new { success = false, message = "Phone, name, and email are required to create a customer account." });
            }

            var cleanPhone = phone.Trim().Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");

            // Check if customer already exists
            var existing = await _context.Users.FirstOrDefaultAsync(u => !u.IsOwner && u.PhoneNumber == cleanPhone);
            if (existing != null)
            {
                return Json(new
                {
                    success = true,
                    customer = new
                    {
                        id = existing.Id,
                        name = existing.FullName,
                        email = existing.Email,
                        tier = existing.UserTier.ToString(),
                        discountPercentage = GetDiscountPercentage(existing.UserTier)
                    }
                });
            }

            // Check for existing account by email to avoid duplicates
            var normalized = gmail.Trim().ToLowerInvariant();
            var existingByEmail = await _context.Users.FirstOrDefaultAsync(u => !u.IsOwner && u.Email != null && u.Email.ToLower() == normalized);
            if (existingByEmail != null)
            {
                // Return existing user info instead of creating a duplicate
                return Json(new
                {
                    success = true,
                    customer = new
                    {
                        id = existingByEmail.Id,
                        name = existingByEmail.FullName,
                        email = existingByEmail.Email,
                        tier = existingByEmail.UserTier.ToString(),
                        discountPercentage = GetDiscountPercentage(existingByEmail.UserTier)
                    }
                });
            }

            // Create new customer account with provided email and password 123456
            var first = name.Split(' ')[0];
            var last = name.Contains(' ') ? name.Substring(name.IndexOf(' ') + 1) : "";

            var user = new ApplicationUser
            {
                UserName = cleanPhone,  // Keep phone as username as originally requested
                Email = gmail.Trim(),
                PhoneNumber = cleanPhone,
                FirstName = first,
                LastName = last,
                IsOwner = false,
                CreatedDate = DateTime.Now,
                Address = "N/A - auto-created"
            };
            var passwordToUse = "123456";

            var result = await _userManager.CreateAsync(user, passwordToUse);
            if (!result.Succeeded)
            {
                var err = string.Join(';', result.Errors.Select(e => e.Description));
                return Json(new { success = false, message = "Failed to create customer: " + err });
            }

            return Json(new
            {
                success = true,
                customer = new
                {
                    id = user.Id,
                    name = user.FullName,
                    email = user.Email,
                    tier = user.UserTier.ToString(),
                    discountPercentage = GetDiscountPercentage(user.UserTier)
                }
            });
        }

        // Helper method to get discount percentage based on user tier
        private decimal GetDiscountPercentage(UserTier tier)
        {
            if (_tierDiscounts.TryGetValue(tier, out var pct)) return pct;
            return 0m;
        }
    }

    // Request models for JSON binding
    public class SaleRequest
    {
        public List<SaleItemRequest> Items { get; set; } = new();
        public string? CustomerPhone { get; set; }
        public string? CustomerName { get; set; }
        public bool CreateNewCustomer { get; set; }
    }

    public class SaleItemRequest
    {
        public int ShopStockId { get; set; }
        public int Quantity { get; set; }
    }

    public class CreateCustomerRequest
    {
        public string PhoneNumber { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Password { get; set; }
    }
}