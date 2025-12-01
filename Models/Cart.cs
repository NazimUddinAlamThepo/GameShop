using System.ComponentModel.DataAnnotations;

namespace TechHub.Models
{
    public class Cart
    {
        public int Id { get; set; }
        
        [Required]
        public string UserId { get; set; } = string.Empty;
        
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime UpdatedDate { get; set; } = DateTime.Now;
        
        // Navigation properties
        public virtual ApplicationUser User { get; set; } = null!;
        public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
        
        public decimal TotalAmount => CartItems.Sum(item => item.Price * item.Quantity);
        public int TotalItems => CartItems.Sum(item => item.Quantity);
    }
    
    public class CartItem
    {
        public int Id { get; set; }
        
        [Required]
        public int CartId { get; set; }
        
        [Required]
        public int ProductId { get; set; }
        
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1")]
        public int Quantity { get; set; }
        
        [Required]
        public decimal Price { get; set; }
        
        public DateTime AddedDate { get; set; } = DateTime.Now;
        
        // Navigation properties
        public virtual Cart Cart { get; set; } = null!;
        public virtual Product Product { get; set; } = null!;
        
        public decimal TotalPrice => Price * Quantity;
    }
}
