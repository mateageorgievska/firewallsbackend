using Firewall.Repositories;
using Firewall.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Models;
using Models.Interfaces;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Security.Claims;
using System.Text;


namespace Firewall.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FirewallRequestController : ControllerBase
    {
        private readonly IFirewallRequestRepository _repository;
        private readonly IApproverRepository _approverRepository;
        private readonly IUserRepository _userRepository;
        private readonly IEmailService _emailService;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<FirewallRequestController> _logger;
        private readonly IConfiguration _configuration; 

        public FirewallRequestController(IFirewallRequestRepository repository, IApproverRepository approverRepository, IUserRepository userRepository, IEmailService emailService,
            IHttpClientFactory httpClientFactory, ILogger<FirewallRequestController> logger, IConfiguration configuration)
        {
            _repository = repository;
            _approverRepository = approverRepository;
            _userRepository = userRepository;
            _emailService = emailService;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
            _configuration = configuration;
        }

        [HttpGet("list")]
        public async Task<IActionResult> GetAllRequestsAsync([FromQuery] string? status, [FromQuery] int? pageSize, [FromQuery] int? pageNumber)
        {
            try
            {
                var requests = (await _repository.GetAllRequestsAsync()).ToList();

                if (!string.IsNullOrEmpty(status))
                {
                    requests = requests.Where(r => r.Status == status).ToList();
                }
                var totalRecords = requests.Count;

                if (pageSize.HasValue && pageNumber.HasValue)
                {
                    if (pageSize.Value <= 0 || pageNumber.Value <= 0)
                    {
                        _logger.LogWarning("Invalid pagination parameters. PageSize={PageSize}, PageNumber={PageNumber}",
                            pageSize, pageNumber);
                        return BadRequest("PageSize and pageNumber must be positive integers.");
                    }

                    requests = requests
                        .Skip(pageSize.Value * (pageNumber.Value - 1))
                        .Take(pageSize.Value)
                        .ToList();
                }

                var response = new { data = requests, totalRecords };
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while listing firewall requests");
                return StatusCode(StatusCodes.Status500InternalServerError, "Server error: Cannot list firewall requests");
            }
        }

        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] FirewallRequestDto request)
        {
            if (request == null)
            {
                _logger.LogWarning("Create called with null request body");
                return BadRequest("Request body must not be null.");
            }

            try
            {
                var created = await _repository.CreateAsync(request);
                return Created(string.Empty, created);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while creating firewall request: {@Request}", request);
                return StatusCode(StatusCodes.Status500InternalServerError, "Server error: Cannot create firewall request");
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                _logger.LogWarning("Get Request by Id called with null or empty id");
                return BadRequest("Id must not be null or empty.");
            }

            try
            {
                var request = await _repository.GetByIdAsync(id);

                if (request == null)
                {
                    _logger.LogWarning("Firewall request {Id} not found", id);
                    return NotFound();
                }

                return Ok(request);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while fetching firewall request {Id}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, "Server error: Cannot fetch firewall request");
            }
        }

        [HttpPut("update")]
        public async Task<IActionResult> UpdateStatus([FromBody] StatusUpdateRequest request)
        {
            if (request == null)
            {
                _logger.LogWarning("UpdateStatus called with null request body");
                return BadRequest("Invalid request body.");
            }

            if (string.IsNullOrWhiteSpace(request.RequestId) || string.IsNullOrWhiteSpace(request.Status))
            {
                _logger.LogWarning("UpdateStatus called with missing fields: {@Request}", request);
                return BadRequest("RequestId and Status are required.");
            }

            try
            {
                var updated = await _repository.UpdateStatusAsync(request.RequestId, request.Status);

                if (!updated)
                {
                    _logger.LogWarning("UpdateStatus found no matching request for {RequestId}", request.RequestId);
                    return NotFound();
                }

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while updating status for request {RequestId}", request.RequestId);
                return StatusCode(StatusCodes.Status500InternalServerError, "Server error: Cannot update status");
            }
        }

        [HttpPost("update-instance")]
        public async Task<IActionResult> UpdateInstanceId([FromBody] UpdateInstanceIdRequest request)
        {
            if (request == null)
            {
                _logger.LogWarning("UpdateInstanceId called with null request body");
                return BadRequest("Invalid request body.");
            }

            if (string.IsNullOrWhiteSpace(request.RequestId) || string.IsNullOrWhiteSpace(request.InstanceId))
            {
                _logger.LogWarning("UpdateInstanceId called with missing fields: {@Request}", request);
                return BadRequest("RequestId and InstanceId are required.");
            }


            try
            {
                var updated = await _repository.UpdateInstanceIdAsync(request.RequestId, request.InstanceId);

                if (!updated)
                {
                    _logger.LogWarning("UpdateInstanceId found no matching/modified request for {RequestId}", request.RequestId);
                    return NotFound("Firewall request not found or not modified");
                }

                _logger.LogInformation("Successfully updated InstanceId for request {RequestId}", request.RequestId);
                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while updating InstanceId for request {RequestId}", request.RequestId);
                return StatusCode(StatusCodes.Status500InternalServerError, "Server error: Cannot update instance id");
            }
        }

        [HttpPost("approvers")]
        public async Task<IActionResult> GetApproversBatch([FromBody] ApproversBatchRequest req)
        {
            if (req?.Projects == null || req.Projects.Count == 0)
                return BadRequest("Projects is required");

            var result = new Dictionary<string, List<string>>();
            foreach (var project in req.Projects)
            {
                var approvers = await _approverRepository.GetApproversForProjectAsync(project);
                result[project] = approvers.Select(a => a.Email).ToList();
            }

            return Ok(result);
        }

        [HttpPost("complete-approval")]
        public async Task<IActionResult> CompleteApproval([FromBody] CompleteApprovalRequest req)
        {

            var request = await _repository.GetByIdAsync(req.RequestId);
            if (request == null) return NotFound("Firewall request not found");

            if (string.IsNullOrEmpty(request.InstanceId))
                return BadRequest("No process instance linked to this request");

            var bpmn = _httpClientFactory.CreateClient("BpmnService");

            var instanceResp = await bpmn.GetAsync($"process-instance/{request.InstanceId}");
            if (!instanceResp.IsSuccessStatusCode)
                return StatusCode(500, "Could not fetch process instance");

            var instanceData = JObject.Parse(await instanceResp.Content.ReadAsStringAsync());
            var userTasks = instanceData["userTasksArray"] as JArray ?? new JArray();
            var pendingTask = userTasks.FirstOrDefault(t => t["status"]?.ToString() == "Created");

            if (pendingTask == null)
                return Conflict("This request has already been actioned.");

            var taskId = pendingTask["id"]!.ToString();

            var completePayload = new { variables = new { approved = new { value = req.Approved, type = "Boolean" } } };
            var completeResp = await bpmn.PostAsync($"task/{taskId}/complete",
                new StringContent(JsonConvert.SerializeObject(completePayload), Encoding.UTF8, "application/json"));
    
            if (!completeResp.IsSuccessStatusCode)
                return StatusCode(500, "Failed to complete approval task");

            return Ok();
        }

        [HttpPost("sendemail")]
        public async Task<IActionResult> SendEmail([FromBody] NotifyApproversRequest req)
        {
            try
            {
                var approvers = await _approverRepository.GetApproversForProjectAsync(req.Project);
                if (!approvers.Any())
                {
                    _logger.LogWarning("No approvers configured for project {project}", req.Project);
                    return Ok();
                }

                var subject = _configuration["Templates:Email:ApprovalPending:Subject"];
                var bodyTemplate = _configuration["Templates:Email:ApprovalPending:Body"];

                if (string.IsNullOrEmpty(subject) || string.IsNullOrEmpty(bodyTemplate))
                {
                    _logger.LogError("ApprovalPending email template is missing from configuration");
                    return StatusCode(StatusCodes.Status500InternalServerError, "Email template not configured");
                }

                var body = bodyTemplate
                    .Replace("{RequestedBy}", req.RequestedBy)
                    .Replace("{Project}", req.Project);

                foreach (var approver in approvers)
                {
                    try
                    {
                        var emailRequest = new EmailRequestDto
                        {
                            Sender = new ParticipantDto { Email = _configuration["Email:SenderEmail"], Name = _configuration["Email:SenderName"] },
                            To = new List<ParticipantDto> { new ParticipantDto { Email = approver.Email, Name = approver.Name } },
                            Subject = subject,
                            TextContent = body
                        };
                        await _emailService.SendEmailAsync(emailRequest);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to email approver {email}", approver.Email);
                    }
                }

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "NotifyApprovers error");
                return StatusCode(StatusCodes.Status500InternalServerError, "Could not send approval notification email");
            }
        }
    }
}