using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using ProBix.Entity.Auth;
using ProBix.Entity.Messaging;
using ProBix.Repository;

namespace ProBix.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly IRepository<Message> _messageRepository;

        public ChatHub(IRepository<Message> messageRepository) { _messageRepository = messageRepository; }

        public override async Task OnConnectedAsync()
        {
            var userId = Context.UserIdentifier;
            Console.WriteLine($"User Connected: {userId}");// configure UserIdentifier to be sub claim
                                                           // Save connection mapping UserConnections table
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? ex)
        {
            // remove mapping
            await base.OnDisconnectedAsync(ex);
        }



        public async Task SendMessage(int conversationId, string content)
        {
            var senderId = int.Parse(Context.UserIdentifier!);
            //var userId = Guid.Parse(Context.UserIdentifier!);
            var message = new Message
            {
                ConversationId = conversationId,
                SenderId = senderId,
                Content = content,
                CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };

          var r =  await _messageRepository.AddAsync(message);

            // load DTO to send
            var dto = new
            {
                Id = message.Id,
                ConversationId = conversationId,
                SenderId = senderId,
                Content = content,
                CreatedAt = message.CreatedAt
            };

            // Broadcast to group (SignalR group named by conversationId)
            await Clients.Group(conversationId.ToString()).SendAsync("ReceiveMessage", dto);
        }

        public Task JoinConversation(string conversationId)
        {
            return Groups.AddToGroupAsync(Context.ConnectionId, conversationId);
        }
    }
}
