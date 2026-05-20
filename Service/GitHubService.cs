using JobInsightWeb.Models;

namespace JobInsightWeb.Service
{
    public class GitHubService : IGitHubService
    {
        private readonly HttpClient _httpClient;

        public GitHubService(HttpClient httpClient)
        {
            _httpClient = httpClient;
            // GitHub bloque les requêtes sans User-Agent
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "JobInsightWeb-App");
        }

        public async Task<List<GitHubRepo>> GetUserRepos(string username)
        {
            try
            {
                var url = $"https://api.github.com/users/{username}/repos?sort=updated";
                var repos = await _httpClient.GetFromJsonAsync<List<GitHubRepo>>(url);

                // On filtre pour ne pas prendre les "Forks" (les projets copiés)
                return repos?.Where(r => !r.IsFork).ToList() ?? new List<GitHubRepo>();
            }
            catch
            {
                return new List<GitHubRepo>();

            }
        }
    }
}