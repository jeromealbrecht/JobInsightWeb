namespace JobInsightWeb.Models
{
    public class TechStat
    {
        public required string? Name { get; set; } 
        public string? Username { get; set; }
        public required double Years { get; set; } 
        // nombre de Repo github retournés 
        public required int RepoCount { get; set; }
        public string? FirstDate { get; set; }
    }
}
