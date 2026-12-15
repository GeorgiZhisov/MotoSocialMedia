using Microsoft.EntityFrameworkCore;
using MotoGrid.Data;
using MotoGrid.Data.Models;

namespace MotoGrid.Tests.Common;

/// <summary>
/// Helpers for tests that need a database. Each call creates a new, empty in-memory database.
/// </summary>
public static class TestDb
{
    public static ApplicationDbContext Create() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    public static async Task<ApplicationUser> AddUserAsync(ApplicationDbContext db, string name = "rider")
    {
        var user = new ApplicationUser
        {
            UserName = $"{name}@motogrid.bg",
            Email = $"{name}@motogrid.bg",
            DisplayName = name,
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }
}
