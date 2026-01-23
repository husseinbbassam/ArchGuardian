# Developer Guide

## Custom Tool: inspect_project_references

The `inspect_project_references` tool is implemented as a C# lambda function that is converted to an `AIFunction` using the `AIFunctionFactory.Create` method from Microsoft.Extensions.AI.

### Implementation Details

```csharp
var inspectTool = AIFunctionFactory.Create(
    ([Description("The full path to the .csproj file to inspect")] string filePath) =>
    {
        return InspectProjectReferencesAsync(filePath);
    },
    name: "inspect_project_references",
    description: "Inspects a .csproj file and returns the list of project references..."
);
```

The tool:
1. Takes a file path as input
2. Parses the .csproj XML file using LINQ to XML
3. Extracts all `<ProjectReference>` elements
4. Returns a JSON response with the list of project references

### Tool Schema

The tool is automatically registered with the Copilot Session and can be invoked by the AI agent with this schema:

```json
{
  "name": "inspect_project_references",
  "description": "Inspects a .csproj file and returns the list of project references...",
  "parameters": {
    "type": "object",
    "properties": {
      "filePath": {
        "type": "string",
        "description": "The full path to the .csproj file to inspect"
      }
    },
    "required": ["filePath"]
  }
}
```

### Response Format

```json
{
  "success": true,
  "filePath": "/path/to/Project.csproj",
  "projectReferences": [
    "../OtherProject/OtherProject.csproj",
    "../AnotherProject/AnotherProject.csproj"
  ],
  "count": 2
}
```

## Event Handling

The application uses the Copilot SDK's event system to handle streaming responses:

### AssistantMessageDeltaEvent
Fired when the AI assistant sends a chunk of its response. The delta content is written to the console in real-time.

```csharp
session.On(e =>
{
    if (e is AssistantMessageDeltaEvent deltaEvent)
    {
        var delta = deltaEvent.Data.DeltaContent;
        if (!string.IsNullOrEmpty(delta))
        {
            Console.Write(delta);
        }
    }
});
```

### SessionIdleEvent
Fired when the session becomes idle, indicating that the AI has completed its response.

```csharp
session.On(e =>
{
    if (e is SessionIdleEvent)
    {
        isSessionIdle = true;
    }
});
```

## Session Management

Sessions are saved to JSON files with the following structure:

```json
{
  "SessionId": "abc123-def456-...",
  "FolderPath": "/path/to/projects",
  "CreatedAt": "2026-01-23T12:00:00Z"
}
```

The session can be resumed later using:
```bash
dotnet run -- --resume archguardian_20260123_120000.session.json
```

## Testing Without Copilot API

**Note**: To fully test this application, you need:
1. A GitHub Copilot subscription
2. The Copilot CLI or API configured on your machine
3. Proper authentication tokens

Without these, the application will fail when trying to connect to the Copilot service. This is expected behavior as the SDK requires actual Copilot API access.

## Extending the Tool

To add more custom tools:

1. Create a new function that follows the same pattern
2. Register it with the `AIFunctionFactory.Create` method
3. Add it to the `Tools` collection in the `SessionConfig`

Example:
```csharp
var newTool = AIFunctionFactory.Create(
    ([Description("Tool parameter")] string param) =>
    {
        return YourToolImplementationAsync(param);
    },
    name: "your_tool_name",
    description: "What your tool does"
);

session = await client.CreateSessionAsync(new SessionConfig
{
    Tools = new List<AIFunction> { inspectTool, newTool },
    // ... other config
});
```
