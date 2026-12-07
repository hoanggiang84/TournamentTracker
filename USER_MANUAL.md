# TournamentTracker User Manual

Welcome to **TournamentTracker**, a Windows desktop application for creating, managing, and scoring single-elimination tournaments.

---

## Table of Contents

1. [System Requirements](#1-system-requirements)
2. [Installation & Configuration](#2-installation--configuration)
   - [CSV Text File Storage (Default)](#csv-text-file-storage-default)
   - [SQL Server Storage](#sql-server-storage)
   - [Scoring Rule (`greaterWins`)](#scoring-rule-greaterwins)
3. [Tournament Dashboard](#3-tournament-dashboard)
4. [Creating a Tournament](#4-creating-a-tournament)
   - [Adding & Creating Teams](#adding--creating-teams)
   - [Adding & Creating Players](#adding--creating-players)
   - [Adding & Creating Prizes](#adding--creating-prizes)
   - [Generating the Bracket](#generating-the-bracket)
5. [Viewing & Scoring Matchups](#5-viewing--scoring-matchups)
6. [Tournament Completion & Prize Payouts](#6-tournament-completion--prize-payouts)
7. [Validation Rules & Input Constraints](#7-validation-rules--input-constraints)
8. [Troubleshooting](#8-troubleshooting)

---

## 1. System Requirements

- **Operating System:** Windows 10 / 11
- **Runtime:** .NET Framework 4.6.1 or later (tested on .NET Framework 4.8)
- **Optional:** SQL Server / SQL Server Express (only required when using the SQL backend)

---

## 2. Installation & Configuration

Open `TournamentTracker.sln` in Visual Studio, restore NuGet packages (`Dapper 2.0.123`), set `UIForm` as the startup project, and build/run the application.

Configuration is managed in `UIForm/App.config` and `UIForm/Program.cs`.

### CSV Text File Storage (Default)

By default, `UIForm/Program.cs` uses local CSV text files:

```csharp
GlobalConfig.InitializeConnections(DatabaseType.TextFile);
```

In `UIForm/App.config`:

```xml
<appSettings>
  <add key="filePath" value="Data"/>
  <add key="greaterWins" value="1"/>
</appSettings>
```

- `filePath` may be a relative path (e.g., `Data`, resolved relative to the executable directory) or an absolute path (e.g., `C:\Data\TournamentTracker`).
- The target folder is **created automatically** on first save.
- All numeric values are stored in invariant format (`.` decimal separator) so CSV files work consistently across regional Windows locales.

### SQL Server Storage

To use SQL Server instead of CSV files:

1. Create a database named `Tournaments` and its tables using the schema in [docs/DATABASE_SETUP.md](docs/DATABASE_SETUP.md).
2. Execute all `.sql` scripts in the `sqlqueries/` folder (including `spPeople_GetAll.sql`) against the `Tournaments` database.
3. Update the `Tournaments` connection string in `UIForm/App.config`:
   ```xml
   <connectionStrings>
     <add name="Tournaments" connectionString="Server=.\SQLEXPRESS;Database=Tournaments;Trusted_Connection=True;" providerName="System.Data.SqlClient"/>
   </connectionStrings>
   ```
4. Switch `UIForm/Program.cs` to:
   ```csharp
   GlobalConfig.InitializeConnections(DatabaseType.Sql);
   ```

### Scoring Rule (`greaterWins`)

In `UIForm/App.config`:

- `<add key="greaterWins" value="1"/>` — **Higher score wins** (default; e.g., basketball, soccer).
- `<add key="greaterWins" value="0"/>` — **Lower score wins** (e.g., golf).

---

## 3. Tournament Dashboard

Launching the application opens the **Tournament Dashboard**:

- **Load Existing Tournament:** Lists all active tournaments. Select one from the dropdown and click **Load Tournament** to open its bracket in the **Tournament Viewer**. If a viewer for that tournament is already open, it is brought to the front instead of opening a duplicate window.
- **Create Tournament:** Opens the **Tournament Creator** window to configure and launch a new tournament.

Whenever a tournament is created or completed, the dashboard list refreshes automatically.

---

## 4. Creating a Tournament

In the **Tournament Creator** window:

1. **Tournament Name:** Enter a non-empty name for the tournament.
2. **Entry Fee:** Enter a valid non-negative number (e.g., `0` or `25.00`).

### Adding & Creating Teams

At least **2 teams** are required.

- **Use an existing team:** Select a team from the **Select Team** dropdown and click **Add Team**.
- **Remove a team:** Select a team in the **Tournament Teams** list and click **Remove Selected**.
- **Create a new team:** Click **Create New Team** to open the **Team Creator** dialog:
  1. Enter a **Team Name**.
  2. Add existing players from **Select Team Member** → **Add Member**, or create new players (see below).
  3. To remove a player from the team, select them in the player list and click **Remove Selected**.
  4. Click **Create Team** to save the team and add it directly to the tournament. *(If no members are added, you will be asked to confirm before creating an empty team.)*

### Adding & Creating Players

Inside the **Team Creator** dialog:

1. Fill in **First Name**, **Last Name**, **Email**, and **Phone Number** (email must be a valid email address format).
2. Click **Create Member** to save the player and add them to the current team.

### Adding & Creating Prizes

Prizes are optional.

- Click **Create Prize** to open the **Prize Creator** dialog:
  1. Enter a **Place Number** (`1` for 1st place, `2` for 2nd place, etc.).
  2. Enter a **Place Name** (e.g., `Champion`, `Runner-Up`).
  3. Select either:
     - **Prize Amount** (fixed payout amount), or
     - **Prize Percentage** (`0`–`100`% of total entry fees collected = `EnteredTeams.Count × EntryFee`).
  4. Click **Create Prize** to save and attach it to the tournament.
- Duplicate place numbers and total prize percentages exceeding `100%` are prevented.
- To remove a prize from the tournament, select it in the **Prizes** list and click **Remove Selected**.

### Generating the Bracket

Click **Create Tournament** to:

1. Randomly shuffle the entered teams.
2. Compute the number of rounds (next power of 2) and first-round byes.
3. Save the tournament, prizes, teams, matchups, and matchup entries.
4. Automatically advance any first-round byes into Round 2.
5. Open the **Tournament Viewer** for the new tournament.

---

## 5. Viewing & Scoring Matchups

In the **Tournament Viewer** window:

1. **Round Selector:** Choose a round from the **Round** dropdown.
2. **Unplayed Only:** Check this box to show only matchups without a winner yet.
3. **Matchup List:** Select a matchup to view its teams and scores in the right panel:
   - `<bye>` — First-round bye; the team has already been advanced automatically.
   - `Not Yet Set` — Waiting for the winner from a previous round's matchup.
4. **Scoring a Matchup:**
   - Scoring controls are enabled only for unplayed matchups where both teams are determined.
   - Enter numeric scores for both teams and click **Score**.
   - Ties (equal scores) and `0` vs `0` are not permitted.
   - Once scored, the winner is saved and automatically placed into the next round's matchup. Already-scored matchups become read-only to preserve bracket integrity.

---

## 6. Tournament Completion & Prize Payouts

When the final matchup in the last round is scored:

1. The tournament is marked complete:
   - **SQL Server:** `Active` is set to `0` via `dbo.spTournaments_Complete`.
   - **CSV Text Files:** The tournament and its matchups/entries are removed from the active CSV files.
2. A **Tournament Complete** summary dialog displays:
   - **1st Place** winner and calculated 1st-place prize payout (if configured).
   - **2nd Place** runner-up and calculated 2nd-place prize payout (if configured).
3. Closing the dialog closes the viewer and refreshes the **Tournament Dashboard**.

---

## 7. Validation Rules & Input Constraints

| Area | Rules |
| --- | --- |
| **CSV Storage Text Fields** | Commas (`,`), pipes (`\|`), carets (`^`), and line breaks are not allowed in names, emails, or phone numbers when using CSV storage. |
| **Tournament** | Non-empty name, entry fee `>= 0`, at least 2 teams. |
| **Team & Player** | Non-empty team name; players require first name, last name, valid email address, and phone number. |
| **Prize** | Place number `>= 1`, non-empty place name, positive amount or percentage (`0`–`100`), no duplicate place numbers, total percentage `<= 100%`. |
| **Matchup Score** | Both teams must be determined, matchup must not already be scored, scores must be valid numbers, no ties, and not `0`–`0`. |

---

## 8. Troubleshooting

- **"Could not find stored procedure 'dbo.spPeople_GetAll'" (SQL mode):**
  Ensure you ran all scripts in `sqlqueries/`, including `sqlqueries/spPeople_GetAll.sql`, against your `Tournaments` database.
- **"Connection string 'Tournaments' was not found":**
  Verify `<connectionStrings>` in `UIForm/App.config` contains an entry named `Tournaments`.
- **CSV files not appearing where expected:**
  Check `<add key="filePath" ... />` in `UIForm/App.config`. Relative paths like `Data` are created inside the application's output folder (e.g., `UIForm\bin\Debug\Data`).
- **Score button is disabled:**
  A matchup can only be scored when both competing teams are set and the matchup has not already been scored.
