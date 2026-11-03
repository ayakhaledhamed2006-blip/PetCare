namespace PetCare.Controllers;

[Authorize]
public class NotificationsController : AppController
{
    private readonly INotificationService _notify;
    public NotificationsController(INotificationService notify) => _notify = notify;

    public async Task<IActionResult> Index(bool unread = false, int page = 1)
    {
        ViewBag.Unread = unread;
        return View(await _notify.ListAsync(UserId, unread, page, 15));
    }

    /// <summary>Used by the bell dropdown: unread count plus the latest items.</summary>
    [HttpGet]
    public async Task<IActionResult> Summary()
    {
        var items = await _notify.LatestAsync(UserId, 8);
        return Json(new
        {
            unread = await _notify.UnreadCountAsync(UserId),
            items = items.Select(n => new
            {
                id = n.Id, type = n.Type.ToString(), title = n.Title, message = n.Message, link = n.LinkUrl,
                isRead = n.IsRead, createdAt = n.CreatedAtUtc.TimeAgo()
            })
        });
    }

    [HttpPost]
    public async Task<IActionResult> Read(long id)
    {
        var link = await _notify.MarkReadAsync(UserId, id);
        if (link == null) return NotFound();
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest") return Json(new { link });
        return !string.IsNullOrEmpty(link) && Url.IsLocalUrl(link) ? LocalRedirect(link) : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> MarkAllRead()
    {
        await _notify.MarkAllReadAsync(UserId);
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest") return Json(new { ok = true });
        Success("All notifications marked as read.");
        return RedirectToAction(nameof(Index));
    }
}
