using Bison.Core.models;

namespace Bison.Core.Repositories;

public interface IProposalRepository
{
    Task<IReadOnlyList<Proposal>> GetProposals(int? id);
    Task<IReadOnlyList<Proposal>> GetProposals(Author user);
    Task<Proposal> AddProposal(Proposal proposal);
    Task AddProposals(IEnumerable<Proposal> proposals);
}