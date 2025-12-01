using System.ComponentModel.DataAnnotations;

namespace TechHub.Models
{
    /// <summary>
    /// Tracks which users have read which messages
    /// This allows us to properly handle read status for all message types
    /// (Personal, AllUsers, TierBased, GmailUsers)
    /// </summary>
    public class MessageRead
    {
        public int Id { get; set; }
        
        [Required]
        public int MessageId { get; set; }
        public Message Message { get; set; } = null!;
        
        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser User { get; set; } = null!;
        
        public DateTime ReadDate { get; set; } = DateTime.Now;
        
        // Composite unique index to prevent duplicate read records
        // This will be configured in ApplicationDbContext
    }
}
