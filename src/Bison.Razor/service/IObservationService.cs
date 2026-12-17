using Bison.Core.models;
using Bison.Core.models.BattlePass;
public interface IObservationService
{
    public List<Observation> GetObservationEntities();
    public List<ObservationDTO> GetAllObservations();
    public List<ObservationDTO> GetObservations(int? page = null);
    public List<ObservationDTO> GetObservations(int userId, int? page = null);
    public ObservationDTO? GetObservation(int? id = null);
    public List<ObservationDTO> GetAllAuthorObservations(int authorId);
    public List<CommentDTO> GetComments(int id);
    public List<CommentDTO> GetAuthorComments(int authorId);
    public List<ProposalDTO> GetProposals(int id);
    public List<ProposalDTO> GetAuthorProposals(int authorId);
    public List<TaxonDTO> GetUniqueTaxons();
    public Taxon GetTaxon(int id);
    public Task<ObservationDTO?> AddObservation(CreateObservationDTO dto);
    public Task<CommentDTO?> AddComment(CreateCommentDTO dto);
    public Task<ProposalDTO?> AddProposal(CreateProposalDTO dto);
    public List<BattlePassItemDTO> GetBattlePassItems();
    public Author GetAuthor(int id);
    public Task<bool> EquipReskin(int authorId, int? reskinId);
    public Task<int> AddXp(int? authorId, string name, string email, int amount);
    public Task<int> UnlockPremium(int? authorId, string name, string email);
    public Task<IReadOnlyList<string>> ForgetAuthor(int authorId, bool keepObservations);
    public Task<string?> SetPublicUsername(string userId, string name);
}