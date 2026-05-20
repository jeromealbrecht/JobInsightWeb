using System.Text.Json.Serialization;

namespace JobInsightWeb.Models
{
    public class GitHubRepo
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("html_url")]
        public string Url { get; set; } = string.Empty;

        [JsonPropertyName("language")]
        public string Language { get; set; } = string.Empty;

        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonPropertyName("pushed_at")]
        public DateTime UpdatedAt { get; set; }

        [JsonPropertyName("fork")]
        public bool IsFork { get; set; }
    }
}