using Bison.Core.models;
using Bison.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Bison.Razor.Tests;

public class UsernameMigrationTests
{
    [Fact]
    public async Task MigrationPreservesExistingDataAndReplacesPrivateNames()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<Database>()
            .UseSqlite(connection).Options;

        await using var db = new Database(options);

        // Apply migrations up to the previous version.
        await db.GetService<IMigrator>()
            .MigrateAsync("20261205154015_AddPhotoLicense");

        // Create existing authors.
        db.users.AddRange(
            new Author { Id = 1, Name = "Roger Histand" },
            new Author { Id = 11, Name = "bird@test.dk", Email = "bird@test.dk" },
            new Author { Id = 12, Name = "BirdWatcher" },
            new Author { Id = 13, Name = "birdwatcher" },
            new Author { Id = 14, Name = Author.DeletedAuthorName }
        );

        db.Users.Add(new ApplicationUser
        {
            UserName = "bird@test.dk",
            Email = "bird@test.dk",
            AuthorId = 11
        });

        db.readings.Add(new Observation
        {
            AuthorId = 11,
            Text = "Existing observation",
            TimeStamp = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        // Apply our new migration.
        await db.Database.MigrateAsync();

        // Verify that existing data is preserved.
        Assert.Equal("Roger Histand", (await db.users.FindAsync(1))!.Name);
        Assert.Equal("Guest_legacy_11", (await db.users.FindAsync(11))!.Name);
        Assert.Equal("BirdWatcher", (await db.users.FindAsync(12))!.Name);
        Assert.Equal("Guest_legacy_13", (await db.users.FindAsync(13))!.Name);
        Assert.Equal(Author.DeletedAuthorName, (await db.users.FindAsync(14))!.Name);

        var observation = await db.readings.SingleAsync();
        Assert.Equal(11, observation.AuthorId);
        Assert.Equal("Existing observation", observation.Text);

        var user = await db.Users.SingleAsync();
        Assert.Equal(11, user.AuthorId);
        Assert.Equal("bird@test.dk", user.Email);
    }
}