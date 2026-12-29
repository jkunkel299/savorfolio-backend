using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using FuzzySharp;
using FuzzySharp.Extractor;
using Microsoft.IdentityModel.Tokens;
using savorfolio_backend.Interfaces;
using savorfolio_backend.Models.DTOs;
using savorfolio_backend.Models.enums;
using savorfolio_backend.Utils;

namespace savorfolio_backend.LogicLayer.WebScraper;

public partial class FallbackHeuristics(IHeuristicExtensions heuristicExtensions)
    : IFallbackHeuristics
{
    private readonly IHeuristicExtensions _heuristicExtensions =
        heuristicExtensions ?? throw new ArgumentNullException(nameof(heuristicExtensions));

    #region Title
    /// <summary>
    /// Extracts the title of the recipe from the HTML document
    /// </summary>
    /// <param name="document">The HTML document to extract the title from</param>
    /// <returns>The extracted title of the recipe, or an empty string if not found</returns>
    public string ExtractTitle(IDocument document)
    {
        string recipeTitle = "";

        var tryTitle = document.All.FirstOrDefault(e =>
            e.ClassList.Any(c => TitleRegex.IsMatch(c))
        );
        if (tryTitle != null)
        {
            recipeTitle = tryTitle?.TextContent.Trim() ?? "";
        }
        else
        {
            var metaTitle = document
                .QuerySelector("meta[property='og:title']")
                ?.GetAttribute("content");
            if (!string.IsNullOrEmpty(metaTitle))
                recipeTitle = metaTitle;
        }
        return recipeTitle;
    }
    #endregion


    #region Description
    /// <summary>
    /// Extracts the description of the recipe from the HTML document
    /// </summary>
    /// <param name="document">The HTML document to extract the description from</param>
    /// <returns>The extracted description of the recipe, or an empty string if not found</returns>
    public string ExtractDescription(IDocument document)
    {
        string recipeDescription = "";
        var tryTitle = document.All.FirstOrDefault(e =>
            e.ClassList.Any(c => TitleRegex.IsMatch(c))
        );
        var tryDescriptionElement = document.Body?.QuerySelector("[class*='recipe-description']");
        var trySummary = document.Body?.QuerySelector("[class*='summary']");

        // first, try to find an element that has a class name including "recipe-description"
        if (recipeDescription == "" && tryDescriptionElement != null)
        {
            recipeDescription = tryDescriptionElement.TextContent.Trim();
        }
        // if no match, try to find an element that has a class name including "summary"
        if (recipeDescription == "" && trySummary != null)
        {
            recipeDescription = trySummary?.TextContent.Trim() ?? "";
        }
        // if still no match, try to find elements close to the recipe title long enough to be a description
        // added does not contain "!" as the summaries usually contain this character
        if (recipeDescription == "" || !recipeDescription.Contains('!') && tryTitle != null)
        {
            for (int i = 0; i < 10; i++)
            {
                if (tryTitle?.NextElementSibling!.TextContent.Length > 30)
                {
                    recipeDescription = tryTitle.NextElementSibling!.TextContent;
                    break;
                }
                i++;
            }
        }

        return recipeDescription;
    }
    #endregion

    #region Prep/Cook Time
    /// <summary>
    /// Extracts the time (e.g., prep or cook time) near a specified label in the HTML document
    /// </summary>
    /// <param name="document">The HTML document to extract the time from</param>
    /// <param name="labelPattern">The label pattern to search for (e.g., "prep time")</param>
    /// <returns>The extracted time near the label, or an empty string if not found</returns>
    public string ExtractTimeNearLabel(IDocument document, string labelPattern)
    {
        string bestMatch;

        // find all elements that contain the label pattern
        var labelElements = document.All.Where(e =>
            e.TextContent != null
            && e.TextContent.Contains(labelPattern, StringComparison.CurrentCultureIgnoreCase)
            && e.TextContent.Any(char.IsDigit)
        );
        if (labelElements.Any())
        {
            bestMatch = _heuristicExtensions.GetBestMatch(labelElements, labelPattern);
            // trim using regex to only include the time and unit
            var matchTrim = TimeRegex.Match(bestMatch);
            if (matchTrim.Success)
            {
                return matchTrim.Value.Trim();
            }
        }
        return "";
    }
    #endregion

    #region Servings
    /// <summary>
    /// Extracts the number of servings from the HTML document
    /// </summary>
    /// <param name="document">The HTML document to extract the servings from</param>
    /// <returns>The extracted number of servings, or an empty string if not found</returns>
    public string ExtractServings(IDocument document)
    {
        // set the options for return
        string[] terms = ["servings", "yield", "yields", "serves"];

        // Access document text
        string documentText = document.Body?.TextContent ?? string.Empty;

        // Match the document text to established patterns
        var patternMatch =
            terms.FirstOrDefault(t => documentText.Contains(t, StringComparison.OrdinalIgnoreCase))
            ?? "none";

        string regexPattern = "[^0-9-]";

        var labelElements = document.All.Where(e =>
            e.TextContent != null
            && e.TextContent.Contains(patternMatch, StringComparison.OrdinalIgnoreCase)
            && e.TextContent.Any(char.IsDigit)
        );

        if (patternMatch != "none" && labelElements.Any())
        {
            string bestMatch = _heuristicExtensions.GetBestMatch(labelElements, patternMatch);
            // return bestMatch;
            // trim using regex to only include the servings number
            var matchTrim = Regex.Replace(bestMatch, regexPattern, string.Empty).Trim();
            if (!string.IsNullOrEmpty(matchTrim))
            {
                // return matchTrim;
                if (matchTrim!.Length < 4)
                    return matchTrim!;
            }
        }

        return "";
    }
    #endregion


    #region Tags
    /// <summary>
    /// Extracts various tags (e.g., recipe type, cuisine, meal type) from the HTML document
    /// </summary>
    /// <param name="document">The HTML document to extract the tags from</param>
    /// <returns>A TagStringsDTO containing the extracted tags</returns>
    public TagStringsDTO ExtractTags(IDocument document)
    {
        string documentText = document.Body?.TextContent ?? string.Empty;
        if (documentText == string.Empty)
            return new TagStringsDTO();

        // recipe type/course
        string recipe_type = _heuristicExtensions.MatchEnum<RecipeTypeTag>(document);

        // cuisine
        string cuisine = _heuristicExtensions.MatchEnum<CuisineTag>(document);

        // meal type
        string meal = _heuristicExtensions.MatchEnum<MealTag>(document);

        // dietary
        // List<string> dietary = ExtractDietaryTags(documentText);

        var recipeTags = new TagStringsDTO
        {
            Recipe_type = recipe_type,
            Cuisine = cuisine,
            Meal = meal,
            // Dietary = dietary
        };

        return recipeTags;
    }
    #endregion


    #region Dietary
    /// <summary>
    /// Extracts dietary tags (e.g., gluten-free, vegan) from the document text
    /// </summary>
    /// <param name="documentText">The text content of the HTML document</param>
    /// <returns>A list of extracted dietary tags</returns>
    [ExcludeFromCodeCoverage]
    public List<string> ExtractDietaryTags(string documentText)
    {
        List<string> dietary = [];
        var dietaryList = EnumExtensions.GetEnumList<DietaryTag>();
        var dietaryDraft = dietaryList
            .Where(tag => documentText.Contains(tag, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        foreach (var item in dietaryDraft)
        {
            ExtractedResult<string> bestTypeMatch = Process.ExtractOne(item, dietaryList);
            if (bestTypeMatch != null)
                dietary.Add(bestTypeMatch.Value);
        }
        ;
        return dietary;
    }
    #endregion

    #region Instructions
    /// <summary>
    /// Extracts the instructions from the HTML document
    /// </summary>
    /// <param name="document">The HTML document to extract the instructions from</param>
    /// <returns>A list of InstructionDTO containing the extracted instructions</returns>
    public List<InstructionDTO> ExtractInstructions(IDocument document)
    {
        string[] terms = ["Instructions", "Directions"];
        List<string> draftInstructions = [];
        List<InstructionDTO> instructionDTOs = [];
        // look for items with "instruction" in the class name
        var tryInstructionsElements = document.Body?.QuerySelectorAll(
            "[class*='instruction'] li, [class*='instruction'] ol li, [class*='instruction'] ul li, [class*='instruction'] p"
        );
        if (tryInstructionsElements != null)
        {
            draftInstructions.AddRange(
                tryInstructionsElements
                    .Select(li => li.TextContent.Trim())
                    .Where(text => !string.IsNullOrWhiteSpace(text))
            );
        }

        if (draftInstructions.Count == 0)
        {
            // if no matches, look for the element with "Instructions" or "Directions" as its text content
            // then look for ordered lists after that element
            // then look for unordered lists after that element

            // Match the content to one of the established terms
            var instructionLabel = document.All.FirstOrDefault(e =>
                terms.Any(t => e.TextContent.Trim().Equals(t, StringComparison.OrdinalIgnoreCase))
            );
            // if there's a match for the label
            if (instructionLabel != null)
            {
                // get the elements that follow the label
                var followingElements = instructionLabel
                    .ParentElement?.Children.SkipWhile(c => c != instructionLabel)
                    .Skip(1) // skip the label itself
                    .TakeWhile(c => c.Matches("div, ol, ul, li"));
                // join the elements into a string
                string insString = string.Join(
                    ", ",
                    followingElements!.Select(e => e.TextContent.Trim())
                );
                // trim whitespace
                string insStringWhitespace = WhitespaceRegex.Replace(insString, "\n");
                // remove "Step #" labels
                string insStringTrim = StepRegex.Replace(insStringWhitespace, "\n").Trim();
                // split into individual steps
                draftInstructions = [.. insStringTrim.Split("\n")];
            }
            else
            { // last resort, look for any ordered list
                var olElements = document.Body?.QuerySelectorAll("ol li");
                if (olElements != null)
                {
                    draftInstructions.AddRange(
                        olElements
                            .Select(li => li.TextContent.Trim())
                            .Where(text => !string.IsNullOrWhiteSpace(text))
                    );
                }
            }
        }
        // if still no draft instructions, return empty list
        if (draftInstructions.Count == 0)
            return [];
        // build the instruction DTO list
        for (int i = 0; i < draftInstructions.Count; i++)
        {
            var instructionItem = new InstructionDTO
            {
                StepNumber = i + 1,
                InstructionText = draftInstructions[i],
                UpdateTimestamp = DateTime.UtcNow,
            };
            instructionDTOs.Add(instructionItem);
        }

        return instructionDTOs;
    }
    #endregion


    #region Bake Temp
    /// <summary>
    /// Extracts the baking temperature from the HTML document
    /// </summary>
    /// <param name="document">The HTML document to extract the baking temperature from</param>
    /// <returns>A tuple containing the temperature and its unit (e.g., "F" or "C"), or null if not found</returns>
    public (int? temp, string? temp_unit) ExtractBakeTemp(IDocument document)
    {
        int? temp = null;
        string? temp_unit = "F";
        List<string> terms = ["Preheat"];

        // Access document text
        string documentText = document.Body?.TextContent ?? string.Empty;

        // Match the document text to established patterns
        var patternMatch =
            terms.FirstOrDefault(t => documentText.Contains(t, StringComparison.OrdinalIgnoreCase))
            ?? "none";

        var regexPattern = @"(\d{3})(\s*)?(°|degrees)?\s*([FC])?";
        var regex = new Regex(regexPattern, RegexOptions.IgnoreCase);
        var bakeTempLine = document.All.FirstOrDefault(e =>
            terms.Any(t =>
                e.TextContent.Trim().Contains(t, StringComparison.OrdinalIgnoreCase)
                && e.TextContent.Any(char.IsDigit)
            )
        );
        if (bakeTempLine?.TextContent != null)
        {
            var bakeTempLineText = bakeTempLine.TextContent;
            var matches = regex.Matches(bakeTempLineText);
            if (matches.Count == 0)
                return (null, null);

            foreach (Match match in matches)
            {
                var index = match.Index;
                var nearbyText = bakeTempLineText.Substring(
                    Math.Max(0, index - 50),
                    Math.Min(100, bakeTempLineText.Length - index)
                );

                if (terms.Any(t => nearbyText.Contains(t, StringComparison.OrdinalIgnoreCase)))
                {
                    if (int.TryParse(match.Groups[1].Value, out int val))
                    {
                        temp = val;
                        var unit = match.Groups[3].Value?.ToUpperInvariant();

                        temp_unit = string.IsNullOrEmpty(unit) ? "F" : unit; // default to F if unspecified
                        break;
                    }
                }
            }
        }
        return (temp, temp_unit);
    }
    #endregion


    #region Regex
    // Regex generation
    // [GeneratedRegex(@"\b\d+\s*(?:min|mins|minute|minutes|hr|hrs|hour|hours|sec|secs|second|seconds)\b(?:\s+\d+\s*(?:min|mins|minute|minutes|hr|hrs|hour|hours|sec|secs|second|seconds)\b)?", RegexOptions.IgnoreCase, "en-US")]
    // [ExcludeFromCodeCoverage]
    // private static partial Regex TimeRegex();
    private static readonly Regex TimeRegex = new(
        @"\b\d+\s*(?:min|mins|minute|minutes|hr|hrs|hour|hours|sec|secs|second|seconds)\b(?:\s+\d+\s*(?:min|mins|minute|minutes|hr|hrs|hour|hours|sec|secs|second|seconds)\b)?",
        RegexOptions.Compiled | RegexOptions.IgnoreCase
    );

    // [GeneratedRegex(@"recipe.*title", RegexOptions.IgnoreCase, "en-US")]
    // [ExcludeFromCodeCoverage]
    // private static partial Regex TitleRegex();
    private static readonly Regex TitleRegex = new(
        @"recipe.*title",
        RegexOptions.Compiled | RegexOptions.IgnoreCase
    );

    // [GeneratedRegex(@"\s{2,}")]
    // [ExcludeFromCodeCoverage]
    // private static partial Regex WhitespaceRegex();
    private static readonly Regex WhitespaceRegex = new(
        @"\s{2,}",
        RegexOptions.Compiled | RegexOptions.IgnoreCase
    );

    // [GeneratedRegex(@"Step\s+\d+", RegexOptions.IgnoreCase, "en-US")]
    // [ExcludeFromCodeCoverage]
    // private static partial Regex StepRegex();
    private static readonly Regex StepRegex = new(
        @"Step\s+\d+",
        RegexOptions.Compiled | RegexOptions.IgnoreCase
    );
    #endregion
}
