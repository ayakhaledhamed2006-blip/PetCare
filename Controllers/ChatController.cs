namespace PetCare.Controllers;

[Authorize(Roles = AppRoles.PetOwner + "," + AppRoles.Veterinarian)]
public class ChatController : AppController
{
    private readonly IChatService _chat;
    public ChatController(IChatService chat) => _chat = chat;

    [HttpGet]
    public async Task<IActionResult> Index(int id)
    {
        var a = await _chat.GetChatAppointmentAsync(UserId, id);
        if (a == null) return NotFound();
        await _chat.MarkReadAsync(UserId, id);
        bool isOwner = a.OwnerId == UserId;
        return View(new ChatViewModel
        {
            Appointment = a, Messages = await _chat.GetMessagesAsync(id), CurrentUserId = UserId,
            OtherName = isOwner ? "Dr. " + a.VeterinarianProfile!.User!.FullName : a.Owner!.FullName,
            BackUrl = isOwner ? $"/Owner/Appointments/Details/{id}" : $"/Vet/Appointments/Details/{id}"
        });
    }
}
