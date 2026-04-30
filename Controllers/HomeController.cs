using Microsoft.AspNetCore.Mvc;
using JobInsightWeb.Models;
using System.Diagnostics;
using UglyToad.PdfPig;

namespace JobInsightWeb.Controllers;

public class HomeController : Controller
{
    // On instancie notre service Python
    private readonly PythonRunner _python;

    public HomeController(IWebHostEnvironment env)
    {
        _python = new PythonRunner(env);
    }

    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Analyze(string cvText, IFormFile postedFile)
    {
        string textToAnalyze = cvText;

        if (postedFile != null && postedFile.Length > 0)
        {
            try
            {
                using (var stream = postedFile.OpenReadStream())
                using (var document = PdfDocument.Open(stream))
                {
                    textToAnalyze = "";
                    foreach (var page in document.GetPages())
                    {
                        // On extrait le texte de chaque page
                        textToAnalyze += page.Text + " ";
                    }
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

        // On envoie le texte extrait au moteur Python
        var skillsFound = await _python.GetSkillsAsync(textToAnalyze);
        ViewBag.Skills = skillsFound;

        return View("Index");
    }
}