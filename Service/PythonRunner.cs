using System.Diagnostics;
using System.Text.Json;
using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Hosting;

public class PythonRunner
{
    private readonly string _pythonPath;
    private readonly string _scriptPath;

    // On injecte IWebHostEnvironment pour localiser les fichiers sur le serveur Render
    public PythonRunner(IWebHostEnvironment env)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            // Configuration pour ton PC Local
            _pythonPath = @"C:\Users\Jerome\Desktop\Insider\Python_Engine\venv_job\Scripts\python.exe";
            _scriptPath = @"C:\Users\Jerome\Desktop\Insider\Python_Engine\main_parser.py";
        }
        else
        {
            // Configuration pour Render (Linux)
            // "python3" est installé via le Dockerfile
            _pythonPath = "python3";
            // On construit le chemin vers le dossier Python_Engine à la racine du projet
            _scriptPath = Path.Combine(env.ContentRootPath, "Python_Engine", "main_parser.py");
        }
    }

    public async Task<List<string>> GetSkillsAsync(string text)
    {
        // On échappe les guillemets pour éviter de casser les arguments de la ligne de commande
        string escapedText = text.Replace("\"", "\\\"");

        ProcessStartInfo start = new ProcessStartInfo
        {
            FileName = _pythonPath,
            Arguments = $"\"{_scriptPath}\" \"{escapedText}\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true, // Utile pour débugger sur Render
            CreateNoWindow = true
        };

        using (Process process = Process.Start(start))
        {
            if (process == null) return new List<string> { "Erreur : Impossible de lancer Python" };

            using (StreamReader reader = process.StandardOutput)
            {
                string result = await reader.ReadToEndAsync();

                try
                {
                    var data = JsonSerializer.Deserialize<Dictionary<string, List<string>>>(result);

                    if (data != null && data.TryGetValue("detected_skills", out var skills))
                    {
                        // Le PhraseMatcher Python gère maintenant "C#" proprement
                        // Mais on garde un tri alphabétique pour faire propre sur l'UI
                        return skills.OrderBy(s => s).ToList();
                    }
                }
                catch (JsonException)
                {
                    // En cas d'erreur (ex: Spacy pas installé sur le serveur), on récupère l'erreur
                    string error = await process.StandardError.ReadToEndAsync();
                    return new List<string> { $"Erreur d'analyse : {error}" };
                }

                return new List<string>();
            }
        }
    }
}