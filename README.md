# ArchGuardian
AI-Powered Architectural Governance Bot featuring Github Copilot SDK (Released Jan 22, 2026)

## Overview

ArchGuardian is a .NET 9 CLI application that uses the GitHub Copilot SDK to audit local repository architecture. It leverages the power of AI to analyze project dependencies and enforce architectural principles like Clean Architecture.

## Features

- **Custom Tool Integration**: Implements `inspect_project_references` custom tool to read and analyze .csproj files
- **Streaming Responses**: Real-time streaming of the AI Assistant's analysis to the console
- **Session Management**: Save and resume audit sessions for long-running or repeated analyses
- **Architecture Validation**: Automatically detects violations such as Domain projects referencing Infrastructure projects

## Requirements

- .NET 9 SDK
- GitHub Copilot SDK 0.1.16
- GitHub Copilot subscription (required for the Copilot API)

## Installation

```bash
git clone https://github.com/husseinbbassam/ArchGuardian.git
cd ArchGuardian/ArchGuardian
dotnet build
```

## Usage

### Basic Audit
Audit a folder containing .NET projects:
```bash
dotnet run -- --folder /path/to/your/projects
```

### Audit with Session Save
Audit and save the session for later review:
```bash
dotnet run -- --folder /path/to/your/projects --save
```

### Resume Session
Resume a previously saved session:
```bash
dotnet run -- --resume archguardian_20260123_120000.session.json
```

### Help
Display help information:
```bash
dotnet run -- --help
```

## How It Works

1. **Custom Tool Definition**: The app defines a custom `inspect_project_references` tool that reads .csproj files and extracts ProjectReference elements.

2. **Copilot Session**: Creates a session with the GitHub Copilot SDK, registering the custom tool and providing architectural expertise through system messages.

3. **AI-Powered Analysis**: The Copilot Agent analyzes the projects using the custom tool to check for architectural violations.

4. **Streaming Output**: Results are streamed in real-time to the console using event handlers.

5. **Session Persistence**: Sessions can be saved to JSON files and resumed later.

## Architecture

```
ArchGuardian/
├── Program.cs              # Main entry point and orchestration
├── SessionManager.cs       # Session save/resume functionality
└── ArchGuardian.csproj    # Project file with SDK dependencies
```

## Example Output

```
╔══════════════════════════════════════════════════╗
║       ArchGuardian - Architecture Auditor        ║
║         Powered by GitHub Copilot SDK            ║
╚══════════════════════════════════════════════════╝

📁 Auditing folder: /path/to/projects
🔑 Session ID: abc123...

🤖 Starting architectural audit...
──────────────────────────────────────────────────

[AI Assistant streams analysis here...]

──────────────────────────────────────────────────
✅ Audit completed!

💾 Session saved to: archguardian_20260123_120000.session.json
   You can resume this session later with: --resume "archguardian_20260123_120000.session.json"
```

## License

MIT License - see LICENSE file for details

