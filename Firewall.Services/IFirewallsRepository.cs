using Models;

namespace Firewall.Services
{
    public interface IFirewallsRepository
    {
        Task<IEnumerable<FirewallDto>> GetAllFirewallsAsync(string label, string project);
        Task<FirewallDto> GetFirewallByIdAsync(long firewallId, string label, string project);
        Task SetFirewallRulesAsync(FirewallRuleRequest req);
        Task RemoveFirewallRuleAsync(long firewallId, string publicIp, string label, string project);
    }
}
