using Microsoft.AspNetCore.SignalR;

namespace PetCare.Hubs;

/// <summary>Pushes new notifications to a user. Messages are addressed with Clients.User(userId),
/// so a notification can only ever reach its intended recipient.</summary>
[Authorize]
public class NotificationHub : Hub
{
}
