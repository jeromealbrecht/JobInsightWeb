using JobInsightWeb.Models;

namespace JobInsightWeb.Service
{
    public interface IGitHubService
    {
        Task<List<GitHubRepo>> GetUserRepos(string username);
    }
}