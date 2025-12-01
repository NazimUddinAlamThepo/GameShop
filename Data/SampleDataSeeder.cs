using TechHub.Models;
using Microsoft.AspNetCore.Identity;

namespace TechHub.Data
{
    public static class SampleDataSeeder
    {
        public static async Task SeedSampleProducts(ApplicationDbContext context)
        {
            if (context.Products.Any())
                return; // Products already exist

            var products = new List<Product>
            {
                // Books
                new Product
                {
                    Name = "The Lord of the Rings: The Fellowship of the Ring",
                    Description = "The first volume of J.R.R. Tolkien's epic fantasy trilogy. Follow Frodo and the Fellowship on their quest to destroy the One Ring.",
                    Price = 14.99m,
                    BuyingPrice = 8.50m,
                    StockQuantity = 25,
                    Category = ProductCategory.Books,
                    ImageUrl = "https://images-na.ssl-images-amazon.com/images/S/compressed.photo.goodreads.com/books/1654215925i/61215351.jpg",
                    Supplier = "Penguin Random House",
                    PurchaseDate = DateTime.Now.AddDays(-30),
                    IsActive = true
                },
                new Product
                {
                    Name = "Harry Potter and the Philosopher's Stone",
                    Description = "J.K. Rowling's magical tale of the boy wizard Harry Potter. The first book in the beloved Harry Potter series.",
                    Price = 12.99m,
                    BuyingPrice = 7.25m,
                    StockQuantity = 30,
                    Category = ProductCategory.Books,
                    ImageUrl = "https://images-na.ssl-images-amazon.com/images/S/compressed.photo.goodreads.com/books/1474154022i/3.jpg",
                    Supplier = "Scholastic Corporation",
                    PurchaseDate = DateTime.Now.AddDays(-25),
                    IsActive = true
                },
                new Product
                {
                    Name = "Dune",
                    Description = "Frank Herbert's epic science fiction masterpiece set on the desert planet Arrakis. A tale of politics, religion, and ecology.",
                    Price = 16.99m,
                    BuyingPrice = 10.50m,
                    StockQuantity = 20,
                    Category = ProductCategory.Books,
                    ImageUrl = "https://images-na.ssl-images-amazon.com/images/S/compressed.photo.goodreads.com/books/1555447414i/44767458.jpg",
                    Supplier = "Ace Books",
                    PurchaseDate = DateTime.Now.AddDays(-40),
                    IsActive = true
                },
                new Product
                {
                    Name = "The Great Gatsby",
                    Description = "F. Scott Fitzgerald's classic American novel about the Jazz Age, love, and the American Dream.",
                    Price = 11.99m,
                    BuyingPrice = 6.80m,
                    StockQuantity = 35,
                    Category = ProductCategory.Books,
                    ImageUrl = "https://images-na.ssl-images-amazon.com/images/S/compressed.photo.goodreads.com/books/1490528560i/4671.jpg",
                    Supplier = "Scribner",
                    PurchaseDate = DateTime.Now.AddDays(-35),
                    IsActive = true
                },
                new Product
                {
                    Name = "1984",
                    Description = "George Orwell's dystopian masterpiece about totalitarianism, surveillance, and the power of language.",
                    Price = 13.99m,
                    BuyingPrice = 8.00m,
                    StockQuantity = 28,
                    Category = ProductCategory.Books,
                    ImageUrl = "https://images-na.ssl-images-amazon.com/images/S/compressed.photo.goodreads.com/books/1657781256i/61439040.jpg",
                    Supplier = "Harcourt Brace",
                    PurchaseDate = DateTime.Now.AddDays(-28),
                    IsActive = true
                },

                // Games
                new Product
                {
                    Name = "Monopoly Classic Board Game",
                    Description = "The classic property trading game. Buy, sell, and trade properties to bankrupt your opponents in this timeless family game.",
                    Price = 24.99m,
                    BuyingPrice = 15.50m,
                    StockQuantity = 15,
                    Category = ProductCategory.Games,
                    ImageUrl = "https://m.media-amazon.com/images/I/81YjFWHr7ZL._AC_SL1500_.jpg",
                    Supplier = "Hasbro Inc.",
                    PurchaseDate = DateTime.Now.AddDays(-45),
                    IsActive = true
                },
                new Product
                {
                    Name = "Scrabble Word Game",
                    Description = "The classic word-building game. Create words and score points with letter tiles in this beloved family board game.",
                    Price = 19.99m,
                    StockQuantity = 18,
                    Category = ProductCategory.Games,
                    ImageUrl = "https://m.media-amazon.com/images/I/81k8pBFT4qL._AC_SL1500_.jpg",
                    IsActive = true
                },
                new Product
                {
                    Name = "Chess Set - Wooden Classic",
                    Description = "Beautiful handcrafted wooden chess set with detailed pieces. Perfect for players of all skill levels.",
                    Price = 39.99m,
                    StockQuantity = 12,
                    Category = ProductCategory.Games,
                    ImageUrl = "https://m.media-amazon.com/images/I/71f4jWcQD8L._AC_SL1500_.jpg",
                    IsActive = true
                },
                new Product
                {
                    Name = "UNO Card Game",
                    Description = "The classic card game of matching colors and numbers. Fast-paced fun for the whole family!",
                    Price = 8.99m,
                    StockQuantity = 40,
                    Category = ProductCategory.Games,
                    ImageUrl = "https://m.media-amazon.com/images/I/71uWAgu8UkL._AC_SL1500_.jpg",
                    IsActive = true
                },
                new Product
                {
                    Name = "Settlers of Catan Board Game",
                    Description = "Strategic board game of trading, building, and settling. Compete for resources and build the best settlements.",
                    Price = 49.99m,
                    StockQuantity = 8,
                    Category = ProductCategory.Games,
                    ImageUrl = "https://m.media-amazon.com/images/I/81YH9rF0EsL._AC_SL1500_.jpg",
                    IsActive = true
                },

                // Toys
                new Product
                {
                    Name = "LEGO Creator 3-in-1 Deep Sea Creatures",
                    Description = "Build a shark, squid, or angler fish with this versatile LEGO set. 3 different builds in one amazing set!",
                    Price = 79.99m,
                    BuyingPrice = 48.00m,
                    StockQuantity = 10,
                    Category = ProductCategory.Toys,
                    ImageUrl = "https://m.media-amazon.com/images/I/81QZzGJwnJL._AC_SL1500_.jpg",
                    Supplier = "LEGO Group",
                    PurchaseDate = DateTime.Now.AddDays(-20),
                    IsActive = true
                },
                new Product
                {
                    Name = "Barbie Dreamhouse Playset",
                    Description = "Three-story dollhouse with 8 rooms, working elevator, and over 70 accessories for endless imaginative play.",
                    Price = 149.99m,
                    StockQuantity = 6,
                    Category = ProductCategory.Toys,
                    ImageUrl = "https://m.media-amazon.com/images/I/81ywf0qPTcL._AC_SL1500_.jpg",
                    IsActive = true
                },
                new Product
                {
                    Name = "Hot Wheels Track Builder Unlimited",
                    Description = "Build epic race tracks with loops, curves, and jumps. Includes 2 Hot Wheels cars and building pieces.",
                    Price = 34.99m,
                    StockQuantity = 16,
                    Category = ProductCategory.Toys,
                    ImageUrl = "https://m.media-amazon.com/images/I/81f+0MWXHSL._AC_SL1500_.jpg",
                    IsActive = true
                },
                new Product
                {
                    Name = "Nerf Elite 2.0 Commander Blaster",
                    Description = "High-performance foam dart blaster with tactical accessories. Includes 12 Nerf darts for action-packed fun.",
                    Price = 24.99m,
                    StockQuantity = 22,
                    Category = ProductCategory.Toys,
                    ImageUrl = "https://m.media-amazon.com/images/I/71tgLrD4VnL._AC_SL1500_.jpg",
                    IsActive = true
                },
                new Product
                {
                    Name = "Rubik's Cube 3x3 Puzzle",
                    Description = "The classic 3x3 color-matching puzzle that started it all. Challenge your mind with this iconic brain teaser.",
                    Price = 9.99m,
                    StockQuantity = 50,
                    Category = ProductCategory.Toys,
                    ImageUrl = "https://m.media-amazon.com/images/I/61YQU%2BQqHoL._AC_SL1200_.jpg",
                    IsActive = true
                }
            };

            context.Products.AddRange(products);
            await context.SaveChangesAsync();
        }

        public static async Task SeedOwnerUser(UserManager<ApplicationUser> userManager)
        {
            const string ownerEmail = "owner@easygames.com";
            const string ownerPassword = "Owner123!";

            var ownerUser = await userManager.FindByEmailAsync(ownerEmail);
            if (ownerUser == null)
            {
                ownerUser = new ApplicationUser
                {
                    UserName = ownerEmail,
                    Email = ownerEmail,
                    FirstName = "Easy Games",
                    LastName = "Admin",
                    Address = "123 Game Street, Fun City, FC 12345",
                    IsOwner = true,
                    EmailConfirmed = true,
                    CreatedDate = DateTime.Now
                };

                var result = await userManager.CreateAsync(ownerUser, ownerPassword);
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException($"Failed to create owner user: {string.Join(", ", result.Errors.Select(e => e.Description))}");
                }
            }
            else if (!ownerUser.IsOwner)
            {
                ownerUser.IsOwner = true;
                await userManager.UpdateAsync(ownerUser);
            }
        }
    }
}
