using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ProBix.Hubs
{
    /// <summary>Push channel for the WhatsApp staff inbox. Server to client only: events "whatsappinbox:message" and "whatsappinbox:conversation".</summary>
    [Authorize]
    public class WhatsAppInboxHub : Hub
    {
    }
}
