using System.ComponentModel.DataAnnotations;

namespace TechHub.Models
{
    public class Product
    {
        public int Id { get; set; }
        
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;
        
        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;
        
        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Selling price must be greater than 0")]
        public decimal Price { get; set; }
        
        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Buying price must be greater than 0")]
        public decimal BuyingPrice { get; set; }
        
        [Required]
        [Range(0, int.MaxValue, ErrorMessage = "Stock quantity cannot be negative")]
        public int StockQuantity { get; set; }
        
        [Required]
        public ProductCategory Category { get; set; }
        
        public string ImageUrl { get; set; } = string.Empty;
        
        [StringLength(200)]
        public string Supplier { get; set; } = string.Empty;
        
        public DateTime PurchaseDate { get; set; } = DateTime.Now;
        
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        
        public bool IsActive { get; set; } = true;
        
        // Calculated properties for financial analysis
        public decimal ProfitPerUnit => Price - BuyingPrice;
        public decimal ProfitMarginPercentage => Price > 0 ? (ProfitPerUnit / Price) * 100 : 0;
        public decimal MarkupPercentage => BuyingPrice > 0 ? (ProfitPerUnit / BuyingPrice) * 100 : 0;
        public decimal TotalInventoryValue => BuyingPrice * StockQuantity;
        public decimal PotentialRevenue => Price * StockQuantity;
        public decimal TotalPotentialProfit => ProfitPerUnit * StockQuantity;
        
        // Navigation properties
        public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
        public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
    
    public enum ProductCategory
    {
        Books,
        Games,
        Toys
    }
}
