/*
 * Shop Model - Represents a brick-and-mortar shop/storefront
 * 
 * Properties:
 * - Basic shop information (name, address, contact)
 * - Shop proprietor assignment
 * - Creation and management tracking
 */

using System.ComponentModel.DataAnnotations;

namespace TechHub.Models
{
    public class Shop
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [StringLength(20)]
        public string? Phone { get; set; }

        [StringLength(100)]
        public string? Email { get; set; }

        // Shop proprietor - who manages this shop
        [Required]
        public string ProprietorId { get; set; } = string.Empty;
    // Navigation property to the proprietor. Make nullable to avoid model binding
    // trying to validate the complex object when only ProprietorId is posted.
    public virtual ApplicationUser? Proprietor { get; set; }

        // Creation tracking
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public bool IsActive { get; set; } = true;

        // Navigation properties
        public virtual ICollection<ShopStock> ShopStocks { get; set; } = new List<ShopStock>();
        public virtual ICollection<ShopSale> ShopSales { get; set; } = new List<ShopSale>();
    }
}