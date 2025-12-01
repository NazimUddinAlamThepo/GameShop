using System.ComponentModel.DataAnnotations;

namespace TechHub.Models
{
    public class WishlistItem
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public int ProductId { get; set; }

        public DateTime AddedAt { get; set; } = DateTime.Now;

        // Navigation
        public virtual Product? Product { get; set; }
    }
}
