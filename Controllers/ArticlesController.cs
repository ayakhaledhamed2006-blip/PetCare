namespace PetCare.Controllers;

public class ArticlesController : AppController
{
    private readonly IContentService _content;
    public ArticlesController(IContentService content) => _content = content;

    public async Task<IActionResult> Index(string? q, string? category, PetSpecies? species, int page = 1)
    {
        var result = await _content.SearchAsync(q, category, species, true, page, 9);
        ViewBag.Q = q; ViewBag.Category = category; ViewBag.Species = species;
        return View(result);
    }

    [HttpGet("Articles/{slug}")]
    public async Task<IActionResult> Details(string slug)
    {
        var a = await _content.GetBySlugAsync(slug, true);
        if (a == null) return NotFound();
        return View(a);
    }
}
