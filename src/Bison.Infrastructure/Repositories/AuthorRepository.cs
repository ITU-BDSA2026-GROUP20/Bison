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
}