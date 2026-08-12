using Models;

namespace Firewall.Services
{
    public interface IFirewallRequestRepository
    {
        Task<IEnumerable<FirewallRequestDto>> GetAllRequestsAsync();
        Task<FirewallRequestDto> GetByIdAsync(string id);
        Task<FirewallRequestDto> CreateAsync(FirewallRequestDto request);
        Task<bool> UpdateStatusAsync(string id, string status);
        Task<bool> UpdateInstanceIdAsync(string requestId, string instanceId);

    }
}
