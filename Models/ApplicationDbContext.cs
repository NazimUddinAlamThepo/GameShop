using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace TechHub.Models
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Product> Products { get; set; }
        public DbSet<Cart> Carts { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<UserSalesHistory> UserSalesHistory { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<MessageRead> MessageReads { get; set; }
        public DbSet<Shop> Shops { get; set; }
        public DbSet<ShopStock> ShopStocks { get; set; }
        public DbSet<ShopSale> ShopSales { get; set; }
        public DbSet<ShopSaleItem> ShopSaleItems { get; set; }
    public DbSet<WishlistItem> WishlistItems { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Product configuration
            builder.Entity<Product>(entity =>
            {
                entity.Property(e => e.Price)
                    .HasColumnType("decimal(18,2)");
                    
                entity.Property(e => e.BuyingPrice)
                    .HasColumnType("decimal(18,2)");
            });

            // Cart configuration
            builder.Entity<Cart>(entity =>
            {
                entity.HasOne(d => d.User)
                    .WithOne(p => p.Cart)
                    .HasForeignKey<Cart>(d => d.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // CartItem configuration
            builder.Entity<CartItem>(entity =>
            {
                entity.Property(e => e.Price)
                    .HasColumnType("decimal(18,2)");

                entity.HasOne(d => d.Cart)
                    .WithMany(p => p.CartItems)
                    .HasForeignKey(d => d.CartId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(d => d.Product)
                    .WithMany(p => p.CartItems)
                    .HasForeignKey(d => d.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Order configuration
            builder.Entity<Order>(entity =>
            {
                entity.Property(e => e.TotalAmount)
                    .HasColumnType("decimal(18,2)");

                entity.HasOne(d => d.User)
                    .WithMany(p => p.Orders)
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // OrderItem configuration
            builder.Entity<OrderItem>(entity =>
            {
                entity.Property(e => e.Price)
                    .HasColumnType("decimal(18,2)");

                entity.HasOne(d => d.Order)
                    .WithMany(p => p.OrderItems)
                    .HasForeignKey(d => d.OrderId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(d => d.Product)
                    .WithMany(p => p.OrderItems)
                    .HasForeignKey(d => d.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // UserSalesHistory configuration
            builder.Entity<UserSalesHistory>(entity =>
            {
                entity.Property(e => e.SellingPrice)
                    .HasColumnType("decimal(18,2)");

                entity.Property(e => e.BuyingPrice)
                    .HasColumnType("decimal(18,2)");

                entity.Property(e => e.ProfitPerUnit)
                    .HasColumnType("decimal(18,2)");

                entity.Property(e => e.TotalProfit)
                    .HasColumnType("decimal(18,2)");

                entity.HasOne(d => d.User)
                    .WithMany(p => p.SalesHistory)
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(d => d.Order)
                    .WithMany()
                    .HasForeignKey(d => d.OrderId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.Product)
                    .WithMany()
                    .HasForeignKey(d => d.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Message configuration
            builder.Entity<Message>(entity =>
            {
                entity.HasOne(d => d.Sender)
                    .WithMany()
                    .HasForeignKey(d => d.SenderId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.Recipient)
                    .WithMany()
                    .HasForeignKey(d => d.RecipientId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // MessageRead configuration
            builder.Entity<MessageRead>(entity =>
            {
                entity.HasOne(d => d.Message)
                    .WithMany()
                    .HasForeignKey(d => d.MessageId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(d => d.User)
                    .WithMany()
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Create composite unique index to prevent duplicate read records
                entity.HasIndex(e => new { e.MessageId, e.UserId })
                    .IsUnique();
            });

            // Shop configuration
            builder.Entity<Shop>(entity =>
            {
                entity.HasOne(d => d.Proprietor)
                    .WithMany()
                    .HasForeignKey(d => d.ProprietorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ShopStock configuration
            builder.Entity<ShopStock>(entity =>
            {
                entity.HasOne(d => d.Shop)
                    .WithMany(p => p.ShopStocks)
                    .HasForeignKey(d => d.ShopId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(d => d.Product)
                    .WithMany()
                    .HasForeignKey(d => d.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Unique constraint: one product per shop
                entity.HasIndex(e => new { e.ShopId, e.ProductId })
                    .IsUnique();
            });

            // ShopSale configuration
            builder.Entity<ShopSale>(entity =>
            {
                entity.Property(e => e.SubTotal)
                    .HasColumnType("decimal(18,2)");

                entity.Property(e => e.DiscountAmount)
                    .HasColumnType("decimal(18,2)");

                entity.Property(e => e.TotalAmount)
                    .HasColumnType("decimal(18,2)");

                entity.HasOne(d => d.Shop)
                    .WithMany(p => p.ShopSales)
                    .HasForeignKey(d => d.ShopId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(d => d.Customer)
                    .WithMany()
                    .HasForeignKey(d => d.CustomerId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(d => d.ProcessedBy)
                    .WithMany()
                    .HasForeignKey(d => d.ProcessedById)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ShopSaleItem configuration
            builder.Entity<ShopSaleItem>(entity =>
            {
                entity.Property(e => e.UnitPrice)
                    .HasColumnType("decimal(18,2)");

                entity.Property(e => e.TotalPrice)
                    .HasColumnType("decimal(18,2)");

                entity.HasOne(d => d.ShopSale)
                    .WithMany(p => p.SaleItems)
                    .HasForeignKey(d => d.ShopSaleId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(d => d.Product)
                    .WithMany()
                    .HasForeignKey(d => d.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // WishlistItem configuration
            builder.Entity<WishlistItem>(entity =>
            {
                entity.HasOne(d => d.Product)
                    .WithMany()
                    .HasForeignKey(d => d.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);

                // prevent duplicate wishlist entries per user/product
                entity.HasIndex(e => new { e.UserId, e.ProductId }).IsUnique();
            });
        }
    }
}
