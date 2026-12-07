using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Linq;
using TrackerLibrary.Models;

namespace TrackerLibrary.DataAccess.TextHelpers
{
    public static class TextConnectorProcessor
    {
        private static readonly char[] ForbiddenCsvChars = new[] { ',', '|', '^', '\r', '\n' };

        public static string FullFilePath(this string fileName)
        {
            string basePath = ConfigurationManager.AppSettings["filePath"];
            if (string.IsNullOrWhiteSpace(basePath))
            {
                basePath = "Data";
            }

            if (!Path.IsPathRooted(basePath))
            {
                basePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, basePath);
            }

            return Path.Combine(basePath, fileName);
        }

        private static void WriteAllLinesSafe(string fileName, IEnumerable<string> lines)
        {
            string fullPath = fileName.FullFilePath();
            string directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllLines(fullPath, lines);
        }

        private static string ValidateCsvField(string value, string fieldName)
        {
            if (value == null)
            {
                return string.Empty;
            }

            if (value.IndexOfAny(ForbiddenCsvChars) >= 0)
            {
                throw new ArgumentException($"{fieldName} cannot contain commas (,), pipes (|), carets (^), or line breaks when using text file storage.");
            }

            return value;
        }

        public static List<string> LoadFile(this string file)
        {
            if (!File.Exists(file))
            {
                return new List<string>();
            }

            return File.ReadAllLines(file)
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .ToList();
        }

        public static List<PrizeModel> ConvertToPrizeModels(this List<string> lines)
        {
            List<PrizeModel> prizes = new List<PrizeModel>();
            foreach (var line in lines)
            {
                string[] cols = line.Split(',');
                if (cols.Length < 5)
                {
                    continue;
                }

                PrizeModel p = new PrizeModel();
                p.Id = int.Parse(cols[0], CultureInfo.InvariantCulture);
                p.PlaceNumber = int.Parse(cols[1], CultureInfo.InvariantCulture);
                p.PlaceName = cols[2];
                p.PrizeAmount = decimal.Parse(cols[3], CultureInfo.InvariantCulture);
                p.PrizePercentage = double.Parse(cols[4], CultureInfo.InvariantCulture);

                prizes.Add(p);
            }

            return prizes;
        }

        public static void SaveToPrizeFile(this List<PrizeModel> prizes, string fileName)
        {
            List<string> lines = new List<string>();
            foreach (var p in prizes)
            {
                string placeName = ValidateCsvField(p.PlaceName, "Place Name");
                lines.Add(string.Format(
                    CultureInfo.InvariantCulture,
                    "{0},{1},{2},{3},{4}",
                    p.Id,
                    p.PlaceNumber,
                    placeName,
                    p.PrizeAmount,
                    p.PrizePercentage));
            }
            WriteAllLinesSafe(fileName, lines);
        }

        public static List<PersonModel> ConvertToPersonModels(this List<string> lines)
        {
            List<PersonModel> personModels = new List<PersonModel>();
            foreach (var line in lines)
            {
                string[] cols = line.Split(',');
                if (cols.Length < 5)
                {
                    continue;
                }

                PersonModel p = new PersonModel();
                p.Id = int.Parse(cols[0], CultureInfo.InvariantCulture);
                p.FirstName = cols[1];
                p.LastName = cols[2];
                p.EmailAddress = cols[3];
                p.CellphoneNumber = cols[4];

                personModels.Add(p);
            }

            return personModels;
        }

        public static void SaveToPersonFile(this List<PersonModel> personModels, string fileName)
        {
            List<string> lines = new List<string>();
            foreach (var p in personModels)
            {
                string firstName = ValidateCsvField(p.FirstName, "First Name");
                string lastName = ValidateCsvField(p.LastName, "Last Name");
                string email = ValidateCsvField(p.EmailAddress, "Email Address");
                string phone = ValidateCsvField(p.CellphoneNumber, "Phone Number");
                lines.Add(string.Format(
                    CultureInfo.InvariantCulture,
                    "{0},{1},{2},{3},{4}",
                    p.Id,
                    firstName,
                    lastName,
                    email,
                    phone));
            }
            WriteAllLinesSafe(fileName, lines);
        }

        public static List<TeamModel> ConvertToTeamModels(this List<string> lines, string peopleFileName)
        {
            // id, team name, list of ids separated by pipe
            // E.g: 2, Tim's team, 1|2|4
            List<TeamModel> teams = new List<TeamModel>();
            Dictionary<int, PersonModel> peopleById = peopleFileName
                .FullFilePath()
                .LoadFile()
                .ConvertToPersonModels()
                .GroupBy(p => p.Id)
                .ToDictionary(g => g.Key, g => g.First());

            foreach (var line in lines)
            {
                string[] cols = line.Split(',');
                if (cols.Length < 3)
                {
                    continue;
                }

                TeamModel tm = new TeamModel();
                tm.Id = int.Parse(cols[0], CultureInfo.InvariantCulture);
                tm.TeamName = cols[1];

                if (!string.IsNullOrWhiteSpace(cols[2]))
                {
                    string[] personIds = cols[2].Split('|');
                    foreach (string id in personIds)
                    {
                        if (int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out int personId)
                            && peopleById.TryGetValue(personId, out PersonModel person))
                        {
                            tm.TeamMembers.Add(person);
                        }
                    }
                }

                teams.Add(tm);
            }

            return teams;
        }

        public static void SaveToTeamFile(this List<TeamModel> teams, string fileName)
        {
            List<string> lines = new List<string>();
            foreach (var tm in teams)
            {
                string teamName = ValidateCsvField(tm.TeamName, "Team Name");
                string line = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0},{1},{2}",
                    tm.Id,
                    teamName,
                    ConvertPeopleListToIdString(tm.TeamMembers));
                lines.Add(line);
            }
            WriteAllLinesSafe(fileName, lines);
        }

        private static string ConvertPeopleListToIdString(List<PersonModel> people)
        {
            return string.Join("|", people.Select(p => p.Id));
        }

        public static List<TournamentModel> ConvertToTournamentModels(
            this List<string> lines,
            string teamFileName,
            string peopleFileName,
            string prizeFileName,
            string matchupFileName)
        {
            // id,TournamentName,EntryFee,(id|id|id - Entered teams),(id|id|id - Prizes),(Rounds - id^id^id|id^id^id|id^id^id)
            List<TournamentModel> tournaments = new List<TournamentModel>();
            Dictionary<int, TeamModel> teamsById = teamFileName
                .FullFilePath()
                .LoadFile()
                .ConvertToTeamModels(peopleFileName)
                .GroupBy(t => t.Id)
                .ToDictionary(g => g.Key, g => g.First());

            Dictionary<int, PrizeModel> prizesById = prizeFileName
                .FullFilePath()
                .LoadFile()
                .ConvertToPrizeModels()
                .GroupBy(p => p.Id)
                .ToDictionary(g => g.Key, g => g.First());

            Dictionary<int, MatchupModel> matchupsById = matchupFileName
                .FullFilePath()
                .LoadFile()
                .ConvertToMatchupModels(teamsById)
                .GroupBy(m => m.Id)
                .ToDictionary(g => g.Key, g => g.First());

            foreach (var line in lines)
            {
                string[] cols = line.Split(',');
                if (cols.Length < 6)
                {
                    continue;
                }

                TournamentModel tm = new TournamentModel();
                tm.Id = int.Parse(cols[0], CultureInfo.InvariantCulture);
                tm.TournamentName = cols[1];
                tm.EntryFee = decimal.Parse(cols[2], CultureInfo.InvariantCulture);

                // Entered teams
                if (!string.IsNullOrWhiteSpace(cols[3]))
                {
                    string[] teamIds = cols[3].Split('|');
                    foreach (string id in teamIds)
                    {
                        if (int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out int teamId)
                            && teamsById.TryGetValue(teamId, out TeamModel team))
                        {
                            tm.EnteredTeams.Add(team);
                        }
                    }
                }

                // Prizes
                if (!string.IsNullOrWhiteSpace(cols[4]))
                {
                    string[] prizeIds = cols[4].Split('|');
                    foreach (string id in prizeIds)
                    {
                        if (int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out int prizeId)
                            && prizesById.TryGetValue(prizeId, out PrizeModel prize))
                        {
                            tm.Prizes.Add(prize);
                        }
                    }
                }

                // Capture Rounds information
                if (!string.IsNullOrWhiteSpace(cols[5]))
                {
                    string[] rounds = cols[5].Split('|');

                    foreach (var round in rounds)
                    {
                        string[] matchupText = round.Split('^');
                        List<MatchupModel> ms = new List<MatchupModel>();
                        foreach (var matchupIdText in matchupText)
                        {
                            if (int.TryParse(matchupIdText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int matchupId)
                                && matchupsById.TryGetValue(matchupId, out MatchupModel matchup))
                            {
                                ms.Add(matchup);
                            }
                        }

                        if (ms.Count > 0)
                        {
                            tm.Rounds.Add(ms);
                        }
                    }
                }

                tournaments.Add(tm);
            }

            return tournaments;
        }

        public static void SaveRoundsToFile(this TournamentModel model, string matchupFile, string matchupEntryFile)
        {
            foreach (List<MatchupModel> round in model.Rounds)
            {
                foreach (MatchupModel matchup in round)
                {
                    matchup.SaveToMatchupFile(matchupFile, matchupEntryFile);
                }
            }
        }

        public static void DeleteMatchupsForTournament(this TournamentModel tournament, string matchupFile, string matchupEntryFile)
        {
            HashSet<int> matchupIdsToRemove = new HashSet<int>(
                tournament.Rounds.SelectMany(r => r).Select(m => m.Id));

            HashSet<int> entryIdsToRemove = new HashSet<int>(
                tournament.Rounds.SelectMany(r => r).SelectMany(m => m.Entries).Select(e => e.Id));

            if (matchupIdsToRemove.Count > 0)
            {
                List<string> remainingMatchups = matchupFile.FullFilePath().LoadFile()
                    .Where(line =>
                    {
                        string[] cols = line.Split(',');
                        return cols.Length == 0
                            || !int.TryParse(cols[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int id)
                            || !matchupIdsToRemove.Contains(id);
                    })
                    .ToList();
                WriteAllLinesSafe(matchupFile, remainingMatchups);
            }

            if (entryIdsToRemove.Count > 0)
            {
                List<string> remainingEntries = matchupEntryFile.FullFilePath().LoadFile()
                    .Where(line =>
                    {
                        string[] cols = line.Split(',');
                        return cols.Length == 0
                            || !int.TryParse(cols[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int id)
                            || !entryIdsToRemove.Contains(id);
                    })
                    .ToList();
                WriteAllLinesSafe(matchupEntryFile, remainingEntries);
            }
        }

        private static Dictionary<int, TeamModel> LoadTeamsById()
        {
            return GlobalConfig.TeamFile
                .FullFilePath()
                .LoadFile()
                .ConvertToTeamModels(GlobalConfig.PeopleFile)
                .GroupBy(t => t.Id)
                .ToDictionary(g => g.Key, g => g.First());
        }

        private static List<MatchupEntryModel> ParseMatchupEntryLines(List<string> lines, Dictionary<int, TeamModel> teamsById)
        {
            List<MatchupEntryModel> output = new List<MatchupEntryModel>();
            foreach (var line in lines)
            {
                string[] cols = line.Split(',');
                if (cols.Length < 4)
                {
                    continue;
                }

                MatchupEntryModel entry = new MatchupEntryModel();
                entry.Id = int.Parse(cols[0], CultureInfo.InvariantCulture);

                if (int.TryParse(cols[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int teamId))
                {
                    entry.TeamCompetingId = teamId;
                    teamsById.TryGetValue(teamId, out TeamModel team);
                    entry.TeamCompeting = team;
                }

                entry.Score = double.Parse(cols[2], CultureInfo.InvariantCulture);

                if (int.TryParse(cols[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int parentMatchupId))
                {
                    entry.ParentMatchupId = parentMatchupId;
                }

                output.Add(entry);
            }

            return output;
        }

        public static List<MatchupEntryModel> ConvertToMatchupEntryModels(this List<string> lines)
        {
            Dictionary<int, TeamModel> teamsById = LoadTeamsById();
            List<MatchupEntryModel> entries = ParseMatchupEntryLines(lines, teamsById);

            if (entries.Any(e => e.ParentMatchupId > 0))
            {
                Dictionary<int, MatchupModel> matchupsById = GlobalConfig.MatchupFile
                    .FullFilePath()
                    .LoadFile()
                    .ConvertToMatchupModels(teamsById)
                    .GroupBy(m => m.Id)
                    .ToDictionary(g => g.Key, g => g.First());

                foreach (MatchupEntryModel entry in entries)
                {
                    if (entry.ParentMatchupId > 0 && matchupsById.TryGetValue(entry.ParentMatchupId, out MatchupModel parent))
                    {
                        entry.ParentMatchup = parent;
                    }
                }
            }

            return entries;
        }

        public static List<MatchupModel> ConvertToMatchupModels(this List<string> lines)
        {
            Dictionary<int, TeamModel> teamsById = LoadTeamsById();
            return lines.ConvertToMatchupModels(teamsById);
        }

        private static List<MatchupModel> ConvertToMatchupModels(this List<string> lines, Dictionary<int, TeamModel> teamsById)
        {
            // id, entries, winner, matchupRound
            List<string> allEntryLines = GlobalConfig.MatchupEntryFile.FullFilePath().LoadFile();
            Dictionary<int, MatchupEntryModel> entriesById = ParseMatchupEntryLines(allEntryLines, teamsById)
                .GroupBy(e => e.Id)
                .ToDictionary(g => g.Key, g => g.First());

            List<MatchupModel> output = new List<MatchupModel>();
            Dictionary<int, MatchupModel> matchupsById = new Dictionary<int, MatchupModel>();

            foreach (string line in lines)
            {
                string[] cols = line.Split(',');
                if (cols.Length < 4)
                {
                    continue;
                }

                MatchupModel matchup = new MatchupModel();
                matchup.Id = int.Parse(cols[0], CultureInfo.InvariantCulture);

                if (!string.IsNullOrWhiteSpace(cols[1]))
                {
                    string[] entryIds = cols[1].Split('|');
                    foreach (string entryIdText in entryIds)
                    {
                        if (int.TryParse(entryIdText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int entryId)
                            && entriesById.TryGetValue(entryId, out MatchupEntryModel entry))
                        {
                            matchup.Entries.Add(entry);
                        }
                    }
                }

                if (int.TryParse(cols[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int winnerId))
                {
                    matchup.WinnerId = winnerId;
                    teamsById.TryGetValue(winnerId, out TeamModel winner);
                    matchup.Winner = winner;
                }

                matchup.MatchupRound = int.Parse(cols[3], CultureInfo.InvariantCulture);

                output.Add(matchup);
                matchupsById[matchup.Id] = matchup;
            }

            // Link ParentMatchup references in a single non-recursive pass
            foreach (MatchupEntryModel entry in entriesById.Values)
            {
                if (entry.ParentMatchupId > 0 && matchupsById.TryGetValue(entry.ParentMatchupId, out MatchupModel parent))
                {
                    entry.ParentMatchup = parent;
                }
            }

            return output;
        }

        private static string FormatMatchupEntryLine(MatchupEntryModel e)
        {
            string parent = e.ParentMatchup != null
                ? e.ParentMatchup.Id.ToString(CultureInfo.InvariantCulture)
                : (e.ParentMatchupId > 0 ? e.ParentMatchupId.ToString(CultureInfo.InvariantCulture) : string.Empty);

            string teamCompeting = e.TeamCompeting != null
                ? e.TeamCompeting.Id.ToString(CultureInfo.InvariantCulture)
                : (e.TeamCompetingId > 0 ? e.TeamCompetingId.ToString(CultureInfo.InvariantCulture) : string.Empty);

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0},{1},{2},{3}",
                e.Id,
                teamCompeting,
                e.Score,
                parent);
        }

        private static string FormatMatchupLine(MatchupModel m)
        {
            string winner = m.Winner != null
                ? m.Winner.Id.ToString(CultureInfo.InvariantCulture)
                : (m.WinnerId > 0 ? m.WinnerId.ToString(CultureInfo.InvariantCulture) : string.Empty);

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0},{1},{2},{3}",
                m.Id,
                ConvertMatchupEntryListToIdString(m.Entries),
                winner,
                m.MatchupRound);
        }

        public static void SaveToMatchupEntryFile(this MatchupEntryModel entry, string fileName)
        {
            List<MatchupEntryModel> matchupEntries = fileName.FullFilePath().LoadFile().ConvertToMatchupEntryModels();
            int currentId = 1;
            if (matchupEntries.Count > 0)
            {
                currentId = matchupEntries.OrderByDescending(m => m.Id).First().Id + 1;
            }

            entry.Id = currentId;
            if (entry.ParentMatchup != null)
            {
                entry.ParentMatchupId = entry.ParentMatchup.Id;
            }
            if (entry.TeamCompeting != null)
            {
                entry.TeamCompetingId = entry.TeamCompeting.Id;
            }

            matchupEntries.Add(entry);

            List<string> lines = matchupEntries.Select(FormatMatchupEntryLine).ToList();
            WriteAllLinesSafe(fileName, lines);
        }

        public static void SaveToMatchupFile(this MatchupModel matchup, string matchupFileName, string matchupEntryFile)
        {
            List<MatchupModel> matchups = matchupFileName.FullFilePath().LoadFile().ConvertToMatchupModels();

            int currentId = 1;
            if (matchups.Count > 0)
            {
                currentId = matchups.OrderByDescending(m => m.Id).First().Id + 1;
            }

            matchup.Id = currentId;
            matchups.Add(matchup);

            foreach (MatchupEntryModel entryModel in matchup.Entries)
            {
                entryModel.SaveToMatchupEntryFile(matchupEntryFile);
            }

            List<string> lines = matchups.Select(FormatMatchupLine).ToList();
            WriteAllLinesSafe(matchupFileName, lines);
        }

        public static void UpdateMatchupToFile(this MatchupModel matchup)
        {
            List<MatchupModel> matchups = GlobalConfig.MatchupFile.FullFilePath().LoadFile().ConvertToMatchupModels();

            MatchupModel oldMatchup = matchups.FirstOrDefault(m => m.Id == matchup.Id);
            if (oldMatchup != null)
            {
                matchups.Remove(oldMatchup);
            }

            matchups.Add(matchup);

            foreach (MatchupEntryModel entry in matchup.Entries)
            {
                entry.UpdateEntryToFile();
            }

            List<string> lines = matchups.OrderBy(m => m.Id).Select(FormatMatchupLine).ToList();
            WriteAllLinesSafe(GlobalConfig.MatchupFile, lines);
        }

        public static void UpdateEntryToFile(this MatchupEntryModel entry)
        {
            List<MatchupEntryModel> entries = GlobalConfig.MatchupEntryFile.FullFilePath().LoadFile().ConvertToMatchupEntryModels();

            MatchupEntryModel oldEntry = entries.FirstOrDefault(e => e.Id == entry.Id);
            if (oldEntry != null)
            {
                entries.Remove(oldEntry);
            }

            entries.Add(entry);

            List<string> lines = entries.OrderBy(e => e.Id).Select(FormatMatchupEntryLine).ToList();
            WriteAllLinesSafe(GlobalConfig.MatchupEntryFile, lines);
        }

        public static void SaveToTournamentFile(this List<TournamentModel> tournaments, string fileName)
        {
            List<string> lines = new List<string>();
            // id,TournamentName,EntryFee,(id|id|id - Entered teams),(id|id|id - Prizes),(Rounds - id^id^id|id^id^id|id^id^id)
            foreach (var tm in tournaments)
            {
                string tournamentName = ValidateCsvField(tm.TournamentName, "Tournament Name");
                lines.Add(string.Format(
                    CultureInfo.InvariantCulture,
                    "{0},{1},{2},{3},{4},{5}",
                    tm.Id,
                    tournamentName,
                    tm.EntryFee,
                    ConvertTeamListToIdString(tm.EnteredTeams),
                    ConvertPrizeListToIdString(tm.Prizes),
                    ConvertRoundsToIdString(tm.Rounds)));
            }
            WriteAllLinesSafe(fileName, lines);
        }

        private static string ConvertRoundsToIdString(List<List<MatchupModel>> rounds)
        {
            // Rounds - id^id^id|id^id^id|id^id^id
            return string.Join("|", rounds.Select(ConvertMatchupsToIdString));
        }

        private static string ConvertMatchupsToIdString(List<MatchupModel> matchups)
        {
            // Matchups - id^id^id
            return string.Join("^", matchups.Select(m => m.Id));
        }

        private static string ConvertTeamListToIdString(List<TeamModel> teams)
        {
            return string.Join("|", teams.Select(t => t.Id));
        }

        private static string ConvertPrizeListToIdString(List<PrizeModel> prizes)
        {
            return string.Join("|", prizes.Select(p => p.Id));
        }

        private static string ConvertMatchupEntryListToIdString(List<MatchupEntryModel> entries)
        {
            return string.Join("|", entries.Select(p => p.Id));
        }
    }
}
