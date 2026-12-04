# Architecture Overview

**TournamentTracker** is structured into two projects: a UI-agnostic core library (`TrackerLibrary`) and a Windows Forms desktop frontend (`UIForm`).

## High-Level Design

```mermaid
flowchart LR
    UI["UIForm (WinForms)"] --> Logic["TournamentLogic"]
    UI --> Config["GlobalConfig.Connection (IDataConnection)"]
    Logic --> Config
    Config --> SQL["SqlConnector (Dapper + SQL Server)"]
    Config --> CSV["TextConnector (CSV Files)"]
```

- **`TrackerLibrary`** owns all domain models, bracket generation, scoring/progression rules, and data persistence. It has no dependency on `System.Windows.Forms`.
- **`UIForm`** handles user interaction, form validation, and data binding, communicating with child dialogs via requester interfaces (`ITeamRequester`, `IPrizeRequester`) and with tournament completion via `TournamentModel.OnTournamentComplete`.

---

## Domain Models (`TrackerLibrary/Models`)

```mermaid
classDiagram
    class TournamentModel {
        +int Id
        +string TournamentName
        +decimal EntryFee
        +List~TeamModel~ EnteredTeams
        +List~PrizeModel~ Prizes
        +List~List~MatchupModel~~ Rounds
        +event OnTournamentComplete
    }

    class TeamModel {
        +int Id
        +string TeamName
        +List~PersonModel~ TeamMembers
    }

    class PersonModel {
        +int Id
        +string FirstName
        +string LastName
        +string EmailAddress
        +string CellphoneNumber
        +string FullName
    }

    class PrizeModel {
        +int Id
        +int PlaceNumber
        +string PlaceName
        +decimal PrizeAmount
        +double PrizePercentage
    }

    class MatchupModel {
        +int Id
        +List~MatchupEntryModel~ Entries
        +int WinnerId
        +TeamModel Winner
        +int MatchupRound
        +string DisplayName
    }

    class MatchupEntryModel {
        +int Id
        +int TeamCompetingId
        +TeamModel TeamCompeting
        +double Score
        +int ParentMatchupId
        +MatchupModel ParentMatchup
    }

    TournamentModel --> TeamModel : EnteredTeams
    TournamentModel --> PrizeModel : Prizes
    TournamentModel --> MatchupModel : Rounds
    TeamModel --> PersonModel : TeamMembers
    MatchupModel --> MatchupEntryModel : Entries
    MatchupModel --> TeamModel : Winner
    MatchupEntryModel --> TeamModel : TeamCompeting
    MatchupEntryModel --> MatchupModel : ParentMatchup
```

---

## Data Access Layer (`TrackerLibrary/DataAccess`)

All persistence goes through `IDataConnection`:

| Method | Purpose |
| --- | --- |
| `CreatePerson` / `GetAllPersons` | Persist and list players |
| `CreateTeam` / `GetAllTeams` | Persist and list teams with their members |
| `CreatePrize` | Persist prize definitions |
| `CreateTournament` / `GetAllTournaments` | Persist and load active tournaments with prizes, teams, and rounds |
| `UpdateMatchup` | Update matchup winners and entry scores/competing teams |
| `CompleteTournament` | Mark a tournament as completed (inactive in SQL, removed from active CSV) |

`GlobalConfig.InitializeConnections(DatabaseType)` instantiates either `SqlConnector` or `TextConnector` once at startup in `UIForm/Program.cs`.

---

## Bracket Generation & Progression (`TournamentLogic`)

1. **Bracket Creation (`CreateRounds`)**
   - Randomizes `EnteredTeams`.
   - Computes `rounds = ceil(log2(teamCount))` and `byes = 2^rounds - teamCount`.
   - Builds Round 1: bye matchups contain a single `MatchupEntryModel`; regular matchups contain two.
   - Builds Rounds `2..N`: pairs matchups from the previous round as `ParentMatchup` references on new `MatchupEntryModel` entries.
2. **Scoring & Advancement (`UpdateTournamentResults`)**
   - Finds all matchups with `Winner == null` that are either a bye (`Entries.Count == 1`) or have a non-zero score.
   - Marks winners using the `greaterWins` setting (`"1"` = higher wins, `"0"` = lower wins; ties throw an exception).
   - Advances each winner into any subsequent matchup entry whose `ParentMatchup.Id` matches the scored matchup, and persists via `UpdateMatchup`.
   - When all rounds have winners (`endingRound > model.Rounds.Count`), calls `CompleteTournament`, which updates storage and fires `TournamentModel.OnTournamentComplete`.
3. **Prize Payouts (`CalculatePrizePayout` & `BuildTournamentCompletionSummary`)**
   - Total income is `EnteredTeams.Count * EntryFee`.
   - Fixed prizes pay `PrizeAmount`; percentage prizes pay `totalIncome * (PrizePercentage / 100)`.
   - Summarizes 1st place (final matchup winner) and 2nd place (other entry in the final matchup).

---

## UI Form Navigation (`UIForm`)

- `TournamentDashboard` (startup form)
  - **Create Tournament** → opens `TournamentCreator` (refreshes dashboard list on close).
    - **Create New Team** → opens `TeamCreator` (`ITeamRequester` callback).
    - **Create Prize** → opens `PrizeCreator` (`IPrizeRequester` callback).
    - Submitting creates the tournament, auto-advances Round 1 byes, opens `TournamentViewer`, and closes `TournamentCreator`.
  - **Load Tournament** → opens `TournamentViewer` for the selected tournament.
- `TournamentViewer` displays rounds, filters unplayed matchups, validates and submits scores, and shows the completion summary modal when `OnTournamentComplete` fires.
