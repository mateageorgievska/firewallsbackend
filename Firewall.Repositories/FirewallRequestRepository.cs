using Firewall.Services;
using Microsoft.Extensions.Logging;
using Models;
using MongoDB.Bson;
using MongoDB.Driver;
using Persistence;

namespace Firewall.Repositories
{
    public class FirewallRequestRepository : IFirewallRequestRepository
    {
        private readonly IMongoCollection<FirewallRequestDto> _collection;
        private readonly ILogger<FirewallRequestRepository> _logger;

        public FirewallRequestRepository(MongoDbContext context, ILogger<FirewallRequestRepository> logger)
        {
            _collection = context.FirewallRequests;
            _logger = logger;
        }
        public async Task<IEnumerable<FirewallRequestDto>> GetAllRequestsAsync()
        {
            try
            {
                var filter = Builders<FirewallRequestDto>.Filter.Empty;
                var sort = Builders<FirewallRequestDto>.Sort.Descending(r => r.CreatedAt);
                return await _collection.Find(filter).Sort(sort).ToListAsync();
            }
            catch (MongoException ex)
            {
                _logger.LogError(ex, "MongoDB error occurred while fetching all firewall requests");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while fetching all firewall requests");
                throw;
            }
        }

        public async Task<FirewallRequestDto> GetByIdAsync(string id)
        {
            if (!ObjectId.TryParse(id, out var oid))
            {
                _logger.LogWarning($"Invalid ObjectId format supplied: {id}");
                return null;
            }

            try
            {
                var filter = Builders<FirewallRequestDto>.Filter.Eq(r => r._id, oid);
                var result = await _collection.Find(filter).FirstOrDefaultAsync();

                if (result == null)
                    _logger.LogWarning($"No firewall request found for Id {id}");

                return result;
            }
            catch (MongoException ex)
            {
                _logger.LogError(ex, $"MongoDB error occurred while fetching firewall request {id}");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Unexpected error occurred while fetching firewall request {id}");
                throw;
            }
        }
        

        public async Task<FirewallRequestDto> CreateAsync(FirewallRequestDto request)
        {
            request.CreatedAt = DateTime.UtcNow;
            request.Status = "Pending";

            try
            {
                await _collection.InsertOneAsync(request);
                return request;
            }
            catch (MongoWriteException ex)
            {
                _logger.LogError(ex, $"MongoDB write error occurred while creating firewall request {request.RequestId}");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Unexpected error occurred while creating firewall request {request.RequestId}");
                throw;
            }
        }

        public async Task<bool> UpdateStatusAsync(string id, string status)
        {

            try
            {
                var filter = Builders<FirewallRequestDto>.Filter.Eq(r => r.RequestId, id);
                var update = Builders<FirewallRequestDto>.Update.Set(r => r.Status, status);
                var result = await _collection.UpdateOneAsync(filter, update);

                if (result.MatchedCount == 0)
                {
                    _logger.LogWarning($"No firewall request found with RequestId {id}; status update skipped");
                }
                else if (result.ModifiedCount == 0)
                {
                    _logger.LogWarning($"Firewall request {id} matched but status was not modified, already {status}");
                }
                else
                {
                    _logger.LogInformation($"Successfully updated status for request {id} to {status}");
                }

                return result.ModifiedCount > 0;
            }
            catch (MongoException ex)
            {
                _logger.LogError(ex, $"MongoDB error occurred while updating status for request {id}");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Unexpected error occurred while updating status for request {id}");
                throw;
            }

        }
        public async Task<bool> UpdateInstanceIdAsync(string requestId, string instanceId)
        {
            try
            {
                var filter = Builders<FirewallRequestDto>.Filter.Eq(r => r.RequestId, requestId);
                var update = Builders<FirewallRequestDto>.Update.Set(r => r.InstanceId, instanceId);
                var result = await _collection.UpdateOneAsync(filter, update);

                if (result.MatchedCount == 0)
                {
                    _logger.LogWarning($"No firewall request found with RequestId {requestId}; InstanceId update skipped");
                }
                else if (result.ModifiedCount == 0)
                {
                    _logger.LogWarning($"Firewall request {requestId} matched but InstanceId was not modified (already {instanceId}?)");
                }
                else
                {
                    _logger.LogInformation($"Successfully updated InstanceId for request {requestId} to {instanceId}");
                }

                return result.ModifiedCount > 0;
            }
            catch (MongoException ex)
            {
                _logger.LogError(ex, $"MongoDB error occurred while updating InstanceId for request {requestId}");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Unexpected error occurred while updating InstanceId for request {requestId}");
                throw;
            }
        }
    }
}

