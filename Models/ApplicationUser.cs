/*
 * ApplicationUser - Extended user model for Easy Games platform
 * 
 * Extends ASP.NET Core Identity's IdentityUser with custom fields:
 * - First/Last names for personalization
 * - Address for shipping (optional)
 * - Owner flag for admin privileges
 * - Creation date tracking
 * - Navigation properties for cart and orders
 */

using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace TechHub.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(50)]
        public string FirstName { get; set; } = string.Empty;
        
        [Required]
        [StringLength(50)]
        public string LastName { get; set; } = string.Empty;
        
        [StringLength(200)]
        public string Address { get; set; } = string.Empty; // Optional shipping address
        
        public DateTime CreatedDate { get; set; } = DateTime.Now; // Track when user registered

    // Backwards-compatible alias used by some views (e.g. Dashboard)
    // Keep this as a computed property mapped to CreatedDate so no DB migration is required.
    public DateTime RegistrationDate => CreatedDate;
        
        public bool IsOwner { get; set; } = false; // Admin/Owner privileges flag
        
        // Navigation properties for related data
        public virtual Cart? Cart { get; set; } // User's shopping cart
        public virtual ICollection<Order> Orders { get; set; } = new List<Order>(); // Order history
        public virtual ICollection<UserSalesHistory> SalesHistory { get; set; } = new List<UserSalesHistory>(); // Sales tracking
        
        // Computed property for display purposes
        public string FullName => $"{FirstName} {LastName}";
        
        // User tier calculation based on total profits generated
        // Persisted totals (stored in DB) to avoid recalculation and support walk-in persistence
        public decimal PersistedTotalProfit { get; set; } = 0m;
        public decimal PersistedTotalSpent { get; set; } = 0m;
        public UserTier? PersistedUserTier { get; set; }

        // Computed properties (fallback to SalesHistory sums if persisted values are not present)
        public decimal TotalProfitGenerated => SalesHistory.Any() ? SalesHistory.Sum(s => s.TotalProfit) : PersistedTotalProfit;
        public decimal TotalSpent => SalesHistory.Any() ? SalesHistory.Sum(s => s.TotalRevenue) : PersistedTotalSpent;
        public int TotalOrders => Orders.Count;

        // UserTier: always compute dynamically from TotalSpent (no caching)
        public UserTier UserTier
        {
            get
            {
                // Always calculate tier based on current TotalSpent
                var totalSpent = TotalSpent;
                return totalSpent switch
                {
                    >= 500m => UserTier.Platinum,  // $500+ spent
                    >= 200m => UserTier.Gold,      // $200+ spent
                    >= 50m => UserTier.Silver,     // $50+ spent
                    _ => UserTier.Bronze           // Less than $50 spent
                };
            }
        }
        
        public string TierDisplayName => UserTier switch
        {
            UserTier.Platinum => "💎 Platinum",
            UserTier.Gold => "🥇 Gold",
            UserTier.Silver => "🥈 Silver",
            UserTier.Bronze => "🥉 Bronze",
            _ => "🥉 Bronze"
        };
    }
}
