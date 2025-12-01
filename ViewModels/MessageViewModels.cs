using TechHub.Models;

namespace TechHub.ViewModels
{
    public class MessageViewModel
    {
        public Message Message { get; set; } = null!;
        public bool IsReadByCurrentUser { get; set; }
    }

    public class MessageDetailsViewModel
    {
        public Message Message { get; set; } = null!;
        public bool IsReadByCurrentUser { get; set; }
    }
}