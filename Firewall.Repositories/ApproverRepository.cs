using Firewall.Services;
using Models;
using MongoDB.Driver;
using Persistence;

namespace Firewall.Repositories
{
    public class ApproverRepository : IApproverRepository
    {
        private readonly IMongoCollection<Approver> _collection;
        public ApproverRepository(MongoDbContext context) => _collection = context.Approvers;

        public async Task<List<Approver>> GetApproversForProjectAsync(string project)
        {
            var filter = Builders<Approver>.Filter.And(
                Builders<Approver>.Filter.Eq(a => a.IsActive, true),
                Builders<Approver>.Filter.Or(
                    Builders<Approver>.Filter.Eq(a => a.Project, project),
                    Builders<Approver>.Filter.Eq(a => a.Project, null)
                ));
            return await _collection.Find(filter).ToListAsync();
        }

        public async Task<bool> IsApproverForProjectAsync(string email, string project)
        {
            var approvers = await GetApproversForProjectAsync(project);
            return approvers.Any(a => string.Equals(a.Email, email, StringComparison.OrdinalIgnoreCase));
        }

        public async Task<Approver> AddAsync(Approver approver)
        {
            await _collection.InsertOneAsync(approver);
            return approver;
        }

        public async Task<bool> DeleteAsync(string id)
        {
            var result = await _collection.DeleteOneAsync(a => a.Id == id);
            return result.DeletedCount > 0;
        }
    }
}
