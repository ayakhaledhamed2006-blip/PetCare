namespace PetCare.Areas.Owner.Controllers;

/// <summary>Pet-care dashboard (PC-08, FR14) and pet-type quiz (FR15).</summary>
public class GuideController : OwnerAreaController
{
    private readonly IContentService _content;
    private readonly IPetService _pets;
    public GuideController(IContentService content, IPetService pets) { _content = content; _pets = pets; }

    public async Task<IActionResult> Index(PetSpecies? species, string? category, string? q, int page = 1)
    {
        // Default to the species of the owner's pets when nothing was chosen.
        var myPets = await _pets.ListAsync(UserId, null, null, "name");
        ViewBag.MySpecies = myPets.Select(p => p.Species).Distinct().ToList();
        ViewBag.Species = species; ViewBag.Category = category; ViewBag.Q = q;
        ViewBag.Guides = species.HasValue ? PetGuideData.Guides.Where(g => g.Species == species.Value).ToArray() : PetGuideData.Guides;
        return View(await _content.SearchAsync(q, category, species, true, page, 6));
    }

    [HttpGet] public IActionResult Quiz() => View(new QuizViewModel());

    [HttpPost]
    public IActionResult Quiz(QuizViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);
        vm.Results = PetRecommender.Recommend(vm.Answers);
        return View(vm);
    }
}
