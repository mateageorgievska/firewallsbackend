using Models;

namespace Firewall.Services
{
    public interface IApproverRepository
    {
        Task<List<Approver>> GetApproversForProjectAsync(string project);
        Task<bool> IsApproverForProjectAsync(string email, string project);
        Task<Approver> AddAsync(Approver approver);
        Task<bool> DeleteAsync(string id);
    }
}
