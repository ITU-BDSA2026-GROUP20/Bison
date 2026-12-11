using Bison.Core.models;
using Bison.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Bison.Infrastructure.Repositories;
public class AuthorRepository(Database database) : IAuthorRepository
{
    public async Task<Author> GetOrCreateAuthor(int? authorId, string name, string email)
    {
        Author? author = authorId is int id ? await database.users.FindAsync(id) : null;
        author ??= await database.users.FirstOrDefaultAsync(a => a.Email == email);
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