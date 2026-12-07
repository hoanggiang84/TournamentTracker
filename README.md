# TournamentTracker

A C# (.NET Framework 4.6.1) Windows Forms desktop application for creating and managing single-elimination tournament brackets—including players, teams, prizes, rounds, matchup scoring, bracket progression, and final prize payouts.

## Features

- **Tournament Dashboard**: Load existing active tournaments or launch the tournament creator.
- **Tournament, Team & Prize Creation**: Create players, group them into teams, configure fixed-amount or percentage-based prizes, set entry fees, and generate brackets automatically.
- **Single-Elimination Bracket Generation**: Shuffles entered teams, computes the required rounds (next power of 2) and first-round byes, links matchups across rounds via `ParentMatchup`, and auto-advances first-round byes.
- **Matchup Scoring & Progression**: View matchups by round, filter to unplayed matches, validate and record scores (supporting either higher-score-wins or lower-score-wins via config), lock scored matchups, advance winners automatically, and display final 1st/2nd place prize payouts on completion.
- **Pluggable Storage Backends**: Switch between **CSV Text Files** (`TextConnector`, with automatic directory creation, invariant-culture formatting, and single-pass loading) and **SQL Server + Dapper** (`SqlConnector`, with transactional multi-step writes) via `IDataConnection`.

## Solution Structure

```text
TournamentTracker.sln
├── TrackerLibrary/        # Core class library (models, bracket & scoring logic, data access)
│   ├── Models/            # PersonModel, TeamModel, PrizeModel, TournamentModel, MatchupModel, MatchupEntryModel
│   ├── DataAccess/        # IDataConnection, SqlConnector, TextConnector, TextConnectorProcessor
│   ├── TournamentLogic.cs # Bracket generation, scoring, winner advancement, completion & payouts
│   └── GlobalConfig.cs    # Connection initialization and AppSettings lookup
├── UIForm/                # Windows Forms desktop UI
│   ├── Program.cs         # Entry point (launches TournamentDashboard) & backend selection
│   ├── TournamentDashboard.cs
│   ├── TournamentCreator.cs
│   ├── TournamentViewer.cs
│   ├── TeamCreator.cs
│   ├── PrizeCreator.cs
│   └── App.config         # Storage path, SQL connection string, and scoring rule
├── sqlqueries/            # T-SQL stored procedures for the SQL Server backend
├── docs/                  # Architecture, database/storage setup, and quick guide
└── USER_MANUAL.md         # Full end-user manual and troubleshooting reference
```

## Getting Started

### Prerequisites
- Windows with Visual Studio 2019/2022 (or MSBuild with .NET Framework 4.6.1+ Developer Pack)
- NuGet package restore for `Dapper 2.0.123`
- *(Optional)* SQL Server / SQL Server Express if using the SQL backend

### Configuration (`UIForm/App.config`)
```xml
<appSettings>
  <add key="filePath" value="Data"/>
  <add key="greaterWins" value="1"/>
</appSettings>
<connectionStrings>
  <add name="Tournaments" connectionString="Server=.\SQLEXPRESS;Database=Tournaments;Trusted_Connection=True;" providerName="System.Data.SqlClient"/>
</connectionStrings>
```
- `filePath`: Directory where CSV files are stored when using `DatabaseType.TextFile` (relative to the application directory or an absolute path; created automatically on first save).
- `greaterWins`: `"1"` for higher score wins (default), `"0"` for lower score wins (e.g., golf).
- `Tournaments`: SQL Server connection string when using `DatabaseType.Sql`.

### Selecting the Storage Backend (`UIForm/Program.cs`)
```csharp
GlobalConfig.InitializeConnections(DatabaseType.TextFile); // or DatabaseType.Sql
```

### Build & Run
1. Open `TournamentTracker.sln` in Visual Studio.
2. Restore NuGet packages (`Dapper 2.0.123`).
3. Set `UIForm` as the startup project and press **F5**.

## Documentation

- [User Manual](USER_MANUAL.md) — Complete end-user manual covering setup, configuration, workflows, validation rules, and troubleshooting.
- [Architecture Overview](docs/ARCHITECTURE.md) — Solution design, domain models, bracket/scoring flow, and data access pattern.
- [Database & Storage Setup](docs/DATABASE_SETUP.md) — SQL Server schema, stored procedures, and CSV file formats.
- [Quick User Guide](docs/USER_GUIDE.md) — Concise walkthrough for creating and running a tournament.
- [Implementation Progress](PROGRESS.md) — Feature checklist and implementation status.

## Dependencies

- .NET Framework 4.6.1 (runs on .NET Framework 4.8)
- [Dapper](https://github.com/DapperLib/Dapper) `2.0.123`
