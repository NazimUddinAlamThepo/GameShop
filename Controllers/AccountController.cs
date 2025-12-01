using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechHub.Models;
using TechHub.ViewModels;

namespace TechHub.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;

        public AccountController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        [HttpGet]
        public IActionResult Login(string returnUrl = null!)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null!)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (ModelState.IsValid)
            {
                // Find user by email first, then use their username for login
                var user = await _userManager.FindByEmailAsync(model.Email);
                if (user != null)
                {
                    var result = await _signInManager.PasswordSignInAsync(user.UserName!, model.Password, model.RememberMe, lockoutOnFailure: false);
                    if (result.Succeeded)
                    {
                        return RedirectToLocal(returnUrl);
                    }
                }
                
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return View(model);
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = new ApplicationUser
                {
                    UserName = model.Email,
                    Email = model.Email,
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    Address = model.Address
                };

                var result = await _userManager.CreateAsync(user, model.Password);
                if (result.Succeeded)
                {
                    await _signInManager.SignInAsync(user, isPersistent: false);
                    return RedirectToAction("Index", "Home");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        private IActionResult RedirectToLocal(string returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            else
            {
                return RedirectToAction("Index", "Home");
            }
        }

        [Authorize]
        public async Task<IActionResult> Orders()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .Where(o => o.UserId == user.Id)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        [Authorize]
        public async Task<IActionResult> Dashboard()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            // Get user with sales history
            var userWithHistory = await _context.Users
                .Include(u => u.SalesHistory)
                .ThenInclude(sh => sh.Product)
                .FirstOrDefaultAsync(u => u.Id == user.Id);

            if (userWithHistory == null)
            {
                return Challenge();
            }

            // Calculate dashboard statistics
            var totalOrders = await _context.Orders
                .Where(o => o.UserId == user.Id)
                .CountAsync();

            var totalSpent = userWithHistory.SalesHistory.Sum(sh => sh.TotalRevenue);
            var totalProfitGenerated = userWithHistory.TotalProfitGenerated;
            var customerTier = userWithHistory.UserTier;
            var tierDisplayName = userWithHistory.TierDisplayName;

            var recentOrders = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .Where(o => o.UserId == user.Id)
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .ToListAsync();

            var mostPurchasedProducts = userWithHistory.SalesHistory
                .GroupBy(sh => sh.Product)
                .Select(g => new
                {
                    Product = g.Key,
                    TotalQuantity = g.Sum(sh => sh.Quantity),
                    TotalSpent = g.Sum(sh => sh.TotalRevenue)
                })
                .OrderByDescending(p => p.TotalQuantity)
                .Take(5)
                .ToList();

            var dashboardData = new
            {
                User = userWithHistory,
                TotalOrders = totalOrders,
                TotalSpent = totalSpent,
                TotalProfitGenerated = totalProfitGenerated,
                CustomerTier = customerTier,
                TierDisplayName = tierDisplayName,
                RecentOrders = recentOrders,
                MostPurchasedProducts = mostPurchasedProducts
            };

            return View(dashboardData);
        }

        [Authorize]
        public async Task<IActionResult> PurchaseHistory()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var salesHistory = await _context.UserSalesHistory
                .Include(sh => sh.Product)
                .Include(sh => sh.Order)
                .Where(sh => sh.UserId == user.Id)
                .OrderByDescending(sh => sh.SaleDate)
                .ToListAsync();

            // Group by order for better display
            var groupedHistory = salesHistory
                .GroupBy(sh => sh.Order)
                .Select(g => new
                {
                    Order = g.Key,
                    Items = g.ToList(),
                    TotalAmount = g.Sum(sh => sh.TotalRevenue),
                    TotalProfit = g.Sum(sh => sh.TotalProfit)
                })
                .OrderByDescending(g => g.Order?.OrderDate ?? DateTime.MinValue)
                .ToList();

            return View(groupedHistory);
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> UpdateProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var model = new UpdateProfileViewModel
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email ?? string.Empty,
                Address = user.Address ?? string.Empty,
                PhoneNumber = user.PhoneNumber
            };

            return View(model);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(UpdateProfileViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            // Check if email is being changed and if it's already taken by another user
            if (user.Email != model.Email)
            {
                var existingUser = await _userManager.FindByEmailAsync(model.Email);
                if (existingUser != null && existingUser.Id != user.Id)
                {
                    ModelState.AddModelError("Email", "This email address is already taken by another user.");
                    return View(model);
                }
            }

            // Update user properties
            user.FirstName = model.FirstName;
            user.LastName = model.LastName;
            user.Email = model.Email;
            user.Address = model.Address;
            user.PhoneNumber = model.PhoneNumber;

            // If email changed, update username for users who use email as username
            if (user.UserName == user.Email || user.UserName?.Contains("@") == true)
            {
                user.UserName = model.Email;
            }

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                // Update database context as well
                await _context.SaveChangesAsync();
                TempData["Success"] = "Your profile has been updated successfully.";
                return RedirectToAction("Dashboard");
            }
            else
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View(model);
            }
        }

        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (result.Succeeded)
            {
                // Sign in the user again to refresh the security stamp
                await _signInManager.RefreshSignInAsync(user);
                TempData["Success"] = "Your password has been changed successfully.";
                return RedirectToAction("Dashboard");
            }
            else
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View(model);
            }
        }
    }
}
