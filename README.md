# TournamentTracker

A C# (.NET Framework 4.6.1) Windows Forms desktop application for creating and managing single-elimination tournament brackets—including players, teams, prizes, rounds, and matchups.

## Solution Structure

```text
TournamentTracker.sln
├── TrackerLibrary/        # Core class library (models, bracket logic, data access)
│   ├── Models/            # Domain models (Tournament, Team, Person, Prize, Matchup, MatchupEntry)
│   ├── DataAccess/        # IDataConnection interface, SQL Server (Dapper) & CSV text connectors
│   ├── TournamentLogic.cs # Single-elimination bracket & bye generation
│   └── GlobalConfig.cs    # Connection initialization and configuration helpers
├── UIForm/                # Windows Forms desktop UI
│   ├── Program.cs         # Application entry point & data backend selection
│   ├── TournamentCreator.cs
│   ├── TeamCreator.cs
│   ├── PrizeCreator.cs
│   ├── TournamentDashboard.cs
│   ├── TournamentViewer.cs
│   └── App.config         # File storage path and SQL Server connection string
└── sqlqueries/            # T-SQL stored procedure scripts for SQL Server backend
```

## Key Features

- **Domain Modeling**: Models tournaments with entry fees, teams, players (name, email, phone), placement prizes (fixed amount or percentage), and multi-round matchup trees.
- **Automatic Bracket Generation**: `TournamentLogic.CreateRounds` shuffles entered teams, calculates the required number of rounds (next power of 2) and first-round byes, builds Round 1 matchups, and chains subsequent rounds via `ParentMatchup` references.
- **Pluggable Storage Backends**: Uses the `IDataConnection` interface configured in `GlobalConfig.InitializeConnections`:
  - **CSV Text Files (`TextConnector`)**: Persists data to CSV files (`PersonModels.csv`, `TeamModels.csv`, `PrizeModels.csv`, `TournamentModels.csv`, `MatchupModels.csv`, `MatchupEntryModels.csv`) in the directory specified by `filePath` in `UIForm/App.config`.
  - **SQL Server (`SqlConnector`)**: Persists data to a `Tournaments` database using **Dapper** and the stored procedures in `sqlqueries/`.

## Configuration

Update `UIForm/App.config` before running:
- **Text file storage**: Set `<add key="filePath" value="..." />` to a valid local directory.
- **SQL Server storage**: Update the `Tournaments` connection string and execute the stored procedure scripts in `sqlqueries/` against your database.

Switch between storage backends in `UIForm/Program.cs`:
```csharp
GlobalConfig.InitializeConnections(DatabaseType.TextFile); // or DatabaseType.Sql
```

## Dependencies

- .NET Framework 4.6.1
- [Dapper](https://github.com/DapperLib/Dapper) `2.0.123` (in `TrackerLibrary`)
