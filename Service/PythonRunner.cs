using JobInsightWeb.Models;
using JobInsightWeb.Service;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;

public class PythonRunner : IPythonRunner
{
    private readonly string _pythonPath;
    private readonly string? _scriptPath;
    private readonly PythonSettings? _settings;

    // On injecte IWebHostEnvironment pour localiser les fichiers sur le serveur Render
    public PythonRunner(IOptions<PythonSettings> options, IWebHostEnvironment env)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {

            _settings = options.Value;
            _pythonPath = _settings.PythonPath;
            _scriptPath = _settings.ScriptPath;

        }
        else
        {
            // Configuration pour Render (Linux)
            // "python3" est installé via le Dockerfile
            _pythonPath = "python3";
            // On construit le chemin vers le dossier Python_Engine à la racine du projet
            _scriptPath = Path.Combine(env.ContentRootPath, _settings?.ScriptPath ?? string.Empty);
        }
    }

    public void Analyser()
    {
        // Plus de if(env.IsDevelopment()) ! 
        // On utilise directement la valeur qui vient du bon fichier JSON
        var path = _settings?.PythonPath;
        // ...
    }


    public async Task<List<string>> GetSkillsAsync(string text)
    {
        ProcessStartInfo start = new ProcessStartInfo
        {
            FileName = _pythonPath,
            Arguments = $"\"{_scriptPath}\"",
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardInputEncoding = System.Text.Encoding.UTF8  // Force UTF-8 pour les accents français
        };
        start.EnvironmentVariables["PYTHONUTF8"] = "1"; // Force Python à lire stdin en UTF-8

        try
        {
            using (Process process = Process.Start(start))
            {
                if (process == null)
                    return new List<string> { "Erreur : Impossible de lancer Python." };

                // On lance TOUT en parallèle pour éviter la deadlock des pipe buffers :
                // si on écrit stdin AVANT de lire stdout, les deux buffers se saturent mutuellement.
                Task stdinTask = Task.Run(async () =>
                {
                    await process.StandardInput.WriteAsync(text);
                    process.StandardInput.Close();
                });
                Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
                Task<string> errorTask = process.StandardError.ReadToEndAsync();

                // On attend stdin + la fin de Python (Timeout 30 secondes)
                using (var cts = new CancellationTokenSource(30000))
                {
                    await Task.WhenAll(stdinTask, process.WaitForExitAsync(cts.Token));
                }

                // On récupère le contenu des flux maintenant que le process est fini
                string result = await outputTask;
                string error = await errorTask;

                // Si Python a crashé (Code différent de 0, ex: Spacy manquant, erreur de syntaxe...)
                if (process.ExitCode != 0)
                {
                    return new List<string> { $"Le script Python a crashé (Code {process.ExitCode}) : {error}" };
                }

                if (string.IsNullOrWhiteSpace(result))
                {
                    return new List<string> { $"Erreur : Python n'a rien renvoyé. Sortie erreur : {error}" };
                }

                try
                {
                    var data = JsonSerializer.Deserialize<Dictionary<string, List<string>>>(result);

                    if (data != null && data.TryGetValue("detected_skills", out var skills))
                    {
                        return skills.OrderBy(s => s).ToList();
                    }
                }
                catch (JsonException)
                {
                    return new List<string> { $"Erreur désérialisation JSON. Reçu : {result}. Erreur : {error}" };
                }

                return new List<string> { "Aucune compétence détectée par l'IA." };
            }
        }
        catch (Exception ex)
        {
            // Ce catch global empêche IIS de mourir avec le code 4294967295 !
            return new List<string> { $"Exception système C# : {ex.Message}" };
        }
    }
}