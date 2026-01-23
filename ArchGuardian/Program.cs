using System.Text.Json;
using System.Xml.Linq;
using GitHub.Copilot.SDK;
using Microsoft.Extensions.AI;
using ArchGuardian;

// Parse command-line arguments manually
string? folder = null;
string? resumeFile = null;
bool save = false;

for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--folder" && i + 1 < args.Length)
    {
        folder = args[++i];
    }
    else if (args[i] == "--resume" && i + 1 < args.Length)
    {
        resumeFile = args[++i];
    }
    else if (args[i] == "--save")
    {
        save = true;
    }
    else if (args[i] == "--help" || args[i] == "-h")
    {
        Console.WriteLine("ArchGuardian - AI-Powered Architectural Governance using GitHub Copilot SDK");
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine("  ArchGuardian --folder <path>           Audit a folder");
        Console.WriteLine("  ArchGuardian --folder <path> --save   Audit and save session");
        Console.WriteLine("  ArchGuardian --resume <file>          Resume a saved session");
        Console.WriteLine();
        Console.WriteLine("Options:");
        Console.WriteLine("  --folder <path>    The folder path containing the projects to audit");
        Console.WriteLine("  --resume <file>    Path to a session file to resume");
        Console.WriteLine("  --save             Save the audit session to a JSON file");
        Console.WriteLine("  --help, -h         Show this help message");
        return 0;
    }
}

try
{
    await RunAuditAsync(folder, resumeFile, save);
    return 0;
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"Error: {ex.Message}");
    Console.ResetColor();
    return 1;
}

static async Task RunAuditAsync(string? folder, string? resumeSessionFile, bool saveSession)
{
    Console.WriteLine("╔══════════════════════════════════════════════════╗");
    Console.WriteLine("║       ArchGuardian - Architecture Auditor        ║");
    Console.WriteLine("║         Powered by GitHub Copilot SDK            ║");
    Console.WriteLine("╚══════════════════════════════════════════════════╝");
    Console.WriteLine();

    // Initialize the Copilot client
    var client = new CopilotClient();
    await client.StartAsync();
    
    CopilotSession session;
    string sessionId;

    if (!string.IsNullOrEmpty(resumeSessionFile))
    {
        // Resume existing session
        Console.WriteLine($"📂 Resuming session from: {resumeSessionFile}");
        var sessionData = await SessionManager.LoadSessionAsync(resumeSessionFile);
        sessionId = sessionData.SessionId;
        folder = sessionData.FolderPath;
        
        Console.WriteLine($"   Session ID: {sessionId}");
        Console.WriteLine($"   Original Folder: {folder}");
        Console.WriteLine($"   Created At: {sessionData.CreatedAt:yyyy-MM-dd HH:mm:ss} UTC");
        Console.WriteLine();

        session = await client.ResumeSessionAsync(sessionId);
        Console.WriteLine("✅ Session resumed successfully!");
    }
    else
    {
        // Create new session
        if (string.IsNullOrEmpty(folder))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Error: --folder is required when not resuming a session.");
            Console.ResetColor();
            Environment.Exit(1);
        }

        if (!Directory.Exists(folder))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Error: Folder not found: {folder}");
            Console.ResetColor();
            Environment.Exit(1);
        }

        Console.WriteLine($"📁 Auditing folder: {folder}");
        Console.WriteLine();

        // Create AIFunction for the custom tool using AIFunctionFactory
        var inspectTool = AIFunctionFactory.Create(
            ([System.ComponentModel.Description("The full path to the .csproj file to inspect")] string filePath) =>
            {
                return InspectProjectReferencesAsync(filePath);
            },
            name: "inspect_project_references",
            description: "Inspects a .csproj file and returns the list of project references. This tool reads the XML content of a .csproj file and extracts all ProjectReference elements."
        );

        // Create a new session with custom tools
        session = await client.CreateSessionAsync(new SessionConfig
        {
            SystemMessage = new SystemMessageConfig
            {
                Content = """
                    You are an expert software architect reviewing .NET project structures.
                    Your task is to audit the architectural dependencies of projects.
                    Use the 'inspect_project_references' tool to examine .csproj files and identify their dependencies.
                    """
            },
            Tools = new List<AIFunction> { inspectTool },
            Streaming = true
        });

        sessionId = session.SessionId;
        Console.WriteLine($"🔑 Session ID: {sessionId}");
        Console.WriteLine();
    }

    // Set up event handlers for streaming responses
    var responseBuilder = new System.Text.StringBuilder();
    var isSessionIdle = false;

    session.On(e =>
    {
        if (e is AssistantMessageDeltaEvent deltaEvent)
        {
            var delta = deltaEvent.Data.DeltaContent;
            if (!string.IsNullOrEmpty(delta))
            {
                Console.Write(delta);
                responseBuilder.Append(delta);
            }
        }
        else if (e is SessionIdleEvent)
        {
            isSessionIdle = true;
        }
    });

    // Build the audit prompt
    var auditPrompt = $"""
        Please audit the folder: {folder}
        
        Task:
        1. Find all .csproj files in this folder and its subdirectories.
        2. For each .csproj file found, use the 'inspect_project_references' tool to get its project references.
        3. Check if any project with 'Domain' in its name references a project with 'Infrastructure' in its name.
        4. Report any violations found. This is a violation of Clean Architecture principles.
        5. If no violations are found, report that the architecture is clean.
        6. Provide a summary with:
           - Total projects analyzed
           - Number of violations found
           - Details of each violation
        """;

    Console.WriteLine("🤖 Starting architectural audit...");
    Console.WriteLine(new string('─', 50));
    Console.WriteLine();

    // Send the audit request
    await session.SendAsync(new MessageOptions { Prompt = auditPrompt });

    // Wait for the session to become idle (indicating completion)
    while (!isSessionIdle)
    {
        await Task.Delay(100);
    }

    Console.WriteLine();
    Console.WriteLine(new string('─', 50));
    Console.WriteLine("✅ Audit completed!");
    Console.WriteLine();

    // Save session if requested
    if (saveSession && string.IsNullOrEmpty(resumeSessionFile))
    {
        var savedPath = await SessionManager.SaveSessionAsync(sessionId, folder);
        Console.WriteLine($"💾 Session saved to: {savedPath}");
        Console.WriteLine($"   You can resume this session later with: --resume \"{savedPath}\"");
    }
    
    await client.StopAsync();
}

static async Task<string> InspectProjectReferencesAsync(string filePath)
{
    try
    {
        if (!File.Exists(filePath))
        {
            return JsonSerializer.Serialize(new
            {
                success = false,
                error = $"File not found: {filePath}"
            }, new JsonSerializerOptions { WriteIndented = true });
        }

        var doc = await Task.Run(() => XDocument.Load(filePath));
        var projectReferences = doc.Descendants("ProjectReference")
            .Select(pr => pr.Attribute("Include")?.Value)
            .Where(include => include != null)
            .Select(include => include!)
            .ToList();

        return JsonSerializer.Serialize(new
        {
            success = true,
            filePath = filePath,
            projectReferences = projectReferences,
            count = projectReferences.Count
        }, new JsonSerializerOptions { WriteIndented = true });
    }
    catch (Exception ex)
    {
        return JsonSerializer.Serialize(new
        {
            success = false,
            error = ex.Message
        }, new JsonSerializerOptions { WriteIndented = true });
    }
}
