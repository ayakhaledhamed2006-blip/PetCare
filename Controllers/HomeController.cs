using System.Diagnostics;

namespace PetCare.Controllers;

public class HomeController : AppController
{
    private readonly IContentService _content;
    private readonly IVetService _vets;
    public HomeController(IContentService content, IVetService vets) { _content = content; _vets = vets; }

    public async Task<IActionResult> Index() => View(new LandingViewModel
    {
        Articles = await _content.LatestAsync(3),
        ApprovedVets = (await _vets.ListApprovedAsync(null)).Count
    });

    [HttpGet]
    public IActionResult HttpStatus(int code)
    {
        ViewBag.Code = code;
        ViewBag.Message = code switch
        {
            404 => "We could not find that page.",
            403 => "You do not have access to this page.",
            _ => "Something went wrong."
        };
        Response.StatusCode = code;
        return View("HttpStatus");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(model: Activity.Current?.Id ?? HttpContext.TraceIdentifier);
}
