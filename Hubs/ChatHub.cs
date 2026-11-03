using Microsoft.AspNetCore.SignalR;

namespace PetCare.Hubs;

/// <summary>Real-time consultation chat. Every call re-checks that the caller is the owner or the
/// veterinarian of the appointment, so a user cannot join or write in someone else's conversation.</summary>
[Authorize(Roles = AppRoles.PetOwner + "," + AppRoles.Veterinarian)]
public class ChatHub : Hub
{
    private readonly IChatService _chat;
    public ChatHub(IChatService chat) => _chat = chat;

    private string UserId => Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private static string Group(int appointmentId) => $"appointment:{appointmentId}";

    public async Task Join(int appointmentId)
    {
        var a = await _chat.GetChatAppointmentAsync(UserId, appointmentId);
        if (a == null) throw new HubException("This conversation is not available.");
        await Groups.AddToGroupAsync(Context.ConnectionId, Group(appointmentId));
        await _chat.MarkReadAsync(UserId, appointmentId);
    }

    public async Task Send(int appointmentId, string content)
    {
        var result = await _chat.SendAsync(UserId, appointmentId, content);
        if (!result.Succeeded) throw new HubException(result.Error ?? "Message not sent.");
        var m = result.Value!;
        await Clients.Group(Group(appointmentId)).SendAsync("ReceiveMessage", new
        {
            id = m.Id, senderId = m.SenderId, sender = m.Sender?.FullName, content = m.Content,
            sentAt = m.SentAtUtc.ToLocalString("dd MMM, HH:mm")
        });
    }

    public Task MarkRead(int appointmentId) => _chat.MarkReadAsync(UserId, appointmentId);
}
