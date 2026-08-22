// Repositories/SubmissionLogRepository.cs
using BroxDistribution1.Models;

namespace BroxDistribution1.Repositories
{
    public class SubmissionLogRepository : JsonFileRepository<SubmissionRecord>
    {
        public SubmissionLogRepository(IWebHostEnvironment environment)
            : base(environment, "submissions.json")
        {
        }

        /// <summary>Submissions newer than the cutoff, oldest first.</summary>
        public async Task<List<SubmissionRecord>> GetSince(DateTime cutoff)
        {
            var all = await GetAllAsync();
            return all.Where(r => r.At >= cutoff).OrderBy(r => r.At).ToList();
        }
    }
}
