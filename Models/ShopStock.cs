/*
 * ShopStock Model - Represents inventory items in a specific shop
 * 
 * Properties:
 * - Links to shop and original product from owner inventory
 * - Shop-specific stock quantity (separate from owner's web inventory)
 * - Inherits pricing and product details from owner's inventory
 */

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TechHub.Models
{
    public class ShopStock
    {
        public int Id { get; set; }

        // Which shop this stock belongs to
        [Required]
        public int ShopId { get; set; }
        public virtual Shop? Shop { get; set; }

        // Which product from owner's inventory
        [Required]
        public int ProductId { get; set; }
        public virtual Product? Product { get; set; }

        // Shop-specific stock quantity
        public int StockQuantity { get; set; }

        // Minimum stock level for warnings
        public int MinimumStockLevel { get; set; } = 5;

        // When this item was added to shop inventory
        public DateTime DateAdded { get; set; } = DateTime.Now;

        // Last updated timestamp
        public DateTime LastUpdated { get; set; } = DateTime.Now;

        // Whether this item is currently available in the shop
        public bool IsActive { get; set; } = true;

        // Computed properties for convenience
        [NotMapped]
        public bool IsLowStock => StockQuantity <= MinimumStockLevel;

        [NotMapped]
        public decimal SellingPrice => Product?.Price ?? 0;

        [NotMapped]
        public string ProductName => Product?.Name ?? "";
    }
}