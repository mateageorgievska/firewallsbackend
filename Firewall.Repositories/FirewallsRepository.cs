using Firewall.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Models;
using System.Net.Http.Json;
using System.Text.Json;


namespace Firewall.Repositories
{
    public class FirewallsRepository : IFirewallsRepository
    {
        private readonly HttpClient _httpClient;
        private readonly HetznerTokens _tokens;
        private readonly IConfiguration _configuration;
        private readonly ILogger<FirewallsRepository> _logger;

        private void SetAuthorizationHeader(string token)
        {
            if (_httpClient.DefaultRequestHeaders.Contains("Authorization"))
                _httpClient.DefaultRequestHeaders.Remove("Authorization");

            _httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        }

        public FirewallsRepository(HttpClient httpClient, HetznerTokens tokens, IConfiguration configuration, ILogger<FirewallsRepository> logger)
        {
            _httpClient = httpClient;
            _tokens = tokens;
            _configuration = configuration;
            _logger = logger;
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
            {
                _logger.LogError("Project was null or empty when resolving token");
                throw new Exception("Project is required");
            }

            var env = NormalizeEnv(label);
            var key = $"{project.ToUpper()}_{env}";

            if (!_tokens.Tokens.TryGetValue(key, out var token))
            {
                _logger.LogError($"No Hetzner token configured for key {key} (project {project}, env {env})");
                throw new Exception($"No token configured for project '{project}' environment '{env}'");
            }

            return token;
        }

        public async Task<IEnumerable<FirewallDto>> GetAllFirewallsAsync(string label, string project)
        {
            try
            {
                var token = ResolveToken(project, label);

                SetAuthorizationHeader(token);

                var response = await _httpClient.GetAsync("firewalls");

                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized || response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                {
                    var error = await response.Content.ReadAsStringAsync();
                    _logger.LogError($"Hetzner API rejected the token for project {project}, environment {label}, status {response.StatusCode}. Error: {error}");
                    throw new Exception($"Token misconfigured for {project}/{label}.");
                }

                if (!response.IsSuccessStatusCode)
                {
                    var error = await response.Content.ReadAsStringAsync();
                    _logger.LogError($"Hetzner API returned {response.StatusCode} while fetching firewalls for project {project}: {error}");
                    throw new Exception($"Hetzner API returned error {response.StatusCode}: {error}");
                }


                var json = await response.Content.ReadAsStringAsync();

                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                var firewallsJson = root.GetProperty("firewalls");

                var firewalls = JsonSerializer.Deserialize<List<FirewallDto>>(firewallsJson.GetRawText());

                return firewalls;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, $"HTTP request failed while fetching firewalls for project {project}");
                throw;
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, $"Failed to parse Hetzner response while fetching firewalls for project {project}");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Unexpected error occurred while fetching firewalls for project {project}");
                throw;
            }
        }

        public async Task<FirewallDto> GetFirewallByIdAsync(long firewallId, string label, string project)
        {
            try
            {
                var token = ResolveToken(project, label);

                SetAuthorizationHeader(token);

                var response = await _httpClient.GetAsync($"firewalls/{firewallId}");

                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized || response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                {
                    var error = await response.Content.ReadAsStringAsync();
                    _logger.LogError($"Hetzner API rejected the token for project {project}, environment {label}, status {response.StatusCode}. Error: {error}");
                    throw new Exception($"Token misconfigured for {project}/{label}.");
                }

                if (!response.IsSuccessStatusCode)
                {
                    var error = await response.Content.ReadAsStringAsync();
                    _logger.LogError($"Hetzner API returned {response.StatusCode} while fetching firewall {firewallId}: {error}");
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
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, $"HTTP request failed while fetching firewall {firewallId} for project {project}");
                throw;
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, $"Failed to parse Hetzner response while fetching firewall {firewallId} for project {project}");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Unexpected error occurred while fetching firewall {firewallId} for project {project}");
                throw;
            }

        }

        public async Task SetFirewallRulesAsync(FirewallRuleRequest req)
        {
            try
            {
                var firewall = await GetFirewallByIdAsync(req.firewallId, req.labelSelector, req.project);
                var labelSelector = NormalizeEnv(req.labelSelector);

                var appliedTo = firewall.applied_to?
                   .FirstOrDefault(a => a.type == "label_selector" &&
                                 a.label_selector?.selector?.ToUpper() == labelSelector);

                if (appliedTo == null)
                {
                    _logger.LogError($"Label selector {labelSelector} not found for firewall {firewall.id} ({firewall.name})");
                    throw new Exception($"Label selector {labelSelector} not found for firewall {firewall.name}");
                }
                var token = ResolveToken(req.project, req.labelSelector);

                SetAuthorizationHeader(token);

                var existingRules = firewall?.rules ?? new List<HetznerRule>();

                var normalizedRules = existingRules
                    .Where(rule => rule.source_ips != null && rule.source_ips.Any())
                    .ToList();

                var newSourceIp = $"{req.publicIp}/32";
                var newDescription = $"Access for user {req.user}";

                normalizedRules = normalizedRules
                    .Where(rule =>
                        !(rule.source_ips != null &&
                          rule.source_ips.Contains(newSourceIp) &&
                          string.Equals(rule.port, req.port, StringComparison.OrdinalIgnoreCase)))
                    .ToList();

                normalizedRules.Add(new HetznerRule
                {
                    direction = "in",
                    protocol = "tcp",
                    port = req.port,
                    description = newDescription,
                    source_ips = new List<string> { newSourceIp }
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
                if (!response.IsSuccessStatusCode)
                {
                    var error = await response.Content.ReadAsStringAsync();
                    _logger.LogError($"Hetzner API returned {response.StatusCode} while setting rules on firewall {req.firewallId} for user {req.user}: {error}");
                    throw new Exception($"Hetzner API error ({(int)response.StatusCode}): {error}");
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, $"HTTP request failed while setting rules on firewall {req.firewallId}");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Unexpected error occurred while setting rules on firewall {req.firewallId} for user {req.user}");
                throw;
            }
        }

        public async Task RemoveFirewallRuleAsync(long firewallId, string publicIp, string labelSelector, string project)
        {
            try
            {
                var firewall = await GetFirewallByIdAsync(firewallId, labelSelector, project);
                var normalizedLabel = NormalizeEnv(labelSelector);

                var appliedTo = firewall.applied_to?
                    .FirstOrDefault(a => a.type == "label_selector" &&
                                  a.label_selector?.selector?.ToUpper() == normalizedLabel);

                if (appliedTo == null)
                {
                    _logger.LogError($"Label selector {normalizedLabel} not found for firewall {firewall.id} ({firewall.name})");
                    throw new Exception($"Label selector {normalizedLabel} not found for firewall {firewall.name}");
                }

                var token = ResolveToken(project, labelSelector);
                SetAuthorizationHeader(token);

                var updatedRules = (firewall.rules ?? new List<HetznerRule>())
                   .Where(r => r.source_ips == null || !r.source_ips.Contains($"{publicIp}/32"))
                   .ToList();

                if (updatedRules.Count == (firewall.rules?.Count ?? 0))
                {
                    _logger.LogWarning($"No matching rule found for ip {publicIp} on firewall {firewallId}; nothing to remove");
                }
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
                    _logger.LogError($"Hetzner API returned {response.StatusCode} while removing rule for ip {publicIp} on firewall {firewallId}: {body}");
                    throw new Exception($"Hetzner API error ({(int)response.StatusCode}): {body}");
                }

                _logger.LogInformation($"Successfully removed rule for ip {publicIp} on firewall {firewallId}");
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, $"HTTP request failed while removing rule for ip {publicIp} on firewall {firewallId}");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Unexpected error occurred while removing rule for ip {publicIp} on firewall {firewallId}");
                throw;
            }
        }
    }
}