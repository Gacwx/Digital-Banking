using System.Security.Claims;
using DigitalBanking.Domain.Entities;
using DigitalBanking.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DigitalBanking.Api.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly IGenericRepository<ChatMessage> _chatMessagesRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ChatHub> _logger;

    public ChatHub(
        IGenericRepository<ChatMessage> chatMessagesRepository,
        IUnitOfWork unitOfWork,
        ILogger<ChatHub> logger)
    {
        _chatMessagesRepository = chatMessagesRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                     ?? Context.User?.FindFirst("sub")?.Value;
        _logger.LogInformation("User {UserId} connected to chat", userId ?? "Anonymous");
        await base.OnConnectedAsync();
    }

    public async Task SendMessageToUser(string toUserId, string message)
    {
        try
        {
            var fromUserIdString = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                   ?? Context.User?.FindFirst("sub")?.Value;

            if (string.IsNullOrWhiteSpace(fromUserIdString))
            {
                await Clients.Caller.SendAsync("Error", "Not authenticated");
                return;
            }

            if (string.IsNullOrWhiteSpace(toUserId) || string.IsNullOrWhiteSpace(message))
            {
                await Clients.Caller.SendAsync("Error", "Invalid parameters");
                return;
            }

            if (!Guid.TryParse(fromUserIdString, out var fromUserId) ||
                !Guid.TryParse(toUserId, out var toUserGuid))
            {
                await Clients.Caller.SendAsync("Error", "Invalid ID format");
                return;
            }

            var chatMessage = new ChatMessage
            {
                FromUserId = fromUserId,
                ToUserId = toUserGuid,
                Text = message,
                CreatedAt = DateTime.UtcNow
            };

            await _chatMessagesRepository.AddAsync(chatMessage);
            await _unitOfWork.SaveChangesAsync();

            var dto = new
            {
                fromUserId = fromUserId.ToString(),
                toUserId = toUserGuid.ToString(),
                text = message,
                createdAt = chatMessage.CreatedAt
            };

            await Clients.User(toUserId).SendAsync("ReceiveMessage", dto);
            await Clients.User(fromUserIdString).SendAsync("ReceiveMessage", dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending message");
            await Clients.Caller.SendAsync("Error", "Failed to send");
        }
    }
}