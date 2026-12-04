# User Guide

## 1. Dashboard

When you launch **TournamentTracker**, the **Tournament Dashboard** opens:
- **Load Existing Tournament**: Pick an active tournament from the dropdown and click **Load Tournament** to open it in the viewer.
- **Create Tournament**: Click **Create Tournament** to set up a new tournament.

---

## 2. Creating a Tournament

In the **Tournament Creator** window:

1. **Basic Info**: Enter a **Tournament Name** and **Entry Fee** (`0` or greater).
2. **Add Teams** (minimum 2 required):
   - Select an existing team from **Select Team** and click **Add Team**, or
   - Click **Create New Team** to open the **Team Creator**:
     - Enter a **Team Name**.
     - Add existing players or create new players (First Name, Last Name, Email, Phone).
     - Click **Create Team** to save and add the team directly to the tournament.
   - To remove a team from the tournament, select it in the team list and click **Remove Selected**.
3. **Add Prizes** *(optional)*:
   - Click **Create Prize** to open the **Prize Creator**:
     - Enter a **Place Number** (e.g., `1` for 1st place, `2` for 2nd place) and **Place Name** (e.g., `Champion`).
     - Choose either **Prize Amount** (fixed dollar value) or **Prize Percentage** (`0`–`100`% of total entry fees collected).
     - Click **Create Prize** to attach it to the tournament.
4. Click **Create Tournament**:
   - Teams are shuffled randomly into a single-elimination bracket.
   - Any first-round byes are automatically advanced into Round 2.
   - The **Tournament Viewer** opens immediately.

---

## 3. Viewing & Scoring Matchups

In the **Tournament Viewer** window:

1. **Select Round**: Use the **Round** dropdown to switch between rounds.
2. **Filter Matchups**: Check **Unplayed Only** to hide matchups that already have a winner.
3. **Select a Matchup**: Click a matchup in the list to view the competing teams and scores on the right.
   - `<bye>` indicates a first-round bye (already advanced automatically).
   - `Not Yet Set` indicates a later-round slot waiting for a winner from the previous round.
4. **Record Scores**:
   - Enter numeric scores for both teams (ties and `0`–`0` are not allowed).
   - Click **Score**.
   - The winner is determined based on the `greaterWins` setting in `UIForm/App.config` (`"1"` = higher score wins, `"0"` = lower score wins) and automatically placed into the next round's matchup.

---

## 4. Tournament Completion

When the final round's matchup is scored:
- The tournament is marked complete (deactivated in SQL Server / removed from active CSV tournaments).
- A **Tournament Complete** dialog displays the **1st Place** winner, **2nd Place** runner-up, and calculated prize payouts.
- Closing the dialog returns you to the **Tournament Dashboard**.
