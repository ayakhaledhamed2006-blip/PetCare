namespace PetCare.Services;

public class PetTypeGuide
{
    public PetSpecies Species { get; init; }
    public string Title { get; init; } = "";
    public string Icon { get; init; } = "";
    public string Summary { get; init; } = "";
    public string[] CareTips { get; init; } = Array.Empty<string>();
    public string[] DietTips { get; init; } = Array.Empty<string>();
    public string[] LifestyleNeeds { get; init; } = Array.Empty<string>();
}

public static class PetGuideData
{
    public static readonly PetTypeGuide[] Guides =
    {
        new()
        {
            Species = PetSpecies.Dog, Title = "Dogs", Icon = "bi-emoji-smile",
            Summary = "Social, active companions that thrive on routine, exercise and training.",
            CareTips = new[]
            {
                "Follow your vet's vaccination and deworming schedule and record every dose.",
                "Brush the coat weekly and check ears, teeth and nails regularly.",
                "Book a full checkup at least once a year, and twice a year for seniors.",
                "Use a collar tag or microchip so a lost dog can be returned."
            },
            DietTips = new[]
            {
                "Choose a complete food suited to the dog's age and size.",
                "Feed adult dogs two measured meals a day.",
                "Keep chocolate, grapes, onions and xylitol away from dogs.",
                "Provide fresh water at all times."
            },
            LifestyleNeeds = new[]
            {
                "Daily walks and play, with more for high-energy breeds.",
                "Several hours of company each day; long hours alone can cause stress.",
                "Early, reward-based training and socialisation."
            }
        },
        new()
        {
            Species = PetSpecies.Cat, Title = "Cats", Icon = "bi-stars",
            Summary = "Independent but affectionate, cats need enrichment, a clean litter tray and regular care.",
            CareTips = new[]
            {
                "Keep vaccines and parasite control up to date.",
                "Scoop the litter tray daily and wash it weekly.",
                "Brush long-haired cats several times a week.",
                "Schedule a yearly checkup, even for indoor cats."
            },
            DietTips = new[]
            {
                "Feed a complete cat food; cats cannot thrive on dog food.",
                "Offer small meals several times a day and measure portions.",
                "Combine wet food with dry food to support hydration.",
                "Keep lilies, onions, garlic and chocolate out of reach."
            },
            LifestyleNeeds = new[]
            {
                "Daily play sessions with toys that mimic hunting.",
                "Scratching posts and high places to climb and rest.",
                "A quiet, safe place to retreat."
            }
        }
    };
}

public class QuizAnswers
{
    [Required(ErrorMessage = "Choose the space you live in")] public string? Space { get; set; }
    [Required(ErrorMessage = "Choose your activity level")] public string? Activity { get; set; }
    [Required(ErrorMessage = "Choose how much time you have")] public string? TimeAtHome { get; set; }
    [Required(ErrorMessage = "Choose your budget")] public string? Budget { get; set; }
    [Required(ErrorMessage = "Choose your experience")] public string? Experience { get; set; }
    public bool HasYoungChildren { get; set; }
    public bool HasAllergies { get; set; }
}

public class SpeciesRecommendation
{
    public PetSpecies Species { get; init; }
    public int Score { get; init; }
    public List<string> Reasons { get; init; } = new();
    public List<string> Cautions { get; init; } = new();
}

/// <summary>Transparent rule-based scoring. No machine learning: every point is explained to the user.</summary>
public static class PetRecommender
{
    public static List<SpeciesRecommendation> Recommend(QuizAnswers a)
    {
        int dog = 50, cat = 50;
        var dogR = new List<string>(); var catR = new List<string>();
        var dogC = new List<string>(); var catC = new List<string>();

        switch (a.Space)
        {
            case "Small":
                dog -= 15; cat += 15;
                catR.Add("Cats adapt well to small homes and apartments.");
                dogC.Add("A dog in a small home needs several daily walks.");
                break;
            case "Large":
                dog += 15; dogR.Add("Your space gives a dog room to move and play.");
                break;
            default:
                dog += 3; cat += 3; break;
        }

        switch (a.Activity)
        {
            case "High": dog += 15; cat -= 5; dogR.Add("An active lifestyle suits a dog that wants daily exercise."); break;
            case "Low": dog -= 12; cat += 10; catR.Add("Cats are content with a calmer routine and indoor play."); dogC.Add("Dogs need daily walks no matter the weather."); break;
            default: dog += 3; cat += 3; break;
        }

        switch (a.TimeAtHome)
        {
            case "Little":
                dog -= 18; cat += 10;
                catR.Add("Cats cope better with long working hours.");
                dogC.Add("Dogs left alone for long hours can become stressed.");
                break;
            case "Lots": dog += 15; dogR.Add("You have the time dogs need for company, training and walks."); break;
            default: dog += 4; cat += 4; break;
        }

        switch (a.Budget)
        {
            case "Low": dog -= 8; cat += 4; dogC.Add("Dogs usually cost more in food, grooming and vet visits."); break;
            case "High": dog += 4; break;
        }

        if (a.Experience == "First")
        {
            cat += 4; dog -= 2;
            dogC.Add("Dogs benefit from early training; consider a trainer if this is your first dog.");
        }
        else if (a.Experience == "Experienced") { dog += 4; dogR.Add("Your experience helps with training a dog."); }

        if (a.HasYoungChildren)
        {
            dogC.Add("Supervise young children with any dog and choose a calm, tolerant dog.");
            catC.Add("Teach children to handle a cat gently.");
        }
        if (a.HasAllergies)
        {
            dog -= 8; cat -= 8;
            dogC.Add("Check allergies with a doctor before adopting any pet.");
            catC.Add("Cat allergies are common; check with a doctor before adopting.");
        }

        if (dogR.Count == 0) dogR.Add("Dogs are loyal and love being part of the family routine.");
        if (catR.Count == 0) catR.Add("Cats are affectionate and relatively independent companions.");

        int Clamp(int v) => Math.Max(5, Math.Min(98, v));
        return new List<SpeciesRecommendation>
        {
            new() { Species = PetSpecies.Dog, Score = Clamp(dog), Reasons = dogR, Cautions = dogC },
            new() { Species = PetSpecies.Cat, Score = Clamp(cat), Reasons = catR, Cautions = catC }
        }.OrderByDescending(r => r.Score).ToList();
    }
}
