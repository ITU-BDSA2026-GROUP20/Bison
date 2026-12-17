using Microsoft.Data.Sqlite;
using Bison.Core.models;
using Bison.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Bison.Infrastructure.Repositories;

public class AuthorRepository(Database database) : IAuthorRepository
{
    public async Task<Author> GetOrCreateAuthor(int? authorId, string name, string email)
    {
        Author? author = authorId is int id ? await database.users.FindAsync(id) : null;
        if (author is null)
        {
            author = new Author { Name = name, Email = email };
            database.users.Add(author);
            await database.SaveChangesAsync();
        }
        return author;
    }

    public async Task<Author?> GetAuthorById(int authorId)
    {
        return await database.users.Include(a => a.EquippedReskin).FirstOrDefaultAsync(a => a.Id == authorId);
    }
    public async Task<string?> SetPublicUsername(string userId, string name)
    {
        var user = await database.Users
            .Include(u => u.Author)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user is null)
            return "User not found.";

        if (await database.users.AnyAsync(a =>
            a.Name == name && a.Id != user.AuthorId))
            return "Username is already taken.";

        if (user.Author is null)
        {
            user.Author = new Author
            {
                Name = name,
                Email = user.Email ?? user.UserName ?? user.Id
            };
        }
        else
        {
            user.Author.Name = name;
        }

        user.ConcurrencyStamp = Guid.NewGuid().ToString();

        try
        {
            await database.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            database.ChangeTracker.Clear();
            return "Please try again.";
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is SqliteException sqlite
            && sqlite.SqliteExtendedErrorCode == 2067
            && sqlite.Message.Contains("users.Name"))
        {
            database.ChangeTracker.Clear();
            return "Username is already taken.";
        }
    }
    public async Task SetEquippedReskin(int authorId, int? reskinId)
    {
        await database.users.Where(a => a.Id == authorId).ExecuteUpdateAsync(s => s.SetProperty(a => a.EquippedReskinId, reskinId));
    }
    public async Task SaveChanges() => await database.SaveChangesAsync();
    public async Task<IReadOnlyList<string>> ForgetAuthor(int authorId, bool keepObservations)
    {
        await using var transaction = await database.Database.BeginTransactionAsync();

        IReadOnlyList<string> deletedPhotos = keepObservations
            ? new List<string>()
            : await database.readings
                .Where(o => o.AuthorId == authorId && o.PhotoName != null)
                .Select(o => o.PhotoName!)
                .ToListAsync();

        await database.Users
            .Where(u => u.AuthorId == authorId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.AuthorId, (int?)null));

        if (keepObservations)
        {
            var deletedUser = await GetOrCreateDeletedUser();
            await database.readings
                .Where(o => o.AuthorId == authorId)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.AuthorId, deletedUser.Id));
        }
        await database.users.Where(a => a.Id == authorId).ExecuteDeleteAsync();

        await transaction.CommitAsync();
        return deletedPhotos;
    }
    private async Task<Author> GetOrCreateDeletedUser()
    {
        var deletedUser = await database.users
            .FirstOrDefaultAsync(a => a.Email == string.Empty && a.Name == Author.DeletedAuthorName);
        if (deletedUser is null)
        {
            deletedUser = new Author { Name = Author.DeletedAuthorName, Email = string.Empty };
            database.users.Add(deletedUser);
            await database.SaveChangesAsync();
        }
        return deletedUser;
    }
}