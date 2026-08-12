using Firewall.Services;
using Microsoft.AspNetCore.Mvc;
using Models;
namespace Firewall.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FirewallsController : ControllerBase
    {
        private readonly IFirewallsRepository _repository;
        private readonly ILogger<FirewallsController> _logger;

        public FirewallsController(IFirewallsRepository repository, ILogger<FirewallsController> logger)
        {
            _repository = repository;
            _logger = logger;
        }
        [HttpGet]
        public async Task<IActionResult> List(string label, string project)
        {
            try
            {
                var firewalls = await _repository.GetAllFirewallsAsync(label, project);
                return Ok(firewalls);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to list firewalls");
                return StatusCode(500, "Error fetching firewalls");
            }
        }
        [HttpGet("{id}")]
        public async Task<IActionResult> GetFirewallById(int id, string label, string project)
        {
            try
            {
                var firewalls = await _repository.GetFirewallByIdAsync(id, label, project);
                return Ok(firewalls);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get firewall with ID {id}", id);
                return StatusCode(500, "Error fetching firewall with ID {id}");
            }
        }
        [HttpPost("firewallRules")]
        public async Task<IActionResult> FirewallRules([FromBody] FirewallRuleRequest req)
        {
            try
            {
                await _repository.SetFirewallRulesAsync(req);
                return Ok($"Successfully added firewall rules to firewall with ID {req.firewallId} for user {req.user}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add firewall rules");
                return StatusCode(500, "Error adding firewall rules");
            }
        }
        [HttpPost("removerule")]
        public async Task<IActionResult> RemoveFirewallRule([FromBody] RemoveFirewallRuleRequest req)
        {
            try
            {
                await _repository.RemoveFirewallRuleAsync(req.firewallId, req.publicIp, req.label, req.project);
                return Ok($"Successfully removed firewall rule for IP {req.publicIp} on firewall {req.firewallId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to remove firewall rule for IP {publicIp} on firewall {id}", req.publicIp, req.firewallId);
                return StatusCode(500, "Error removing firewall rule");
            }
        }
    }
}
