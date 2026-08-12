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
        //private readonly AggregateFactory _aggregateFactory;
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
            var requests = (await _repository.GetAllRequestsAsync()).ToList();

            if (!string.IsNullOrEmpty(status))
            {
                requests = requests.Where(r => r.Status == status).ToList();
            }
            var totalRecords = requests.Count;

            if (pageSize.HasValue && pageNumber.HasValue)
            {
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

        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] FirewallRequestDto request)
        {
            if (request == null)
                return BadRequest("Request body must not be null.");

            var created = await _repository.CreateAsync(request);

            return Created(string.Empty, created);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(string id)
        {
            var request = await _repository.GetByIdAsync(id);
            return request == null ? NotFound() : Ok(request);
        }

        [HttpPut("update")]
        public async Task<IActionResult> UpdateStatus([FromBody] StatusUpdateRequest request)
        {
            _logger.LogInformation("Received request: {@Request}", request);

            if (request == null)
            {
                return BadRequest("Invalid request body.");
            }

            var updated = await _repository.UpdateStatusAsync(request.RequestId, request.Status);
            return updated ? NoContent() : NotFound();
        }

        [HttpPost("update-instance")]
        public async Task<IActionResult> UpdateInstanceId([FromBody] UpdateInstanceIdRequest request)
        {
            _logger.LogInformation("Received request: {@Request}", request);

            if (request == null)
                return BadRequest("Invalid request body.");

            try
            {
                var updated = await _repository.UpdateInstanceIdAsync(request.RequestId, request.InstanceId);

                if (!updated)
                    return NotFound("Firewall request not found or not modified");

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError("UpdateInstanceId {message} {stackTrace}", ex.Message, ex.StackTrace);
                return StatusCode(StatusCodes.Status500InternalServerError, "Server error: Cannot update instance id");
            }
        }
    }
}