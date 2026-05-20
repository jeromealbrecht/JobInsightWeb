namespace JobInsightWeb.Service
{
    public interface IPythonRunner
    {
        Task<List<string>> GetSkillsAsync(string text);
    }
}
