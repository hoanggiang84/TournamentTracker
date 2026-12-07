using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TrackerLibrary.Models;

namespace TrackerLibrary
{
    public static class TournamentLogic
    {
        // Order our list randomly of teams
        // Check if it is big enough - if not, add in byes
        // Create our first round of matchups 
        // Create every round after that
        public static void CreateRounds(TournamentModel model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            if (model.EnteredTeams == null || model.EnteredTeams.Count < 2)
            {
                throw new ArgumentException("At least 2 teams are required to create tournament rounds.", nameof(model));
            }

            List<TeamModel> randomizedTeams = RandomizeTeamOrder(model.EnteredTeams);
            int rounds = FindNumberOfRounds(randomizedTeams.Count);
            int byes = NumberOfByes(rounds, randomizedTeams.Count);
            model.Rounds.Add(CreateFirstRound(byes, randomizedTeams));
            CreateOtherRounds(model, rounds);
        }

        private static void CreateOtherRounds(TournamentModel model, int rounds)
        {
            List<MatchupModel> previousRound = model.Rounds[0];
            List<MatchupModel> currRound = new List<MatchupModel>();
            MatchupModel currMatchup = new MatchupModel();
            for (int r = 2; r <= rounds; r++)
            {
                foreach (var match in previousRound)
                {
                    currMatchup.Entries.Add(new MatchupEntryModel { ParentMatchup = match });
                    if (currMatchup.Entries.Count > 1)
                    {
                        currMatchup.MatchupRound = r;
                        currRound.Add(currMatchup);
                        currMatchup = new MatchupModel();
                    }
                }
                model.Rounds.Add(currRound);
                previousRound = currRound;

                currRound = new List<MatchupModel>();
            }
        }

        private static List<MatchupModel> CreateFirstRound(int byes, List<TeamModel> teams)
        {
            List<MatchupModel> matchups = new List<MatchupModel>();
            MatchupModel curr = new MatchupModel();
            foreach (var team in teams)
            {
                curr.Entries.Add(new MatchupEntryModel { TeamCompeting = team });
                if(byes > 0 || curr.Entries.Count > 1)
                {
                    curr.MatchupRound = 1;
                    matchups.Add(curr);
                    curr = new MatchupModel();

                    if (byes > 0)
                    {
                        byes--;
                    }
                }
            }
            return matchups;
        }

        private static int NumberOfByes(int rounds, int numberOfTeams)
        {
            int totalTeams = 1;
            for (int i = 1; i <= rounds; i++)
            {
                totalTeams *= 2;
            }

            return totalTeams - numberOfTeams;
        }
        private static int FindNumberOfRounds(int teamCount)
        {
            int output = 1;
            int val = 2;
            while (val <teamCount)
            {
                val *= 2;
                output++;
            }

            return output;
        }

        private static List<TeamModel> RandomizeTeamOrder(List<TeamModel> teams)
        {
            return teams.OrderBy(t => Guid.NewGuid()).ToList();
        }

        public static void UpdateTournamentResults(TournamentModel model)
        {
            int startingRound = model.CheckCurrentRound();
            List<MatchupModel> toScore = new List<MatchupModel>();

            foreach (List<MatchupModel> round in model.Rounds)
            {
                foreach (MatchupModel rm in round)
                {
                    if (rm.Winner != null)
                    {
                        continue;
                    }

                    bool isByeMatchup = rm.Entries.Count == 1 && rm.Entries[0].TeamCompeting != null;
                    bool isReadyScoredMatchup = rm.Entries.Count == 2
                        && rm.Entries.All(x => x.TeamCompeting != null)
                        && rm.Entries.Any(x => x.Score != 0);

                    if (isByeMatchup || isReadyScoredMatchup)
                    {
                        toScore.Add(rm);
                    }
                }
            }

            MarkWinnersInMatchups(toScore);

            AdvanceWinners(toScore, model);

            toScore.ForEach(x => GlobalConfig.Connection.UpdateMatchup(x));

            int endingRound = model.CheckCurrentRound();

            if (endingRound > startingRound && endingRound > model.Rounds.Count)
            {
                CompleteTournament(model);
            }
        }

        public static int CheckCurrentRound(this TournamentModel model)
        {
            int output = 1;

            foreach (List<MatchupModel> round in model.Rounds)
            {
                if (round.All(x => x.Winner != null))
                {
                    output += 1;
                }
                else
                {
                    return output;
                }
            }

            return output;
        }

        private static void MarkWinnersInMatchups(List<MatchupModel> models)
        {
            string greaterWins = GlobalConfig.AppKeyLookup("greaterWins");

            foreach (MatchupModel m in models)
            {
                if (m.Entries.Count == 0)
                {
                    continue;
                }

                // Checks for bye week entry
                if (m.Entries.Count == 1)
                {
                    m.Winner = m.Entries[0].TeamCompeting;
                    m.WinnerId = m.Winner?.Id ?? 0;
                    continue;
                }

                if (m.Entries.Count < 2)
                {
                    continue;
                }

                if (greaterWins == "0")
                {
                    // 0 means false, or low score wins
                    if (m.Entries[0].Score < m.Entries[1].Score)
                    {
                        m.Winner = m.Entries[0].TeamCompeting;
                    }
                    else if (m.Entries[1].Score < m.Entries[0].Score)
                    {
                        m.Winner = m.Entries[1].TeamCompeting;
                    }
                    else
                    {
                        throw new Exception("We do not allow ties in this application.");
                    }
                }
                else
                {
                    // 1 (default) means true, or high score wins
                    if (m.Entries[0].Score > m.Entries[1].Score)
                    {
                        m.Winner = m.Entries[0].TeamCompeting;
                    }
                    else if (m.Entries[1].Score > m.Entries[0].Score)
                    {
                        m.Winner = m.Entries[1].TeamCompeting;
                    }
                    else
                    {
                        throw new Exception("We do not allow ties in this application.");
                    }
                }

                m.WinnerId = m.Winner?.Id ?? 0;
            }
        }

        private static void AdvanceWinners(List<MatchupModel> models, TournamentModel tournament)
        {
            foreach (MatchupModel m in models)
            {
                foreach (List<MatchupModel> round in tournament.Rounds)
                {
                    foreach (MatchupModel rm in round)
                    {
                        foreach (MatchupEntryModel me in rm.Entries)
                        {
                            if (me.ParentMatchup != null && me.ParentMatchup.Id == m.Id)
                            {
                                me.TeamCompeting = m.Winner;
                                me.TeamCompetingId = m.Winner?.Id ?? 0;
                                GlobalConfig.Connection.UpdateMatchup(rm);
                            }
                        }
                    }
                }
            }
        }

        private static void CompleteTournament(TournamentModel model)
        {
            GlobalConfig.Connection.CompleteTournament(model);
            model.CompleteTournament();
        }

        public static decimal CalculatePrizePayout(this PrizeModel prize, decimal totalIncome)
        {
            if (prize.PrizeAmount > 0)
            {
                return prize.PrizeAmount;
            }

            return decimal.Multiply(totalIncome, Convert.ToDecimal(prize.PrizePercentage / 100));
        }

        public static string BuildTournamentCompletionSummary(TournamentModel model)
        {
            if (model.Rounds.Count == 0 || model.Rounds.Last().Count == 0)
            {
                return $"Tournament Complete: {model.TournamentName}";
            }

            MatchupModel lastMatchup = model.Rounds.Last().First();
            TeamModel winners = lastMatchup.Winner;
            TeamModel runnerUp = lastMatchup.Entries
                .FirstOrDefault(x => x.TeamCompeting != null && (winners == null || x.TeamCompeting.Id != winners.Id))
                ?.TeamCompeting;

            decimal totalIncome = model.EnteredTeams.Count * model.EntryFee;

            PrizeModel firstPlacePrize = model.Prizes.FirstOrDefault(x => x.PlaceNumber == 1);
            PrizeModel secondPlacePrize = model.Prizes.FirstOrDefault(x => x.PlaceNumber == 2);

            decimal winnerPrize = firstPlacePrize != null ? firstPlacePrize.CalculatePrizePayout(totalIncome) : 0;
            decimal runnerUpPrize = secondPlacePrize != null ? secondPlacePrize.CalculatePrizePayout(totalIncome) : 0;

            StringBuilder summary = new StringBuilder();
            summary.AppendLine($"Tournament Complete: {model.TournamentName}");
            summary.AppendLine();

            if (winners != null)
            {
                summary.AppendLine($"1st Place: {winners.TeamName}" + (winnerPrize > 0 ? $" - Prize: {winnerPrize:C}" : string.Empty));
            }

            if (runnerUp != null)
            {
                summary.AppendLine($"2nd Place: {runnerUp.TeamName}" + (runnerUpPrize > 0 ? $" - Prize: {runnerUpPrize:C}" : string.Empty));
            }

            return summary.ToString().TrimEnd();
        }
    }
}
