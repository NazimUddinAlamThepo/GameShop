using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechHub.Models;

namespace TechHub.Controllers
{
    [Authorize]
    public class WishlistController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly ILogger<WishlistController> _logger;

        public WishlistController(ApplicationDbContext db, ILogger<WishlistController> logger)
        {
            _db = db;
            _logger = logger;
        }

        // GET: /Wishlist
        public async Task<IActionResult> Index()
        {
            var userId = User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (userId == null) return Challenge();

            var items = await _db.Set<WishlistItem>()
                .Include(w => w.Product)
                .Where(w => w.UserId == userId)
                .OrderByDescending(w => w.AddedAt)
                .ToListAsync();

            return View(items);
        }

        // POST: /Wishlist/Add/5
        [HttpPost]
        public async Task<IActionResult> Add(int id)
        {
            var userId = User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (userId == null) return Json(new { success = false, message = "Not authenticated" });

            var exists = await _db.Set<WishlistItem>().AnyAsync(w => w.UserId == userId && w.ProductId == id);
            if (!exists)
            {
                var item = new WishlistItem { UserId = userId, ProductId = id };
                _db.Add(item);
                await _db.SaveChangesAsync();
            }

            // Return JSON for AJAX, or redirect if not AJAX
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" || Request.Headers["Content-Type"].ToString().Contains("application/json"))
            {
                return Json(new { success = true });
            }
            return RedirectToAction("Index");
        }

        // POST: /Wishlist/Remove/5
        [HttpPost]
        public async Task<IActionResult> Remove(int id)
        {
            var userId = User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (userId == null) return Json(new { success = false, message = "Not authenticated" });

            var item = await _db.Set<WishlistItem>().FirstOrDefaultAsync(w => w.UserId == userId && w.ProductId == id);
            if (item != null)
            {
                _db.Remove(item);
                await _db.SaveChangesAsync();
            }

            // Return JSON for AJAX, or redirect if not AJAX
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" || Request.Headers["Content-Type"].ToString().Contains("application/json"))
            {
                return Json(new { success = true });
            }
            return RedirectToAction("Index");
        }

        // GET: /Wishlist/GetWishlistProductIds - Returns array of product IDs in user's wishlist
        [HttpGet]
        public async Task<IActionResult> GetWishlistProductIds()
        {
            var userId = User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (userId == null) return Json(new int[] { });

            var productIds = await _db.Set<WishlistItem>()
                .Where(w => w.UserId == userId)
                .Select(w => w.ProductId)
                .ToListAsync();

            return Json(productIds);
        }

        // GET: /Wishlist/Count
        [HttpGet]
        public async Task<IActionResult> Count()
        {
            var userId = User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (userId == null) return Json(0);

            var count = await _db.Set<WishlistItem>().CountAsync(w => w.UserId == userId);
            return Json(count);
        }

        // POST: /Wishlist/MoveToCart/5
        [HttpPost]
        public async Task<IActionResult> MoveToCart(int id)
        {
            var userId = User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (userId == null) return Challenge();

            // Find wishlist item
            var item = await _db.Set<WishlistItem>().FirstOrDefaultAsync(w => w.UserId == userId && w.ProductId == id);
            if (item == null) return NotFound();

            // Add to cart: simple cart creation if needed
            var cart = await _db.Carts.FirstOrDefaultAsync(c => c.UserId == userId);
            if (cart == null)
            {
                cart = new Cart { UserId = userId };
                _db.Carts.Add(cart);
                await _db.SaveChangesAsync();
            }

            // Add cart item (if exists increment quantity)
            var cartItem = await _db.CartItems.FirstOrDefaultAsync(ci => ci.CartId == cart.Id && ci.ProductId == id);
            if (cartItem == null)
            {
                cartItem = new CartItem { CartId = cart.Id, ProductId = id, Quantity = 1, Price = (await _db.Products.FindAsync(id))?.Price ?? 0m };
                _db.CartItems.Add(cartItem);
            }
            else
            {
                cartItem.Quantity += 1;
            }

            // Remove wishlist item
            _db.Remove(item);
            await _db.SaveChangesAsync();

            return Json(new { success = true });
        }
    }
}
