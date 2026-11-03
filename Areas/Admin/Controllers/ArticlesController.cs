namespace PetCare.Areas.Admin.Controllers;

public class ArticlesController : AdminAreaController
{
    private readonly IContentService _content;
    public ArticlesController(IContentService content) => _content = content;

    public async Task<IActionResult> Index(string? q, string? category, int page = 1)
    {
        ViewBag.Q = q; ViewBag.Category = category;
        return View(await _content.SearchAsync(q, category, null, false, page, 10));
    }

    [HttpGet] public IActionResult Create() => View("Form", new ArticleFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(ArticleFormViewModel vm)
    {
        vm.Id = 0;
        if (!ModelState.IsValid) return View("Form", vm);
        var r = await _content.SaveAsync(UserId, vm);
        if (!r.Succeeded) { ModelState.AddModelError("", r.Error!); return View("Form", vm); }
        Success("Article created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var a = await _content.GetByIdAsync(id);
        if (a == null) return NotFound();
        return View("Form", new ArticleFormViewModel
        { Id = a.Id, Title = a.Title, Summary = a.Summary, Content = a.Content, Category = a.Category, TargetSpecies = a.TargetSpecies, IsPublished = a.IsPublished });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, ArticleFormViewModel vm)
    {
        vm.Id = id;
        if (!ModelState.IsValid) return View("Form", vm);
        var r = await _content.SaveAsync(UserId, vm);
        if (!r.Succeeded) { if (r.Error == "Article not found.") return NotFound(); ModelState.AddModelError("", r.Error!); return View("Form", vm); }
        Success("Article updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Toggle(int id)
    {
        var r = await _content.TogglePublishAsync(UserId, id);
        if (r.Succeeded) Success("Publish status changed."); else Failure(r.Error!);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await _content.DeleteAsync(UserId, id);
        if (r.Succeeded) Success("Article deleted."); else Failure(r.Error!);
        return RedirectToAction(nameof(Index));
    }
}
