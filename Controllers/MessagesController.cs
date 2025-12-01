using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechHub.Models;
using TechHub.ViewModels;

namespace TechHub.Controllers
{
    [Authorize]
    public class MessagesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MessagesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Messages
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // Get messages for this user
            var messages = await _context.Messages
                .Include(m => m.Sender)
                .Where(m => !m.IsDeleted && (
                    // Personal messages to this user
                    (m.MessageType == MessageType.Personal && m.RecipientId == user.Id) ||
                    // Messages to all users
                    m.MessageType == MessageType.AllUsers ||
                    // Messages to user's tier
                    (m.MessageType == MessageType.TierBased && m.TargetTier == user.UserTier) ||
                    // Messages to Gmail users (if user has Gmail)
                    (m.MessageType == MessageType.GmailUsers && !string.IsNullOrEmpty(user.Email) && user.Email.ToLower().EndsWith("@gmail.com"))
                ))
                .OrderByDescending(m => m.SentDate)
                .ToListAsync();

            // Get read status for all messages
            var messageIds = messages.Select(m => m.Id).ToList();
            var readMessages = await _context.MessageReads
                .Where(mr => mr.UserId == user.Id && messageIds.Contains(mr.MessageId))
                .Select(mr => mr.MessageId)
                .ToListAsync();

            // Create ViewModels with read status
            var messageViewModels = messages.Select(m => new MessageViewModel
            {
                Message = m,
                IsReadByCurrentUser = readMessages.Contains(m.Id)
            }).ToList();

            return View(messageViewModels);
        }

        // GET: Messages/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var message = await _context.Messages
                .Include(m => m.Sender)
                .FirstOrDefaultAsync(m => m.Id == id && !m.IsDeleted && (
                    // Personal messages to this user
                    (m.MessageType == MessageType.Personal && m.RecipientId == user.Id) ||
                    // Messages to all users
                    m.MessageType == MessageType.AllUsers ||
                    // Messages to user's tier
                    (m.MessageType == MessageType.TierBased && m.TargetTier == user.UserTier) ||
                    // Messages to Gmail users (if user has Gmail)
                    (m.MessageType == MessageType.GmailUsers && !string.IsNullOrEmpty(user.Email) && user.Email.ToLower().EndsWith("@gmail.com"))
                ));

            if (message == null)
            {
                return NotFound();
            }

            // Check if user has read this message
            var isRead = await _context.MessageReads
                .AnyAsync(mr => mr.MessageId == message.Id && mr.UserId == user.Id);

            // Mark as read for this user using MessageReads table
            var existingRead = await _context.MessageReads
                .FirstOrDefaultAsync(mr => mr.MessageId == message.Id && mr.UserId == user.Id);
            
            if (existingRead == null)
            {
                var messageRead = new MessageRead
                {
                    MessageId = message.Id,
                    UserId = user.Id,
                    ReadDate = DateTime.Now
                };
                _context.MessageReads.Add(messageRead);
                await _context.SaveChangesAsync();
                isRead = true; // Just marked as read
            }

            var viewModel = new MessageDetailsViewModel
            {
                Message = message,
                IsReadByCurrentUser = isRead
            };

            return View(viewModel);
        }

        // POST: Messages/MarkAsRead/5
        [HttpPost]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var message = await _context.Messages
                .FirstOrDefaultAsync(m => m.Id == id && !m.IsDeleted);

            if (message != null)
            {
                var existingRead = await _context.MessageReads
                    .FirstOrDefaultAsync(mr => mr.MessageId == message.Id && mr.UserId == user.Id);
                
                if (existingRead == null)
                {
                    var messageRead = new MessageRead
                    {
                        MessageId = message.Id,
                        UserId = user.Id,
                        ReadDate = DateTime.Now
                    };
                    _context.MessageReads.Add(messageRead);
                    await _context.SaveChangesAsync();
                }
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Messages/MarkAsReadAjax/5
        // Called via AJAX to mark any message as read and return JSON result
        [HttpPost]
        public async Task<IActionResult> MarkAsReadAjax(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { success = false });
            }

            var message = await _context.Messages
                .FirstOrDefaultAsync(m => m.Id == id && !m.IsDeleted);

            if (message != null)
            {
                var existingRead = await _context.MessageReads
                    .FirstOrDefaultAsync(mr => mr.MessageId == message.Id && mr.UserId == user.Id);
                
                if (existingRead == null)
                {
                    var messageRead = new MessageRead
                    {
                        MessageId = message.Id,
                        UserId = user.Id,
                        ReadDate = DateTime.Now
                    };
                    _context.MessageReads.Add(messageRead);
                    await _context.SaveChangesAsync();
                }
            }

            return Json(new { success = true });
        }

        // GET: Get unread message count for navbar
        [HttpGet]
        public async Task<IActionResult> UnreadCount()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(0);
            }

            // Get messages that apply to this user
            var applicableMessages = await _context.Messages
                .Where(m => !m.IsDeleted && (
                    // Personal messages to this user
                    (m.MessageType == MessageType.Personal && m.RecipientId == user.Id) ||
                    // Messages to all users
                    m.MessageType == MessageType.AllUsers ||
                    // Messages to user's tier
                    (m.MessageType == MessageType.TierBased && m.TargetTier == user.UserTier) ||
                    // Messages to Gmail users
                    (m.MessageType == MessageType.GmailUsers && !string.IsNullOrEmpty(user.Email) && user.Email.ToLower().EndsWith("@gmail.com"))
                ))
                .Select(m => m.Id)
                .ToListAsync();

            // Get messages that this user has already read
            var readMessageIds = await _context.MessageReads
                .Where(mr => mr.UserId == user.Id && applicableMessages.Contains(mr.MessageId))
                .Select(mr => mr.MessageId)
                .ToListAsync();

            // Count unread messages
            var unreadCount = applicableMessages.Count - readMessageIds.Count;

            return Json(unreadCount);
        }
    }
}