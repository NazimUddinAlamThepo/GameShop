/*
 * ShopController - Shop Accountability Screen
 * 
 * Handles CRUD operations for shops (Owner only):
 * - Create new shops
 * - Read/List existing shops 
 * - Update shop information
 * - Delete shops
 * 
 * All actions require owner authentication
 */

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TechHub.Models;
using System.Text;
using System.Text.Json;

namespace TechHub.Controllers
{
    [Authorize]
    public class ShopController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ShopController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Helper method - Check if current user has owner privileges
        private async Task<bool> IsOwnerAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            return user?.IsOwner == true;
        }

        // GET: Shop/Index - List all shops
        public async Task<IActionResult> Index()
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var shops = await _context.Shops
                .Include(s => s.Proprietor)
                .OrderBy(s => s.Name)
                .ToListAsync();

            return View(shops);
        }

        // GET: Shop/Details/5 - View shop details
        public async Task<IActionResult> Details(int? id)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            if (id == null)
            {
                return NotFound();
            }

            var shop = await _context.Shops
                .Include(s => s.Proprietor)
                .Include(s => s.ShopStocks)
                    .ThenInclude(ss => ss.Product)
                .Include(s => s.ShopSales)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (shop == null)
            {
                return NotFound();
            }

            // Calculate shop statistics
            ViewBag.TotalProducts = shop.ShopStocks.Count(ss => ss.IsActive);
            ViewBag.LowStockProducts = shop.ShopStocks.Count(ss => ss.IsActive && ss.IsLowStock);
            ViewBag.TotalSales = shop.ShopSales.Count;
            ViewBag.TotalRevenue = shop.ShopSales.Sum(ss => ss.TotalAmount);

            // Determine if current user is owner or the shop proprietor
            var currentUser = await _userManager.GetUserAsync(User);
            ViewBag.IsOwner = currentUser?.IsOwner == true;
            ViewBag.IsProprietor = currentUser != null && shop.ProprietorId == currentUser.Id;

            return View(shop);
        }

        // GET: Shop/Create - Show create shop form
        public async Task<IActionResult> Create()
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            // Get all users who are not owners (potential proprietors)
            var users = await _context.Users
                .Where(u => !u.IsOwner)
                .OrderBy(u => u.FirstName)
                .ThenBy(u => u.LastName)
                .ToListAsync();

            if (!users.Any())
            {
                TempData["Error"] = "No users available to assign as proprietors. Create some regular users first.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.ProprietorId = new SelectList(users, "Id", "FullName");
            return View();
        }

        // POST: Shop/Create - Create new shop
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Address,Phone,Email,ProprietorId")] Shop shop)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            // Debug: Check if the model is valid
            if (ModelState.IsValid)
            {
                try
                {
                    shop.CreatedDate = DateTime.Now;
                    shop.IsActive = true;

                    _context.Add(shop);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = $"Shop '{shop.Name}' has been created successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    TempData["Error"] = $"Error creating shop: {ex.Message}";
                }
            }
            else
            {
                // Debug: Show validation errors
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                // Capture posted form values for debugging (especially ProprietorId)
                try
                {
                    var formPairs = Request.Form.Select(kv => kv.Key + "=" + kv.Value).ToArray();
                    TempData["PostedForm"] = string.Join("; ", formPairs);
                }
                catch
                {
                    TempData["PostedForm"] = "(unable to read Request.Form)";
                }

                // List ModelState keys and errors
                var stateInfo = ModelState.Select(kvp => kvp.Key + ":" + string.Join("|", (kvp.Value?.Errors.Select(e => e.ErrorMessage)) ?? Array.Empty<string>())).ToArray();
                TempData["ModelStateDump"] = string.Join("; ", stateInfo);

                TempData["Error"] = "Validation errors: " + string.Join(", ", errors);
            }

            // Reload users if validation fails
            var users = await _context.Users
                .Where(u => !u.IsOwner)
                .OrderBy(u => u.FirstName)
                .ThenBy(u => u.LastName)
                .ToListAsync();

            ViewBag.ProprietorId = new SelectList(users, "Id", "FullName", shop.ProprietorId);
            return View(shop);
        }

        // GET: Shop/Edit/5 - Show edit shop form
        public async Task<IActionResult> Edit(int? id)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            if (id == null)
            {
                return NotFound();
            }

            var shop = await _context.Shops.FindAsync(id);
            if (shop == null)
            {
                return NotFound();
            }

            // Get all users who are not owners (potential proprietors)
            var users = await _context.Users
                .Where(u => !u.IsOwner)
                .OrderBy(u => u.FirstName)
                .ThenBy(u => u.LastName)
                .ToListAsync();

            ViewBag.ProprietorId = new SelectList(users, "Id", "FullName", shop.ProprietorId);
            return View(shop);
        }

        // POST: Shop/Edit/5 - Update shop
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Address,Phone,Email,ProprietorId,CreatedDate,IsActive")] Shop shop)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            if (id != shop.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(shop);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = $"Shop '{shop.Name}' has been updated successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ShopExists(shop.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
            }

            // Reload users if validation fails
            var users = await _context.Users
                .Where(u => !u.IsOwner)
                .OrderBy(u => u.FirstName)
                .ThenBy(u => u.LastName)
                .ToListAsync();

            ViewBag.ProprietorId = new SelectList(users, "Id", "FullName", shop.ProprietorId);
            return View(shop);
        }

        // GET: Shop/Delete/5 - Show delete confirmation
        public async Task<IActionResult> Delete(int? id)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            if (id == null)
            {
                return NotFound();
            }

            var shop = await _context.Shops
                .Include(s => s.Proprietor)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (shop == null)
            {
                return NotFound();
            }

            return View(shop);
        }

        // GET: Shop/SalesReport/5 - Show sales report for a specific shop (Owner only)
        public async Task<IActionResult> SalesReport(int? id, string? month)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            if (id == null) return NotFound();

            // Load shop with sales and sale items
            var shopQuery = _context.Shops
                .Include(s => s.ShopSales)
                    .ThenInclude(ss => ss.SaleItems)
                        .ThenInclude(si => si.Product)
                .Include(s => s.Proprietor)
                .Where(s => s.Id == id)
                .AsQueryable();

            var shop = await shopQuery.FirstOrDefaultAsync();

            if (shop == null) return NotFound();

            // Parse month parameter (format: yyyy-MM) or default to current month
            DateTime monthStart;
            DateTime monthEnd;
            string selectedMonth;
            
            if (!string.IsNullOrEmpty(month) && DateTime.TryParseExact(month + "-01", "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out monthStart))
            {
                selectedMonth = month;
            }
            else
            {
                monthStart = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
                selectedMonth = monthStart.ToString("yyyy-MM");
            }
            
            monthEnd = monthStart.AddMonths(1).AddDays(-1).Date.AddDays(1).AddTicks(-1); // End of month

            // Filter sales by month
            var sales = shop.ShopSales.AsQueryable();
            sales = sales.Where(s => s.SaleDate >= monthStart && s.SaleDate <= monthEnd);

            var salesList = sales.OrderByDescending(s => s.SaleDate).ToList();

            // aggregates
            var totalSales = salesList.Count;
            var totalRevenue = salesList.Sum(s => s.TotalAmount);

            ViewBag.TotalSales = totalSales;
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.SelectedMonth = selectedMonth;
            ViewBag.MonthDisplay = monthStart.ToString("MMMM yyyy");

            // Sales by day for chart (covering the selected month)
            var days = Enumerable.Range(0, (monthEnd.Date - monthStart.Date).Days)
                .Select(i => monthStart.Date.AddDays(i))
                .ToList();

            var salesByDay = days.Select(d => new {
                date = d.ToString("yyyy-MM-dd"),
                revenue = salesList.Where(s => s.SaleDate.Date == d.Date).Sum(s => s.TotalAmount)
            }).ToList();

            ViewBag.SalesByDayJson = JsonSerializer.Serialize(salesByDay);

            // Top products in the period
            var topProducts = salesList
                .SelectMany(s => s.SaleItems)
                .GroupBy(si => new { si.ProductId, si.Product!.Name })
                .Select(g => new {
                    productId = g.Key.ProductId,
                    productName = g.Key.Name,
                    quantity = g.Sum(x => x.Quantity),
                    revenue = g.Sum(x => x.TotalPrice)
                })
                .OrderByDescending(x => x.revenue)
                .Take(10)
                .ToList();

            ViewBag.TopProductsJson = JsonSerializer.Serialize(topProducts);

            // Pass salesList subset back so view can render recent sales
            shop.ShopSales = salesList;

            return View(shop);
        }

        // GET: Shop/CustomerInfo/5 - List customers who purchased at this shop
        public async Task<IActionResult> CustomerInfo(int? id)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            if (id == null) return NotFound();

            var shop = await _context.Shops.FindAsync(id);
            if (shop == null) return NotFound();

            // Get customers from ShopSales (either linked ApplicationUser or phone entries)
            var sales = await _context.ShopSales
                .Include(s => s.Customer)
                .Where(s => s.ShopId == id)
                .ToListAsync();

            // Group by customer id, phone, or entered name. If none available, mark as anonymous.
            var customers = sales
                .GroupBy(s => s.CustomerId ?? s.CustomerPhone ?? s.CustomerName ?? "anon")
                .Select(g => new {
                    CustomerId = g.First().CustomerId,
                    Phone = g.First().CustomerPhone,
                    // Prefer captured CustomerName at sale time, then linked user's FullName, then phone
                    Name = g.First().CustomerName ?? g.First().Customer?.FullName ?? g.First().CustomerPhone ?? "Walk-in",
                    TotalSpent = g.Sum(x => x.TotalAmount),
                    TotalOrders = g.Count()
                })
                .OrderByDescending(x => x.TotalSpent)
                .ToList();

            ViewBag.ShopName = shop.Name;
            ViewBag.ShopId = shop.Id;
            return View(customers);
        }

        // GET: Shop/CustomerTransactions/5?customerId=abc&phone=123 - Get detailed buying info for a customer
        public async Task<IActionResult> CustomerTransactions(int id, string? customerId, string? phone)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var shop = await _context.Shops.FindAsync(id);
            if (shop == null) return NotFound();

            // Get all sales for this customer at this shop
            var salesQuery = _context.ShopSales
                .Include(s => s.SaleItems)
                    .ThenInclude(si => si.Product)
                .Include(s => s.Customer)
                .Where(s => s.ShopId == id);

            // Filter by customer ID or phone
            if (!string.IsNullOrEmpty(customerId))
            {
                salesQuery = salesQuery.Where(s => s.CustomerId == customerId);
            }
            else if (!string.IsNullOrEmpty(phone))
            {
                salesQuery = salesQuery.Where(s => s.CustomerPhone == phone);
            }
            else
            {
                return Json(new { success = false, message = "Customer ID or phone required" });
            }

            var sales = await salesQuery
                .OrderByDescending(s => s.SaleDate)
                .ToListAsync();

            var transactions = sales.Select(s => new
            {
                id = s.Id,
                saleDate = s.SaleDate.ToString("yyyy-MM-dd HH:mm:ss"),
                totalAmount = s.TotalAmount,
                customerName = s.CustomerName ?? s.Customer?.FullName ?? "Walk-in",
                customerPhone = s.CustomerPhone ?? s.Customer?.PhoneNumber,
                customerEmail = s.Customer?.Email,
                customerTier = s.Customer?.UserTier.ToString(),
                items = s.SaleItems.Select(si => new
                {
                    productId = si.ProductId,
                    productName = si.Product?.Name ?? "Product Not Found",
                    productDescription = si.Product?.Description,
                    productImageUrl = si.Product?.ImageUrl,
                    productCategory = si.Product?.Category,
                    quantity = si.Quantity,
                    unitPrice = si.UnitPrice,
                    totalPrice = si.TotalPrice,
                    productBuyingPrice = si.Product?.Price, // Assuming this is buying price
                    productStock = si.Product?.StockQuantity
                }).ToList()
            }).ToList();

            return Json(new
            {
                success = true,
                shopName = shop.Name,
                customerName = sales.FirstOrDefault()?.CustomerName ?? sales.FirstOrDefault()?.Customer?.FullName ?? "Walk-in",
                customerPhone = phone ?? sales.FirstOrDefault()?.CustomerPhone,
                totalTransactions = transactions.Count,
                totalSpent = transactions.Sum(t => t.totalAmount),
                transactions = transactions
            });
        }

        // GET: Shop/SalesReportCsv/5 - Export sales as CSV for a shop and month
        public async Task<IActionResult> SalesReportCsv(int id, string? month)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var shop = await _context.Shops
                .Include(s => s.ShopSales)
                    .ThenInclude(ss => ss.SaleItems)
                        .ThenInclude(si => si.Product)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (shop == null) return NotFound();

            // Parse month parameter (format: yyyy-MM) or default to current month
            DateTime monthStart;
            DateTime monthEnd;
            string selectedMonth;
            
            if (!string.IsNullOrEmpty(month) && DateTime.TryParseExact(month + "-01", "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out monthStart))
            {
                selectedMonth = month;
            }
            else
            {
                monthStart = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
                selectedMonth = monthStart.ToString("yyyy-MM");
            }
            
            monthEnd = monthStart.AddMonths(1).AddDays(-1).Date.AddDays(1).AddTicks(-1); // End of month

            var sales = shop.ShopSales.Where(s => s.SaleDate >= monthStart && s.SaleDate <= monthEnd).OrderByDescending(s => s.SaleDate).ToList();

            var sb = new StringBuilder();
            sb.AppendLine("SaleId,SaleDate,CustomerId,CustomerPhone,TotalAmount,ItemCount,Items");

            foreach (var s in sales)
            {
                var itemsDesc = string.Join("|", s.SaleItems.Select(si => $"{si.Product?.Name ?? si.ProductId.ToString()} x{si.Quantity}"));
                sb.AppendLine($"{s.Id},{s.SaleDate:O},{s.CustomerId},{s.CustomerPhone},{s.TotalAmount},{s.SaleItems.Sum(i=>i.Quantity)},\"{itemsDesc}\"");
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            var fileName = $"Shop_{id}_Sales_{selectedMonth.Replace("-", "")}.csv";
            return File(bytes, "text/csv", fileName);
        }

        // POST: Shop/Delete/5 - Confirm delete
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!await IsOwnerAsync())
            {
                return Forbid();
            }

            var shop = await _context.Shops.FindAsync(id);
            if (shop != null)
            {
                _context.Shops.Remove(shop);
                await _context.SaveChangesAsync();

                TempData["Success"] = $"Shop '{shop.Name}' has been deleted successfully.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool ShopExists(int id)
        {
            return _context.Shops.Any(e => e.Id == id);
        }
    }
}