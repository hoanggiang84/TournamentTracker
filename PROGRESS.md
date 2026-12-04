# Implementation Progress

This document tracks the current implementation status of **TournamentTracker**.

## Completed

### Core Library (`TrackerLibrary`)
- [x] Domain models (`PersonModel`, `TeamModel`, `PrizeModel`, `TournamentModel`, `MatchupModel`, `MatchupEntryModel`)
- [x] `DatabaseType` enum and `GlobalConfig` connection setup
- [x] Single-elimination bracket generation (`TournamentLogic.CreateRounds`):
  - Random team ordering
  - Round count and first-round bye calculation
  - Round 1 and subsequent round creation with `ParentMatchup` links
- [x] Tournament progression, scoring, and completion (`TournamentLogic.UpdateTournamentResults`, `CalculatePrizePayout`, `BuildTournamentCompletionSummary`)
- [x] Data access interface (`IDataConnection`) for creating people, teams, prizes, and tournaments, listing people/teams/tournaments, and updating matchups
- [x] SQL Server connector (`SqlConnector`) using Dapper and stored procedures (`sqlqueries/*.sql`)
- [x] CSV text file connector (`TextConnector` & `TextConnectorProcessor`) for reading/writing models, rounds, and tournaments

### Desktop UI (`UIForm`)
- [x] `TournamentDashboard` form: load existing tournaments, launch `TournamentCreator` and `TournamentViewer`, and set as startup form in `Program.cs`
- [x] `TournamentViewer` form: display rounds and matchups, filter unplayed matches, validate and record scores, advance brackets, and show completion/payout summary
- [x] `TournamentCreator` form: set tournament name and entry fee, add/remove teams and prizes, generate rounds, and save tournaments
- [x] `TeamCreator` form: create new players, assign/remove team members, save teams, and return results via `ITeamRequester`
- [x] `PrizeCreator` form: validate and create prizes (fixed amount or percentage) and return results via `IPrizeRequester`

---

## Remaining / Not Yet Implemented

### Data Access (`TrackerLibrary`)
- [x] Add methods to `IDataConnection`, `SqlConnector`, and `TextConnector` to load existing tournaments (`GetAllTournaments`)
- [x] Add methods to update matchup scores and winners (`UpdateMatchup`)
- [x] Add corresponding SQL stored procedures for fetching tournaments/matchups and updating matchup results

### Tournament Progression & Scoring (`TrackerLibrary`)
- [x] Score validation and winner determination logic
- [x] Advancing matchup winners into subsequent rounds
- [x] Detecting tournament completion and calculating final prize payouts

### Desktop UI (`UIForm`)
- [x] Wire up `TournamentDashboard` code-behind (load existing tournaments, launch `TournamentCreator` and `TournamentViewer`)
- [x] Update `Program.cs` to launch `TournamentDashboard` as the startup form instead of `TournamentCreator`
- [x] Wire up `TournamentViewer` code-behind (display rounds/matchups, filter unplayed matches, record scores, and advance brackets)
