using System.ComponentModel.DataAnnotations;
using TechHub.Models;

namespace TechHub.ViewModels
{
    public class SendEmailViewModel
    {
        [Required]
        [Display(Name = "Recipient Group")]
        public EmailRecipientType RecipientType { get; set; }
        
        public UserTier? SelectedTier { get; set; }
        
        [Required]
        [StringLength(200)]
        [Display(Name = "Subject")]
        public string Subject { get; set; } = string.Empty;
        
        [Required]
        [StringLength(5000)]
        [Display(Name = "Message")]
        public string Message { get; set; } = string.Empty;
        
    public int EstimatedRecipients { get; set; }

    [Display(Name = "Custom Gmail Addresses (one per line or comma separated)")]
    public string? CustomGmailAddresses { get; set; }
    }
    
    public class UserSalesAnalyticsViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public UserTier UserTier { get; set; }
        public string TierDisplayName { get; set; } = string.Empty;
        public decimal TotalSpent { get; set; }
        public decimal TotalProfitGenerated { get; set; }
        public int TotalOrders { get; set; }
        public int TotalItems { get; set; }
        public DateTime LastOrderDate { get; set; }
        public DateTime CreatedDate { get; set; }
        public decimal AverageOrderValue { get; set; }
        public decimal ProfitPerOrder { get; set; }
    }
    
    public class UserTierSummaryViewModel
    {
        public UserTier Tier { get; set; }
        public string TierName { get; set; } = string.Empty;
        public int UserCount { get; set; }
        public decimal TotalProfit { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal AverageSpentPerUser { get; set; }
        public decimal AverageProfitPerUser { get; set; }
        public string TierColor { get; set; } = string.Empty;
    }
    
    public class SalesHistoryViewModel
    {
        public int Id { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal SellingPrice { get; set; }
        public decimal BuyingPrice { get; set; }
        public decimal ProfitPerUnit { get; set; }
        public decimal TotalProfit { get; set; }
        public decimal TotalRevenue { get; set; }
        public DateTime SaleDate { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public decimal ProfitMarginPercentage { get; set; }
    }
    
    public enum EmailRecipientType
    {
        [Display(Name = "All Users")]
        AllUsers,
        [Display(Name = "Platinum Tier")]
        PlatinumTier,
        [Display(Name = "Gold Tier")]
        GoldTier,
        [Display(Name = "Silver Tier")]
        SilverTier,
        [Display(Name = "Bronze Tier")]
        BronzeTier,
        [Display(Name = "Gmail Users")]
        GmailUsers
    }
}