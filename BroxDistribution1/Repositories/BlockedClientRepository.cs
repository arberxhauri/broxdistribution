// Repositories/BlockedClientRepository.cs
using BroxDistribution1.Models;

namespace BroxDistribution1.Repositories
{
    public class BlockedClientRepository : JsonFileRepository<BlockedClient>
    {
        public BlockedClientRepository(IWebHostEnvironment environment)
            : base(environment, "blocked.json")
        {
        }

        public async Task<bool> ExistsAsync(string key)
        {
            var blocked = await GetAllAsync();
            return blocked.Any(b => b.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
        }
    }
}
