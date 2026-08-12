using Azure.Core;
using Firewall.Repositories;
using Firewall.Services;
using Microsoft.AspNetCore.Mvc;
using Models;


namespace Firewall.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FirewallRequestController : ControllerBase
    {
        private readonly IFirewallRequestRepository _repository;
        private readonly IUserRepository _userRepository;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<FirewallRequestController> _logger;

        public FirewallRequestController(IFirewallRequestRepository repository, IUserRepository userRepository,
            IHttpClientFactory httpClientFactory, ILogger<FirewallRequestController> logger)
        {
            _repository = repository;
            _userRepository = userRepository;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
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
                        .Skip(pageSize.Value * pageNumber.Value - 1)
                        .Take(pageSize.Value)
                        .ToList();
                }

                var response = new
                {
                    data = requests,
                    totalRecords = totalRecords
                };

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
    }
}