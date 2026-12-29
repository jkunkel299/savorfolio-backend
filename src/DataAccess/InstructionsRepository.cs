/* Data access layer to Instructions entity */

using Microsoft.EntityFrameworkCore;
using savorfolio_backend.Data;
using savorfolio_backend.Interfaces;
using savorfolio_backend.Models;
using savorfolio_backend.Models.DTOs;

namespace savorfolio_backend.DataAccess;

public class InstructionsRepository(AppDbContext context) : IInstructionsRepository
{
    private readonly AppDbContext _context = context;

    /// <summary>
    /// Adds new instructions for a recipe
    /// </summary>
    /// <param name="instructionsData">List of instruction data to add</param>
    /// <param name="recipeId">ID of the recipe for which instructions are being added</param>
    /// <param name="sectionsData">List of section data related to the instructions</param>
    /// <returns>Number of affected rows</returns>
    public int AddNewRecipeIns(
        List<InstructionDTO> instructionsData,
        int recipeId,
        List<SectionDTO>? sectionsData
    )
    {
        // for each instruction in the list, create a new row in the Instructions table
        foreach (InstructionDTO instruction in instructionsData)
        {
            int? sectionId = null;

            if (sectionsData!.Count != 0 && !string.IsNullOrEmpty(instruction.SectionName))
            {
                var matchedSection = sectionsData.FirstOrDefault(s =>
                    string.Equals(
                        s.SectionName,
                        instruction.SectionName,
                        StringComparison.OrdinalIgnoreCase
                    )
                );

                sectionId = matchedSection?.Id;
            }
            var newInstruction = new Instruction
            {
                RecipeId = recipeId,
                SectionId = sectionId,
                StepNumber = instruction.StepNumber,
                InstructionText = instruction.InstructionText,
                UpdateTimestamp = DateTime.UtcNow,
            };
            Console.WriteLine(
                $"Adding instruction step {newInstruction.StepNumber} with RecipeId {recipeId}"
            );

            _context.Instructions.Add(newInstruction);
        }

        var result = _context.SaveChanges();
        return result;
    }

    /// <summary>
    /// Retrieves instructions for a specific recipe
    /// </summary>
    /// <param name="recipeId">ID of the recipe for which instructions are being retrieved</param>
    /// <returns>List of InstructionDTO</returns>
    public Task<List<InstructionDTO>> GetInstructionsByRecipeAsync(int recipeId)
    {
        var result = _context
            .Instructions.Where(i => i.RecipeId == recipeId)
            .Select(e => new InstructionDTO
            {
                Id = e.Id,
                RecipeId = e.RecipeId,
                StepNumber = e.StepNumber,
                InstructionText = e.InstructionText,
                SectionId = e.SectionId,
                SectionName = e.Section != null ? e.Section.SectionName : null,
                UpdateTimestamp = e.UpdateTimestamp,
            })
            .OrderBy(e => e.StepNumber)
            .ToListAsync();

        return result;
    }

    /// <summary>
    /// Edits instructions for a specific recipe based on the provided data
    /// </summary>
    /// <param name="recipeId">ID of the recipe for which instructions are being edited</param>
    /// <param name="instructionsData">List of instruction data to update</param>
    /// <param name="sectionsData">List of section data related to the instructions</param>
    /// <returns>Number of affected rows</returns>
    public Task<int> EditInstructionsByRecipeAsync(int recipeId, List<InstructionDTO> instructionsData, List<SectionDTO>? sectionsData)
    {
        var result = _context.Instructions
            .Where(i => i.RecipeId == recipeId && instructionsData.Select(d => d.Id).Contains(i.Id))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(i => i.StepNumber, i => instructionsData.Single(d => d.Id == i.Id).StepNumber)
                .SetProperty(i => i.InstructionText, i => instructionsData.Single(d => d.Id == i.Id).InstructionText ?? i.InstructionText)
                .SetProperty(i => i.SectionId, i => instructionsData.Single(d => d.Id == i.Id).SectionId ?? i.SectionId)
                .SetProperty(i => i.UpdateTimestamp, i => DateTime.UtcNow)
            );
        return result;
    }
}
