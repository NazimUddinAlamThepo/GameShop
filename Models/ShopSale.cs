/*
 * ShopSale Model - Represents a point-of-sale transaction in a shop
 * 
 * Properties:
 * - Transaction details (items, quantities, pricing)
 * - Customer information (phone number for discounts)
 * - Payment and discount tracking
 */

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TechHub.Models
{
    public class ShopSale
    {
        public int Id { get; set; }

        // Which shop made this sale
        [Required]
        public int ShopId { get; set; }
        public virtual Shop Shop { get; set; } = null!;

        // Customer information (optional - can purchase without signup)
        public string? CustomerId { get; set; }
        public virtual ApplicationUser? Customer { get; set; }

        // Customer phone number for discount lookup
        [StringLength(20)]
        public string? CustomerPhone { get; set; }

    // Name provided at time of sale (when proprietor enters a name for a walk-in)
    [StringLength(200)]
    public string? CustomerName { get; set; }

        // Sale totals
        [Column(TypeName = "decimal(18,2)")]
        public decimal SubTotal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        // Customer tier at time of sale (for discount calculation)
        public UserTier? CustomerTier { get; set; }

        // Sale timestamp
        public DateTime SaleDate { get; set; } = DateTime.Now;

        // Who processed the sale
        [Required]
        public string ProcessedById { get; set; } = string.Empty;
        public virtual ApplicationUser ProcessedBy { get; set; } = null!;

        // Sale items
        public virtual ICollection<ShopSaleItem> SaleItems { get; set; } = new List<ShopSaleItem>();
    }

    public class ShopSaleItem
    {
        public int Id { get; set; }

        // Which sale this item belongs to
        [Required]
        public int ShopSaleId { get; set; }
        public virtual ShopSale ShopSale { get; set; } = null!;

        // Which product was sold
        [Required]
        public int ProductId { get; set; }
        public virtual Product Product { get; set; } = null!;

        // Sale details
        public int Quantity { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice { get; set; }
    }
}