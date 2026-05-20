using JobInsightWeb.Models;
using JobInsightWeb.Service;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using UglyToad.PdfPig;

namespace JobInsightWeb.Controllers;

using JobInsightWeb.Models;

public class HomeController : Controller
{
    // On instancie notre service Python
    private readonly IPythonRunner _python;
    private readonly IGitHubService _github;


    public HomeController(IPythonRunner python, IGitHubService github)
    {
        _python = python;
        _github = github;
    }

    public IActionResult Index()
    {
        return View();
    }

    [HttpGet]
    [HttpGet]
    public async Task<IActionResult> FetchGitHub(string username)
    {
        if (string.IsNullOrWhiteSpace(username)) return BadRequest();

        var repos = await _github.GetUserRepos(username);
        if (repos == null || !repos.Any()) return Json(new { success = false });

        // On calcule la date du tout premier projet
        var firstRepoDate = repos.Min(r => r.CreatedAt);
        var yearsActive = Math.Round((DateTime.Now - firstRepoDate).TotalDays / 365.25, 1);

        var languages = repos.GroupBy(r => r.Language)
                             .Where(g => g.Key != null)
                             .Select(g => new { name = g.Key, count = g.Count() })
                             .ToList();


        // On stocke le pseudo pour que le formulaire de Matching s'en souvienne
        TempData["GithubUser"] = username;
        TempData.Keep("GithubUser");
        return Json(new { success = true, totalYears = yearsActive });
    }

    [HttpPost]
    [RequestFormLimits(MultipartBodyLengthLimit = 104857600)] // Sécurité taille de fichier
    [RequestSizeLimit(104857600)]
    public async Task<IActionResult> Analyze(string jobDescription, IFormFile postedFile, string githubUser)
    {
        string textToAnalyze = jobDescription ?? "";

        if (postedFile != null && postedFile.Length > 0)
        {
            try
            {
                using (var stream = postedFile.OpenReadStream())
                using (var document = PdfDocument.Open(stream))
                {
                    string cvText = "";
                    foreach (var page in document.GetPages())
                    {
                        // On extrait le texte de chaque page
                        cvText += page.Text + " ";
                    }

                    // 1. On remplace les retours à la ligne par des espaces simples
                    cvText = cvText.Replace("\r", " ").Replace("\n", " ");

                    cvText = cvText.Replace("├─®", "é").Replace("├─¿", "è").Replace("├─ ", "à");

                    // 2. On fusionne l'offre et le CV nettoyé
                    textToAnalyze += " " + cvText;
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Erreur lors de la lecture du PDF : " + ex.Message;
                return View("Index");
            }
        }

        if (string.IsNullOrWhiteSpace(textToAnalyze))
        {
            return View("Index");
        }

        textToAnalyze = System.Text.RegularExpressions.Regex.Replace(textToAnalyze, @"\s+", " ").Trim();

        // On envoie le texte combiné et propre à Python
        var skillsFound = await _python.GetSkillsAsync(textToAnalyze);

        string? user = TempData["GithubUser"]?.ToString();
        // On envoie le texte extrait au moteur Python

        var techStats = new List<TechStat>();

        var repos = await _github.GetUserRepos(githubUser);

        double totalCvExperience = double.TryParse(ViewBag.TotalYears?.ToString(), out double result) ? result : 2.0;

        foreach (var skill in skillsFound)
        {
            // On cherche s'il y a des repos GitHub correspondants
            var matchingRepos = repos.Where(r =>
                r.Language != null &&
                r.Language.Contains(skill, StringComparison.OrdinalIgnoreCase)
            ).ToList();

            if (matchingRepos.Any())
            {
                // Calcul de l'ancienneté : Date du 1er repo vs Aujourd'hui
                var firstRepoDate = matchingRepos.Min(r => r.CreatedAt);
                double years = (DateTime.Now - firstRepoDate).TotalDays / 365.25;

                techStats.Add(new TechStat
                {
                    Name = skill,
                    Years = Math.Round(years, 1),
                    RepoCount = matchingRepos.Count,
                    FirstDate = firstRepoDate.ToString("MMM yyyy"),
                });
            }
        }


        ViewBag.Skills = skillsFound;
        ViewBag.TechStats = techStats;

        return View("Index");
    }
}