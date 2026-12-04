# Database & Storage Setup

TournamentTracker supports two interchangeable storage backends configured in `UIForm/Program.cs` and `UIForm/App.config`.

---

## Option 1: CSV Text Files (`DatabaseType.TextFile`)

1. Create a folder on disk (e.g., `C:\Data\TournamentTracker`).
2. Set `filePath` in `UIForm/App.config`:
   ```xml
   <add key="filePath" value="C:\Data\TournamentTracker"/>
   ```
3. Ensure `UIForm/Program.cs` initializes:
   ```csharp
   GlobalConfig.InitializeConnections(DatabaseType.TextFile);
   ```

The application automatically creates and maintains six CSV files in `filePath`:

| File | Format |
| --- | --- |
| `PersonModels.csv` | `Id,FirstName,LastName,EmailAddress,CellphoneNumber` |
| `TeamModels.csv` | `Id,TeamName,PersonId\|PersonId\|...` |
| `PrizeModels.csv` | `Id,PlaceNumber,PlaceName,PrizeAmount,PrizePercentage` |
| `MatchupEntryModels.csv` | `Id,TeamCompetingId,Score,ParentMatchupId` |
| `MatchupModels.csv` | `Id,EntryId\|EntryId,WinnerId,MatchupRound` |
| `TournamentModels.csv` | `Id,TournamentName,EntryFee,TeamId\|...,PrizeId\|...,MatchupId^MatchupId\|...` |

> **Note:** Avoid commas (`,`), pipes (`|`), or carets (`^`) in text inputs when using the CSV backend.

---

## Option 2: SQL Server (`DatabaseType.Sql`)

### 1. Create the `Tournaments` Database and Tables

Create a database named `Tournaments` with the following tables:

```sql
CREATE TABLE dbo.People (
    id int IDENTITY(1,1) PRIMARY KEY,
    FirstName nvarchar(100) NOT NULL,
    LastName nvarchar(100) NOT NULL,
    EmailAddress nvarchar(200) NOT NULL,
    CellphoneNumber varchar(20) NULL
);

CREATE TABLE dbo.Teams (
    id int IDENTITY(1,1) PRIMARY KEY,
    TeamName nvarchar(100) NOT NULL
);

CREATE TABLE dbo.TeamMembers (
    id int IDENTITY(1,1) PRIMARY KEY,
    TeamId int NOT NULL FOREIGN KEY REFERENCES dbo.Teams(id),
    PersonId int NOT NULL FOREIGN KEY REFERENCES dbo.People(id)
);

CREATE TABLE dbo.Prizes (
    id int IDENTITY(1,1) PRIMARY KEY,
    PlaceNumber int NOT NULL,
    PlaceName nvarchar(50) NOT NULL,
    PrizeAmount money NOT NULL DEFAULT 0,
    PrizePercentage float NOT NULL DEFAULT 0
);

CREATE TABLE dbo.Tournaments (
    id int IDENTITY(1,1) PRIMARY KEY,
    TournamentName nvarchar(200) NOT NULL,
    EntryFee money NOT NULL DEFAULT 0,
    Active bit NOT NULL DEFAULT 1
);

CREATE TABLE dbo.TournamentPrizes (
    id int IDENTITY(1,1) PRIMARY KEY,
    TournamentId int NOT NULL FOREIGN KEY REFERENCES dbo.Tournaments(id),
    PrizeId int NOT NULL FOREIGN KEY REFERENCES dbo.Prizes(id)
);

CREATE TABLE dbo.TournamentEntries (
    id int IDENTITY(1,1) PRIMARY KEY,
    TournamentId int NOT NULL FOREIGN KEY REFERENCES dbo.Tournaments(id),
    TeamId int NOT NULL FOREIGN KEY REFERENCES dbo.Teams(id)
);

CREATE TABLE dbo.Matchups (
    id int IDENTITY(1,1) PRIMARY KEY,
    TournamentId int NOT NULL FOREIGN KEY REFERENCES dbo.Tournaments(id),
    WinnerId int NULL FOREIGN KEY REFERENCES dbo.Teams(id),
    MatchupRound int NOT NULL
);

CREATE TABLE dbo.MatchupEntries (
    id int IDENTITY(1,1) PRIMARY KEY,
    MatchupId int NOT NULL FOREIGN KEY REFERENCES dbo.Matchups(id),
    ParentMatchupId int NULL FOREIGN KEY REFERENCES dbo.Matchups(id),
    TeamCompetingId int NULL FOREIGN KEY REFERENCES dbo.Teams(id),
    Score float NULL
);
```

### 2. Create Stored Procedures

Run all scripts in `sqlqueries/` against the `Tournaments` database:

| Category | Stored Procedures |
| --- | --- |
| **People** | `spPeople_Insert.sql`, `spPeople_GetAll` *(create `SELECT * FROM dbo.People` if not present)* |
| **Teams** | `spTeams_Insert.sql`, `spTeams_GetAll.sql`, `spTeamMembers_Insert.sql`, `spTeamMembers_GetByTeam.sql`, `spTeam_GetByTournament.sql` |
| **Prizes** | `spPrizes_Insert.sql`, `spPrizes_GetByTournament.sql` |
| **Tournaments** | `spTournaments_Insert.sql`, `spTournaments_GetAll.sql`, `spTournaments_Complete.sql`, `spTournamentEntries_Insert.sql`, `spTournamentPrizes_Insert.sql` |
| **Matchups** | `spMatchups_Insert.sql`, `spMatchups_GetByTournament.sql`, `spMatchups_Update.sql`, `spMatchupEntries_Insert.sql`, `spMatchupEntries_GetByMatchup.sql`, `spMatchupEntries_Update.sql` |

### 3. Update Configuration

1. Update the `Tournaments` connection string in `UIForm/App.config` to point to your SQL Server instance.
2. In `UIForm/Program.cs`, switch to:
   ```csharp
   GlobalConfig.InitializeConnections(DatabaseType.Sql);
   ```
