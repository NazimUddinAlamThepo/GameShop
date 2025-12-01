using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechHub.Models;
using TechHub.ViewModels;

namespace TechHub.Controllers
{
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProductsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(ProductCategory? category, string searchTerm, int page = 1)
        {
            const int pageSize = 12;
            
            var query = _context.Products.Where(p => p.IsActive);

            if (category.HasValue)
            {
                query = query.Where(p => p.Category == category);
            }

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(p => p.Name.Contains(searchTerm) || p.Description.Contains(searchTerm));
            }

            var totalItems = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            var products = await query
                .OrderBy(p => p.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new ProductViewModel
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
                })
                .ToListAsync();

            var viewModel = new ProductListViewModel
            {
                Products = products,
                SelectedCategory = category,
                SearchTerm = searchTerm ?? string.Empty,
                CurrentPage = page,
                TotalPages = totalPages,
                PageSize = pageSize
            };

            return View(viewModel);
        }

        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products
                .Where(p => p.Id == id && p.IsActive)
                .Select(p => new ProductViewModel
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
                })
                .FirstOrDefaultAsync();

            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(int productId, int quantity = 1)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var product = await _context.Products.FindAsync(productId);
            if (product == null || !product.IsActive || product.StockQuantity < quantity)
            {
                TempData["Error"] = "Product is not available or insufficient stock.";
                return RedirectToAction(nameof(Details), new { id = productId });
            }

            var cart = await _context.Carts
                .Include(c => c.CartItems)
                .FirstOrDefaultAsync(c => c.UserId == user.Id);

            if (cart == null)
            {
                cart = new Cart { UserId = user.Id };
                _context.Carts.Add(cart);
                await _context.SaveChangesAsync();
            }

            var existingCartItem = cart.CartItems.FirstOrDefault(ci => ci.ProductId == productId);
            if (existingCartItem != null)
            {
                if (existingCartItem.Quantity + quantity > product.StockQuantity)
                {
                    TempData["Error"] = "Insufficient stock for the requested quantity.";
                    return RedirectToAction(nameof(Details), new { id = productId });
                }
                existingCartItem.Quantity += quantity;
            }
            else
            {
                var cartItem = new CartItem
                {
                    CartId = cart.Id,
                    ProductId = productId,
                    Quantity = quantity,
                    Price = product.Price
                };
                _context.CartItems.Add(cartItem);
            }

            cart.UpdatedDate = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Product added to cart successfully!";
            return RedirectToAction(nameof(Cart));
        }

        [Authorize]
        public async Task<IActionResult> Cart()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var cart = await _context.Carts
                .Include(c => c.CartItems)
                .ThenInclude(ci => ci.Product)
                .FirstOrDefaultAsync(c => c.UserId == user.Id);

            if (cart == null)
            {
                cart = new Cart { UserId = user.Id };
                _context.Carts.Add(cart);
                await _context.SaveChangesAsync();
            }

            var viewModel = new CartViewModel
            {
                Id = cart.Id,
                CartItems = cart.CartItems.Select(ci => new CartItemViewModel
                {
                    Id = ci.Id,
                    ProductId = ci.ProductId,
                    ProductName = ci.Product.Name,
                    ProductImageUrl = ci.Product.ImageUrl,
                    Quantity = ci.Quantity,
                    Price = ci.Price,
                    TotalPrice = ci.TotalPrice,
                    AvailableStock = ci.Product.StockQuantity
                }).ToList(),
                TotalAmount = cart.TotalAmount,
                TotalItems = cart.TotalItems
            };

            return View(viewModel);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCartItem(int cartItemId, int quantity)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var cartItem = await _context.CartItems
                .Include(ci => ci.Cart)
                .Include(ci => ci.Product)
                .FirstOrDefaultAsync(ci => ci.Id == cartItemId && ci.Cart.UserId == user.Id);

            if (cartItem == null)
            {
                return NotFound();
            }

            if (quantity <= 0)
            {
                _context.CartItems.Remove(cartItem);
            }
            else if (quantity > cartItem.Product.StockQuantity)
            {
                TempData["Error"] = "Insufficient stock for the requested quantity.";
                return RedirectToAction(nameof(Cart));
            }
            else
            {
                cartItem.Quantity = quantity;
            }

            cartItem.Cart.UpdatedDate = DateTime.Now;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Cart));
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveFromCart(int cartItemId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var cartItem = await _context.CartItems
                .Include(ci => ci.Cart)
                .FirstOrDefaultAsync(ci => ci.Id == cartItemId && ci.Cart.UserId == user.Id);

            if (cartItem != null)
            {
                _context.CartItems.Remove(cartItem);
                cartItem.Cart.UpdatedDate = DateTime.Now;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Cart));
        }

        [Authorize]
        public async Task<IActionResult> Checkout()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var cart = await _context.Carts
                .Include(c => c.CartItems)
                .ThenInclude(ci => ci.Product)
                .FirstOrDefaultAsync(c => c.UserId == user.Id);

            if (cart == null || !cart.CartItems.Any())
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction(nameof(Cart));
            }

            var cartViewModel = new CartViewModel
            {
                Id = cart.Id,
                CartItems = cart.CartItems.Select(ci => new CartItemViewModel
                {
                    Id = ci.Id,
                    ProductId = ci.ProductId,
                    ProductName = ci.Product.Name,
                    ProductImageUrl = ci.Product.ImageUrl,
                    Quantity = ci.Quantity,
                    Price = ci.Price,
                    TotalPrice = ci.TotalPrice,
                    AvailableStock = ci.Product.StockQuantity
                }).ToList(),
                TotalAmount = cart.TotalAmount,
                TotalItems = cart.TotalItems
            };

            var viewModel = new CheckoutViewModel
            {
                ShippingAddress = user.Address,
                Cart = cartViewModel
            };

            return View(viewModel);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessCheckout(CheckoutViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                var cart = await _context.Carts
                    .Include(c => c.CartItems)
                    .ThenInclude(ci => ci.Product)
                    .FirstOrDefaultAsync(c => c.UserId == user.Id);

                if (cart != null)
                {
                    model.Cart = new CartViewModel
                    {
                        Id = cart.Id,
                        CartItems = cart.CartItems.Select(ci => new CartItemViewModel
                        {
                            Id = ci.Id,
                            ProductId = ci.ProductId,
                            ProductName = ci.Product.Name,
                            ProductImageUrl = ci.Product.ImageUrl,
                            Quantity = ci.Quantity,
                            Price = ci.Price,
                            TotalPrice = ci.TotalPrice,
                            AvailableStock = ci.Product.StockQuantity
                        }).ToList(),
                        TotalAmount = cart.TotalAmount,
                        TotalItems = cart.TotalItems
                    };
                }

                return View("Checkout", model);
            }

            var userCart = await _context.Carts
                .Include(c => c.CartItems)
                .ThenInclude(ci => ci.Product)
                .FirstOrDefaultAsync(c => c.UserId == user.Id);

            if (userCart == null || !userCart.CartItems.Any())
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction(nameof(Cart));
            }

            // Check stock availability
            foreach (var cartItem in userCart.CartItems)
            {
                if (cartItem.Product.StockQuantity < cartItem.Quantity)
                {
                    TempData["Error"] = $"Insufficient stock for {cartItem.Product.Name}.";
                    return RedirectToAction(nameof(Cart));
                }
            }

            // Create order
            var order = new Order
            {
                UserId = user.Id,
                OrderNumber = Guid.NewGuid().ToString("N")[..8].ToUpper(),
                TotalAmount = userCart.TotalAmount,
                ShippingAddress = model.ShippingAddress,
                Notes = model.Notes ?? string.Empty,
                Status = OrderStatus.Pending
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            // Create order items and update stock
            foreach (var cartItem in userCart.CartItems)
            {
                var orderItem = new OrderItem
                {
                    OrderId = order.Id,
                    ProductId = cartItem.ProductId,
                    Quantity = cartItem.Quantity,
                    Price = cartItem.Price,
                    ProductName = cartItem.Product.Name
                };

                _context.OrderItems.Add(orderItem);

                // Update product stock
                cartItem.Product.StockQuantity -= cartItem.Quantity;

                // Record sales history for profit tracking
                var profitPerUnit = cartItem.Price - cartItem.Product.BuyingPrice;
                var salesHistory = new UserSalesHistory
                {
                    UserId = user.Id,
                    OrderId = order.Id,
                    ProductId = cartItem.ProductId,
                    ProductName = cartItem.Product.Name,
                    Quantity = cartItem.Quantity,
                    SellingPrice = cartItem.Price,
                    BuyingPrice = cartItem.Product.BuyingPrice,
                    ProfitPerUnit = profitPerUnit,
                    TotalProfit = profitPerUnit * cartItem.Quantity,
                    SaleDate = DateTime.Now
                };

                _context.UserSalesHistory.Add(salesHistory);
            }

            // Clear cart
            _context.CartItems.RemoveRange(userCart.CartItems);
            
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Order #{order.OrderNumber} placed successfully!";
            return RedirectToAction("OrderConfirmation", new { orderNumber = order.OrderNumber });
        }

        [Authorize]
        public async Task<IActionResult> OrderConfirmation(string orderNumber)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber && o.UserId == user.Id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        [Authorize]
        public async Task<IActionResult> CartCount()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(0);
            }

            var cart = await _context.Carts
                .Include(c => c.CartItems)
                .FirstOrDefaultAsync(c => c.UserId == user.Id);

            int count = cart?.CartItems?.Sum(ci => ci.Quantity) ?? 0;
            return Json(count);
        }
    }
}
