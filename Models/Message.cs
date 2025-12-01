using System.ComponentModel.DataAnnotations;

namespace TechHub.Models
{
    public class Message
    {
        public int Id { get; set; }
        
        [Required]
        public string Subject { get; set; } = string.Empty;
        
        [Required]
        public string Content { get; set; } = string.Empty;
        
        [Required]
        public string SenderId { get; set; } = string.Empty;
        public ApplicationUser Sender { get; set; } = null!;
        
        public string? RecipientId { get; set; }
        public ApplicationUser? Recipient { get; set; }
        
        [Required]
        public MessageType MessageType { get; set; }
        
        public UserTier? TargetTier { get; set; }
        
        public DateTime SentDate { get; set; } = DateTime.Now;
        
        public bool IsRead { get; set; } = false;
        
        public bool IsDeleted { get; set; } = false;
    }
    
    public enum MessageType
    {
        Personal,    // Sent to specific user
        AllUsers,    // Sent to all users
        TierBased,   // Sent to specific tier
        GmailUsers   // Sent to Gmail users
    }
}