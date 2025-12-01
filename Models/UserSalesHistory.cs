using System.ComponentModel.DataAnnotations;

namespace TechHub.Models
{
    public class UserSalesHistory
    {
        public int Id { get; set; }
        
        [Required]
        public string UserId { get; set; } = string.Empty;
        
    // OrderId is optional for POS sales (we may record ShopSale separately)
    public int? OrderId { get; set; }
        
        [Required]
        public int ProductId { get; set; }
        
        [Required]
        [StringLength(100)]
        public string ProductName { get; set; } = string.Empty;
        
        [Required]
        public int Quantity { get; set; }
        
        [Required]
        public decimal SellingPrice { get; set; }
        
        [Required]
        public decimal BuyingPrice { get; set; }
        
        [Required]
        public decimal ProfitPerUnit { get; set; }
        
        [Required]
        public decimal TotalProfit { get; set; }
        
        public DateTime SaleDate { get; set; } = DateTime.Now;
        
        // Navigation properties
        public virtual ApplicationUser User { get; set; } = null!;
    public virtual Order? Order { get; set; }
        public virtual Product Product { get; set; } = null!;
        
        // Calculated properties
        public decimal TotalRevenue => SellingPrice * Quantity;
        public decimal ProfitMarginPercentage => SellingPrice > 0 ? (ProfitPerUnit / SellingPrice) * 100 : 0;
    }
    
    public enum UserTier
    {
        Bronze,
        Silver, 
        Gold,
        Platinum
    }
}