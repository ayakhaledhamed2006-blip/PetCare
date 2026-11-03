namespace PetCare.Data.Seed;

public static class SeedArticles
{
    public static List<CareArticle> Create() => new()
    {
        Make("Your puppy's first year: a vaccination and checkup rhythm", "Health", PetSpecies.Dog,
            "What to expect at each vet visit during the first twelve months, and how to keep the dates organised.",
            "## Why the first year matters\n\nPuppies get their first protection from their mother, and it fades over the first weeks. Vaccines fill that gap, and a series of visits lets your vet check growth, teeth and parasites.\n\n## A typical rhythm\n\n- Around 6 to 8 weeks: first health check and first vaccines, plus deworming.\n- Every 3 to 4 weeks after that: booster doses until your vet confirms the series is complete.\n- Around 6 months: ask about neutering or spaying and about adult food.\n- At 12 months: a booster and a full checkup.\n\n## Keep it organised\n\nAdd each dose as a vaccination record in PetCare and set the next due date. PetCare will remind you before the date arrives.\n\nSchedules differ by country, risk and vaccine brand, so always follow your own veterinarian's plan."),
        Make("Kitten care basics: feeding, litter and the first vet visit", "Health", PetSpecies.Cat,
            "A calm checklist for the first weeks with a new kitten.",
            "## Feeding\n\nKittens need food made for growth, offered in several small meals a day. Fresh water should always be available. Change foods gradually over about a week to avoid stomach upset.\n\n## Litter\n\n- Use a shallow, low-sided tray at first.\n- Keep it away from food and water.\n- Scoop at least once a day.\n- Avoid strongly scented litter, which some kittens dislike.\n\n## First vet visit\n\nBook a checkup within the first week or two. Your vet will check weight, eyes, ears and teeth, talk about vaccines and parasite control, and answer your questions. Bring any papers from the breeder or shelter."),
        Make("How much should my dog eat? Reading portions without guesswork", "Nutrition", PetSpecies.Dog,
            "Feeding guides on the bag are a starting point. Here is how to adjust them.",
            "## Start with the label\n\nThe feeding guide on the food package gives a daily amount based on weight. Divide that amount into two meals for most adult dogs.\n\n## Adjust for the individual dog\n\nActivity, age, neutering and metabolism all change what a dog needs. Check body condition every two weeks: you should be able to feel the ribs under a thin layer of fat, and see a waist from above.\n\n## Treats count\n\nKeep treats to a small part of the daily food. If you give many treats during training, reduce meals a little.\n\nIf your dog gains or loses weight without a reason, book a checkup."),
        Make("Feeding a cat: wet, dry and how often", "Nutrition", PetSpecies.Cat,
            "Cats are small hunters who often prefer several small meals.",
            "## Meals\n\nMany adult cats do well on two to four small meals per day. Free feeding dry food can lead to weight gain in some cats, so measure portions.\n\n## Wet and dry food\n\nWet food adds water to the diet, which supports the urinary tract. Dry food is convenient and stores well. Many owners combine both.\n\n## Water\n\nCats often drink more from a wide bowl or a fountain than from a deep, narrow bowl. Place water away from the food bowl.\n\nSudden changes in appetite or thirst are a good reason to contact your vet."),
        Make("Grooming at home: brushing, nails and ears", "Grooming", null,
            "Short, regular sessions keep coats healthy and let you spot problems early.",
            "## Brushing\n\nShort-haired pets need brushing about once a week. Long-haired and double-coated pets benefit from brushing several times a week, especially during shedding seasons.\n\n## Nails\n\nTrim nails every few weeks. Cut only the clear tip. If your pet has dark nails and you cannot see the pink inner part, ask your vet or a groomer to show you how.\n\n## Ears and eyes\n\nLook at ears weekly. A little wax is normal. Redness, a bad smell, head shaking or discharge should be checked by a vet.\n\nSet a Grooming reminder in PetCare so it becomes a routine."),
        Make("Teaching a dog to come when called", "Training", PetSpecies.Dog,
            "A reliable recall starts with short, happy practice.",
            "## Build the habit indoors\n\nSay your dog's name and a cue word such as come. When the dog arrives, reward right away with a treat and praise. Practise in a quiet room first.\n\n## Add distance slowly\n\n- Move to the garden, then a quiet park on a long lead.\n- Reward every success at first, then reward some of them.\n- Never call your dog to end something fun and then scold. The dog learns that coming means trouble.\n\n## Keep sessions short\n\nFive minutes, a few times a day, works better than one long session."),
        Make("Understanding cat body language", "Behavior", PetSpecies.Cat,
            "Tails, ears and slow blinks tell you how your cat feels.",
            "## Tail\n\nA tail held upright usually means a confident, friendly cat. A puffed tail signals fear or surprise. A tail lashing from side to side often means the cat is annoyed.\n\n## Ears\n\nForward ears show interest. Flattened ears mean fear or aggression.\n\n## Slow blinks\n\nA slow blink is a relaxed greeting. You can blink slowly back.\n\n## Hiding and changes\n\nA cat that suddenly hides, stops eating or stops using the litter tray may be unwell. Contact your vet if it lasts more than a day."),
        Make("Thinking of adopting? Questions to ask yourself first", "Adoption", null,
            "A pet can live more than ten years. Check that your life and the animal fit together.",
            "## Time\n\nDogs need daily walks and company. Cats are more independent but still need play and attention every day.\n\n## Space and home\n\nCheck your rental or building rules. Consider where a pet would sleep, eat and play.\n\n## Costs\n\nFood, vaccines, parasite control, litter or leads, and unexpected vet bills all add up.\n\n## Household\n\nAsk whether anyone in your home has allergies, and how children will be taught to treat the animal gently.\n\nPetCare has a short quiz in the Pet Guide that suggests whether a dog or a cat is a better match for your lifestyle."),
        Make("Hot weather safety for pets", "Health", null,
            "Heat can become dangerous quickly. A few habits keep pets comfortable.",
            "## Water and shade\n\nAlways leave fresh water and a shaded place to rest.\n\n## Never leave a pet in a parked car\n\nTemperatures inside a car rise fast, even with windows open.\n\n## Walk at cooler times\n\nWalk dogs early in the morning or after sunset. Hot pavement can burn paws; test it with the back of your hand.\n\n## Warning signs\n\nHeavy panting, drooling, weakness, vomiting or collapse need urgent veterinary help. Move the pet to a cool place and call your vet right away.")
    };

    private static CareArticle Make(string title, string category, PetSpecies? species, string summary, string content) => new()
    {
        Title = title, Slug = UiHelpers.Slugify(title), Category = category, TargetSpecies = species,
        Summary = summary, Content = content, IsPublished = true
    };
}
