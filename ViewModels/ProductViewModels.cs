/*
 * Product ViewModels - Data transfer objects for product-related operations
 * 
 * These models handle data between the controller and views for:
 * - Product management (CRUD operations)
 * - Shopping cart functionality  
 * - Checkout process
 * - Product listing and filtering
 */

using System.ComponentModel.DataAnnotations;
using TechHub.Models;

namespace TechHub.ViewModels
{
    // ViewModel for product management (create/edit forms)
    public class ProductViewModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Selling price must be greater than 0")]
        [Display(Name = "Selling Price")]
        public decimal Price { get; set; }

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Buying price must be greater than 0")]
        [Display(Name = "Buying Price")]
        public decimal BuyingPrice { get; set; }

        [Required]
        [Range(0, int.MaxValue, ErrorMessage = "Stock quantity cannot be negative")]
        [Display(Name = "Stock Quantity")]
        public int StockQuantity { get; set; }

        [Required]
        public ProductCategory Category { get; set; }

        [Display(Name = "Image URL")]
        public string ImageUrl { get; set; } = string.Empty;

        [StringLength(200)]
        [Display(Name = "Supplier")]
        public string Supplier { get; set; } = string.Empty;

        [Display(Name = "Purchase Date")]
        [DataType(DataType.Date)]
        public DateTime PurchaseDate { get; set; } = DateTime.Now;

        [Display(Name = "Is Active")]
        public bool IsActive { get; set; } = true;

        public DateTime CreatedDate { get; set; }

        // Calculated properties for financial analysis
        [Display(Name = "Profit Per Unit")]
        public decimal ProfitPerUnit => Price - BuyingPrice;
        
        [Display(Name = "Profit Margin %")]
        public decimal ProfitMarginPercentage => Price > 0 ? (ProfitPerUnit / Price) * 100 : 0;
        
        [Display(Name = "Markup %")]
        public decimal MarkupPercentage => BuyingPrice > 0 ? (ProfitPerUnit / BuyingPrice) * 100 : 0;
        
        [Display(Name = "Total Inventory Value")]
        public decimal TotalInventoryValue => BuyingPrice * StockQuantity;
        
        [Display(Name = "Potential Revenue")]
        public decimal PotentialRevenue => Price * StockQuantity;
        
        [Display(Name = "Total Potential Profit")]
        public decimal TotalPotentialProfit => ProfitPerUnit * StockQuantity;
    }

    // ViewModel for product listing page with filtering and pagination
    public class ProductListViewModel
    {
        public IEnumerable<ProductViewModel> Products { get; set; } = new List<ProductViewModel>();
        public ProductCategory? SelectedCategory { get; set; } // Filter by category
        public string SearchTerm { get; set; } = string.Empty; // Search by name/description
        public int CurrentPage { get; set; } = 1; // Current page number
        public int TotalPages { get; set; } = 1; // Total pages for pagination
        public int PageSize { get; set; } = 12; // Products per page
    }

    // ViewModel for shopping cart display
    public class CartViewModel
    {
        public int Id { get; set; }
        public ICollection<CartItemViewModel> CartItems { get; set; } = new List<CartItemViewModel>();
        public decimal TotalAmount { get; set; } // Sum of all item totals
        public int TotalItems { get; set; } // Count of items in cart
    }

    // ViewModel for individual cart items
    public class CartItemViewModel
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string ProductImageUrl { get; set; } = string.Empty;
        public int Quantity { get; set; } // How many of this product
        public decimal Price { get; set; } // Price per unit
        public decimal TotalPrice { get; set; } // Quantity × Price
        public int AvailableStock { get; set; } // Stock available for purchase
    }

    // ViewModel for checkout process
    public class CheckoutViewModel
    {
        [StringLength(200)]
        [Display(Name = "Shipping Address")]
        public string ShippingAddress { get; set; } = string.Empty; // Optional delivery address

        [StringLength(500)]
        public string Notes { get; set; } = string.Empty; // Optional order notes/contact info

        public CartViewModel Cart { get; set; } = new CartViewModel(); // Cart contents being purchased
    }

    // ViewModel for product sales analysis (top-selling products)
    public class ProductSalesAnalysisViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public int TotalSold { get; set; } // Total quantity sold this month
        public decimal TotalRevenue { get; set; } // Total revenue from this product this month
        public int CurrentStock { get; set; } // Current available stock
        public decimal SellingPrice { get; set; } // Current selling price
        public string Supplier { get; set; } = string.Empty;
        public bool NeedsRestock => CurrentStock <= 5; // Helper property for restocking alerts
    }

    // ViewModel for the complete stock page with analysis
    public class StockManagementViewModel
    {
        public IEnumerable<ProductViewModel> Products { get; set; } = new List<ProductViewModel>();
        public IEnumerable<ProductSalesAnalysisViewModel> TopSellingProducts { get; set; } = new List<ProductSalesAnalysisViewModel>();
        public string AnalysisPeriod { get; set; } = string.Empty; // e.g., "October 2025"
    }
}
