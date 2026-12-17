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
    private class Tally
    {
        public int Dog = 50, Cat = 50;
        public readonly List<string> DogReasons = new(), CatReasons = new(), DogCautions = new(), CatCautions = new();
        public void Add(int dog, int cat) { Dog += dog; Cat += cat; }
    }

    public static List<SpeciesRecommendation> Recommend(QuizAnswers a)
    {
        var t = new Tally();
        ScoreSpace(a.Space, t);
        ScoreActivity(a.Activity, t);
        ScoreTime(a.TimeAtHome, t);
        ScoreBudget(a.Budget, t);
        ScoreExperience(a.Experience, t);
        ScoreHousehold(a, t);

        if (t.DogReasons.Count == 0) t.DogReasons.Add("Dogs are loyal and love being part of the family routine.");
        if (t.CatReasons.Count == 0) t.CatReasons.Add("Cats are affectionate and relatively independent companions.");

        return new List<SpeciesRecommendation>
        {
            new() { Species = PetSpecies.Dog, Score = Math.Clamp(t.Dog, 5, 98), Reasons = t.DogReasons, Cautions = t.DogCautions },
            new() { Species = PetSpecies.Cat, Score = Math.Clamp(t.Cat, 5, 98), Reasons = t.CatReasons, Cautions = t.CatCautions }
        }.OrderByDescending(r => r.Score).ToList();
    }

    private static void ScoreSpace(string? space, Tally t)
    {
        switch (space)
        {
            case "Small":
                t.Add(-15, 15);
                t.CatReasons.Add("Cats adapt well to small homes and apartments.");
                t.DogCautions.Add("A dog in a small home needs several daily walks.");
                break;
            case "Large": t.Add(15, 0); t.DogReasons.Add("Your space gives a dog room to move and play."); break;
            default: t.Add(3, 3); break;
        }
    }

    private static void ScoreActivity(string? activity, Tally t)
    {
        switch (activity)
        {
            case "High": t.Add(15, -5); t.DogReasons.Add("An active lifestyle suits a dog that wants daily exercise."); break;
            case "Low":
                t.Add(-12, 10);
                t.CatReasons.Add("Cats are content with a calmer routine and indoor play.");
                t.DogCautions.Add("Dogs need daily walks no matter the weather.");
                break;
            default: t.Add(3, 3); break;
        }
    }

    private static void ScoreTime(string? timeAtHome, Tally t)
    {
        switch (timeAtHome)
        {
            case "Little":
                t.Add(-18, 10);
                t.CatReasons.Add("Cats cope better with long working hours.");
                t.DogCautions.Add("Dogs left alone for long hours can become stressed.");
                break;
            case "Lots": t.Add(15, 0); t.DogReasons.Add("You have the time dogs need for company, training and walks."); break;
            default: t.Add(4, 4); break;
        }
    }

    private static void ScoreBudget(string? budget, Tally t)
    {
        switch (budget)
        {
            case "Low": t.Add(-8, 4); t.DogCautions.Add("Dogs usually cost more in food, grooming and vet visits."); break;
            case "High": t.Add(4, 0); break;
        }
    }

    private static void ScoreExperience(string? experience, Tally t)
    {
        switch (experience)
        {
            case "First":
                t.Add(-2, 4);
                t.DogCautions.Add("Dogs benefit from early training; consider a trainer if this is your first dog.");
                break;
            case "Experienced": t.Add(4, 0); t.DogReasons.Add("Your experience helps with training a dog."); break;
        }
    }

    private static void ScoreHousehold(QuizAnswers a, Tally t)
    {
        if (a.HasYoungChildren)
        {
            t.DogCautions.Add("Supervise young children with any dog and choose a calm, tolerant dog.");
            t.CatCautions.Add("Teach children to handle a cat gently.");
        }
        if (a.HasAllergies)
        {
            t.Add(-8, -8);
            t.DogCautions.Add("Check allergies with a doctor before adopting any pet.");
            t.CatCautions.Add("Cat allergies are common; check with a doctor before adopting.");
        }
    }
}
