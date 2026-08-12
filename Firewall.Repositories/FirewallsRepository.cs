using Firewall.Services;
using HetznerCloudApi.Object.Firewall;
using lkcode.hetznercloudapi.Objects.Image.Universal;
using Microsoft.Extensions.Configuration;
using Models;
using System.Net.Http.Json;
using System.Reflection.Emit;
using System.Text.Json;


namespace Firewall.Repositories
{
    public class FirewallsRepository : IFirewallsRepository
    {
        private readonly HttpClient _httpClient;
        private readonly HetznerTokens _tokens;
        private readonly IConfiguration _configuration;

        private void SetAuthorizationHeader(string token)
        {
            if (_httpClient.DefaultRequestHeaders.Contains("Authorization"))
                _httpClient.DefaultRequestHeaders.Remove("Authorization");

            _httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        }

        public FirewallsRepository(HttpClient httpClient, HetznerTokens tokens, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _tokens = tokens;
            _configuration = configuration;
        }

        private string NormalizeEnv(string label)
        {
            var l = label?.ToUpper();
            if (l == "PROD") return "PRD";
            if (l == "DEV" || l == "UAT") return "TST";
            return l ?? throw new Exception("Environment label is required");
        }

        private string ResolveToken(string project, string label)
        {
            if (string.IsNullOrWhiteSpace(project))
                throw new Exception("Project is required");

            var env = NormalizeEnv(label);
            var key = $"{project.ToUpper()}_{env}";

            if (!_tokens.Tokens.TryGetValue(key, out var token))
                throw new Exception($"No token configured for project '{project}' environment '{env}'");

            return token;
        }

        public async Task<IEnumerable<FirewallDto>> GetAllFirewallsAsync(string label, string project)

        {
            var token = ResolveToken(project, label);

            SetAuthorizationHeader(token);

            var response = await _httpClient.GetAsync("firewalls");

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Hetzner API returned error {response.StatusCode}: {error}");
            }


            var json = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var firewallsJson = root.GetProperty("firewalls");

            var firewalls = JsonSerializer.Deserialize<List<FirewallDto>>(firewallsJson.GetRawText());

            return firewalls;
        }

        public async Task<FirewallDto> GetFirewallByIdAsync(long firewallId, string label, string project)
        {
            var token = ResolveToken(project, label);

            SetAuthorizationHeader(token);

            var response = await _httpClient.GetAsync($"firewalls/{firewallId}");

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Hetzner API error {response.StatusCode}: {error}");
            }

            var json = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(json);
            var firewallJson = doc.RootElement.GetProperty("firewall");

            var firewall = JsonSerializer.Deserialize<FirewallDto>(
                firewallJson.GetRawText(),
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            return firewall;

        }

        public async Task SetFirewallRulesAsync(FirewallRuleRequest req)
        {
            var firewall = await GetFirewallByIdAsync(req.firewallId, req.labelSelector, req.project);
            var labelSelector = NormalizeEnv(req.labelSelector);

            var appliedTo = firewall.applied_to?
               .FirstOrDefault(a => a.type == "label_selector" &&
                             a.label_selector?.selector?.ToUpper() == labelSelector);

            if (appliedTo == null)
            {
                throw new Exception($"Label selector {labelSelector} not found for firewall {firewall.name}");
            }
            var token = ResolveToken(req.project, req.labelSelector);

            SetAuthorizationHeader(token);

            var existingRules = firewall?.rules ?? new List<HetznerRule>();

            var normalizedRules = existingRules
                .Where(rule => rule.source_ips != null && rule.source_ips.Any())
                .ToList();

            normalizedRules.Add(new HetznerRule
            {
                direction = "in",
                protocol = "tcp",
                port = req.port,
                description = $"Access for user {req.user}",
                source_ips = new List<string> { $"{req.publicIp}/32" }
            });

            var payload = new
            {
                rules = normalizedRules,
                applied_to = new[]
                {
                   new
                   {
                       type = "label_selector",
                       label_selector = new
                       {
                           selector = labelSelector
                       },
                       applied_to_resources = appliedTo.applied_to_resources
                   }
                }
            };

            var response = await _httpClient.PostAsJsonAsync(
                $"firewalls/{req.firewallId}/actions/set_rules",
                payload
            );
        }

        public async Task RemoveFirewallRuleAsync(long firewallId, string publicIp, string labelSelector, string project)
        {
            var firewall = await GetFirewallByIdAsync(firewallId, labelSelector, project);
            var normalizedLabel = NormalizeEnv(labelSelector);

            var appliedTo = firewall.applied_to?
                .FirstOrDefault(a => a.type == "label_selector" &&
                              a.label_selector?.selector?.ToUpper() == normalizedLabel);

            if (appliedTo == null)
            {
                throw new Exception($"Label selector {normalizedLabel} not found for firewall {firewall.name}");
            }

            var token = ResolveToken(project, labelSelector);

            SetAuthorizationHeader(token);

            var updatedRules = (firewall.rules ?? new List<HetznerRule>())
                .Where(r => r.source_ips == null || !r.source_ips.Contains($"{publicIp}/32"))
                .ToList();

            var payload = new
            {
                rules = updatedRules,
                applied_to = new[]
                {
            new
            {
                type = "label_selector",
                label_selector = new
                {
                    selector = normalizedLabel
                },
                applied_to_resources = appliedTo.applied_to_resources
            }
        }
            };

            var response = await _httpClient.PostAsJsonAsync(
                $"firewalls/{firewallId}/actions/set_rules",
                payload
            );

            var body = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Hetzner API error ({(int)response.StatusCode}): {body}");
            }
        }
    }

}
