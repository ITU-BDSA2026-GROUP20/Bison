using Bison.Core.models;
namespace Bison.Core.Repositories;

public interface IAuthorRepository
{
    Task<Author> GetOrCreateAuthor(int? authorId, string name, string email);
    Task<Author?> GetAuthorById(int authorId);
    Task SetEquippedReskin(int authorId, int? reskinId);
    Task SaveChanges();
    Task<IReadOnlyList<string>> ForgetAuthor(int authorId, bool keepObservations);
    Task<string?> SetPublicUsername(string userId, string name);
}