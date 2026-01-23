using System.Text.Json;

namespace ArchGuardian;

/// <summary>
/// Manages saving and loading of Copilot session data.
/// </summary>
public class SessionManager
{
    private const string SessionFileExtension = ".session.json";

    public record SessionData(string SessionId, string FolderPath, DateTime CreatedAt);

    /// <summary>
    /// Saves session data to a JSON file.
    /// </summary>
    public static async Task<string> SaveSessionAsync(string sessionId, string folderPath)
    {
        var sessionData = new SessionData(sessionId, folderPath, DateTime.UtcNow);
        var fileName = $"archguardian_{DateTime.UtcNow:yyyyMMdd_HHmmss}{SessionFileExtension}";
        var filePath = Path.Combine(Environment.CurrentDirectory, fileName);

        var json = JsonSerializer.Serialize(sessionData, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(filePath, json);

        return filePath;
    }

    /// <summary>
    /// Loads session data from a JSON file.
    /// </summary>
    public static async Task<SessionData> LoadSessionAsync(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Session file not found: {filePath}");
        }

        var json = await File.ReadAllTextAsync(filePath);
        var sessionData = JsonSerializer.Deserialize<SessionData>(json);

        if (sessionData == null)
        {
            throw new InvalidDataException("Failed to deserialize session data.");
        }

        return sessionData;
    }
}
