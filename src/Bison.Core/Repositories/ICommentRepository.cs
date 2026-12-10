using Bison.Core.models;

namespace Bison.Core.Repositories;


public interface ICommentRepository
{
    Task<IReadOnlyList<Comment>> GetComments(int? id);
    Task<IReadOnlyList<Comment>> GetAuthorComments(int authorId);
    Task<Comment> AddComment(Comment comment);
}