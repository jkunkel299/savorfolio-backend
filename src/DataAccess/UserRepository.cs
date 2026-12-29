/* Data access layer to User and UserRecipe entities */

using Microsoft.EntityFrameworkCore;
using savorfolio_backend.Data;
using savorfolio_backend.Interfaces;
using savorfolio_backend.Models;
using savorfolio_backend.Models.DTOs;

namespace savorfolio_backend.DataAccess;

public class UserRepository(AppDbContext context) : IUserRepository
{
    private readonly AppDbContext _context = context;

    /// <summary>
    /// Retrieves a user by their email address from the database
    /// </summary>
    /// <param name="email">The email address of the user to retrieve</param>
    /// <returns>A UserDTO object if a user with the specified email exists, otherwise null</returns>
    public async Task<UserDTO?> GetByEmailAsync(string email)
    {
        Console.WriteLine("Called UserRepo.GetByEmailAsync");
        return await _context
            .Users.Where(u => u.Email == email)
            .Select(u => new UserDTO
            {
                Id = u.Id,
                Email = u.Email,
                PasswordHash = u.PasswordHash,
                PasswordSalt = u.PasswordSalt,
                UpdateTimestamp = u.UpdateTimestamp
            })
            .SingleOrDefaultAsync();
    }

    /// <summary>
    /// Adds a new user to the database with the specified registration details and password hash/salt
    /// </summary>
    /// <param name="userRegister">The registration details of the new user</param>
    /// <param name="password_hash">The hashed password of the new user</param>
    /// <param name="password_salt">The salt used for hashing the password</param>
    /// <returns>The ID of the newly added user</returns>
    public async Task<int> AddUserAsync(
        UserRegisterDTO userRegister,
        string password_hash,
        string password_salt
    )
    {
        // generate new user record to be input into User table
        var newUser = new User
        {
            // Username = userRegister.Username,
            Email = userRegister.Email,
            PasswordHash = password_hash,
            PasswordSalt = password_salt,
            UpdateTimestamp = DateTime.UtcNow
        };
        _context.Users.Add(newUser);
        await _context.SaveChangesAsync();

        return newUser.Id;
    }

    /// <summary>
    /// Adds a new user-recipe association to the database
    /// </summary>
    /// <param name="userId">The ID of the user</param>
    /// <param name="recipeId">The ID of the recipe</param>
    /// <returns>The number of affected rows</returns>
    public async Task<int> AddUserRecipeAsync(int userId, int recipeId)
    {
        var newUserRecipe = new UserRecipe { UserId = userId, RecipeId = recipeId, UpdateTimestamp = DateTime.UtcNow };
        _context.UserRecipes.Add(newUserRecipe);
        int record = await _context.SaveChangesAsync();
        Console.WriteLine($"Added {record} records to user recipe");
        return record;
    }
}
