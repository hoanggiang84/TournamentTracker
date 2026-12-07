using Dapper;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TrackerLibrary.Models;

namespace TrackerLibrary.DataAccess
{
    public class SqlConnector : IDataConnection
    {
        private const string db = "Tournaments";
        public PersonModel CreatePerson(PersonModel model)
        {
            using (IDbConnection connection = new System.Data.SqlClient.SqlConnection(GlobalConfig.ConnectionString(db)))
            {
                var p = new DynamicParameters();
                p.Add("@FirstName", model.FirstName);
                p.Add("@LastName", model.LastName);
                p.Add("@EmailAddress", model.EmailAddress);
                p.Add("@CellphoneNumber", model.CellphoneNumber);
                p.Add("@id", 0, dbType: DbType.Int32, direction: ParameterDirection.Output);
                connection.Execute("dbo.spPeople_Insert", p, commandType: CommandType.StoredProcedure);

                model.Id = p.Get<int>("@id");

            }
            return model;
        }

        /// <summary>
        /// Save a new prize to database
        /// </summary>
        /// <param name="model">Prize information</param>
        /// <returns>The prize information, including the unique identifier</returns>
        public PrizeModel CreatePrize(PrizeModel model)
        {
            // Save prize information to the database
            using (IDbConnection connection = new System.Data.SqlClient.SqlConnection(GlobalConfig.ConnectionString(db)))
            {
                var p = new DynamicParameters();
                p.Add("@PlaceNumber", model.PlaceNumber);
                p.Add("@PlaceName", model.PlaceName);
                p.Add("@PrizeAmount", model.PrizeAmount);
                p.Add("@PrizePercentage", model.PrizePercentage);
                p.Add("@id", 0, dbType: DbType.Int32, direction: ParameterDirection.Output);
                connection.Execute("dbo.spPrizes_Insert", p, commandType: CommandType.StoredProcedure);

                model.Id = p.Get<int>("@id");

            }
            return model;
        }

        public TeamModel CreateTeam(TeamModel model)
        {
            // Save team information to the database
            using (IDbConnection connection = new System.Data.SqlClient.SqlConnection(GlobalConfig.ConnectionString(db)))
            {
                connection.Open();
                using (IDbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var p = new DynamicParameters();
                        p.Add("@TeamName", model.TeamName);
                        p.Add("@id", 0, dbType: DbType.Int32, direction: ParameterDirection.Output);

                        connection.Execute("dbo.spTeams_Insert", p, transaction: transaction, commandType: CommandType.StoredProcedure);

                        model.Id = p.Get<int>("@id");

                        foreach (var m in model.TeamMembers)
                        {
                            p = new DynamicParameters();
                            p.Add("@TeamId", model.Id);
                            p.Add("@PersonId", m.Id);
                            p.Add("@id", 0, dbType: DbType.Int32, direction: ParameterDirection.Output);

                            connection.Execute("dbo.spTeamMembers_Insert", p, transaction: transaction, commandType: CommandType.StoredProcedure);
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
            return model;
        }

        public TournamentModel CreateTournament(TournamentModel model)
        {
            using (IDbConnection connection = new System.Data.SqlClient.SqlConnection(GlobalConfig.ConnectionString(db)))
            {
                connection.Open();
                using (IDbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        saveTournament(model, connection, transaction);

                        saveTournamentPrizes(model, connection, transaction);

                        saveTournamentEntries(model, connection, transaction);

                        saveTournamentRounds(model, connection, transaction);

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
            return model;
        }

        private void saveTournamentRounds(TournamentModel model, IDbConnection connection, IDbTransaction transaction)
        {
            foreach (List<MatchupModel> round in model.Rounds)
            {
                foreach (MatchupModel matchup in round)
                {
                    var p = new DynamicParameters();
                    p.Add("@TournamentId", model.Id);
                    p.Add("@MatchupRound", matchup.MatchupRound);
                    p.Add("@id", 0, dbType: DbType.Int32, direction: ParameterDirection.Output);

                    connection.Execute("dbo.spMatchups_Insert", p, transaction: transaction, commandType: CommandType.StoredProcedure);

                    matchup.Id = p.Get<int>("@id");

                    foreach (var entry in matchup.Entries)
                    {
                        p = new DynamicParameters();
                        p.Add("@MatchupId", matchup.Id);
                        if (entry.ParentMatchup == null)
                        {
                            p.Add("@ParentMatchupId", null);
                        }
                        else
                        {
                            entry.ParentMatchupId = entry.ParentMatchup.Id;
                            p.Add("@ParentMatchupId", entry.ParentMatchup.Id);
                        }

                        if (entry.TeamCompeting == null)
                        {
                            p.Add("@TeamCompetingId", null);
                        }
                        else
                        {
                            entry.TeamCompetingId = entry.TeamCompeting.Id;
                            p.Add("@TeamCompetingId", entry.TeamCompeting.Id);
                        }
                        p.Add("@id", 0, dbType: DbType.Int32, direction: ParameterDirection.Output);

                        connection.Execute("dbo.spMatchupEntries_Insert", p, transaction: transaction, commandType: CommandType.StoredProcedure);

                        entry.Id = p.Get<int>("@id");
                    }
                }
            }
        }

        private void saveTournamentEntries(TournamentModel model, IDbConnection connection, IDbTransaction transaction)
        {
            foreach (var team in model.EnteredTeams)
            {
                var p = new DynamicParameters();
                p.Add("@TournamentId", model.Id);
                p.Add("@TeamId", team.Id);
                p.Add("@id", 0, dbType: DbType.Int32, direction: ParameterDirection.Output);

                connection.Execute("dbo.spTournamentEntries_Insert", p, transaction: transaction, commandType: CommandType.StoredProcedure);
            }
        }

        private void saveTournamentPrizes(TournamentModel model, IDbConnection connection, IDbTransaction transaction)
        {
            foreach (var prize in model.Prizes)
            {
                var p = new DynamicParameters();
                p.Add("@TournamentId", model.Id);
                p.Add("@PrizeId", prize.Id);
                p.Add("@id", 0, dbType: DbType.Int32, direction: ParameterDirection.Output);

                connection.Execute("dbo.spTournamentPrizes_Insert", p, transaction: transaction, commandType: CommandType.StoredProcedure);
            }
        }

        private void saveTournament(TournamentModel model, IDbConnection connection, IDbTransaction transaction)
        {
            var p = new DynamicParameters();
            p.Add("@TournamentName", model.TournamentName);
            p.Add("@EntryFee", model.EntryFee);
            p.Add("@id", 0, dbType: DbType.Int32, direction: ParameterDirection.Output);

            connection.Execute("dbo.spTournaments_Insert", p, transaction: transaction, commandType: CommandType.StoredProcedure);
            
            model.Id = p.Get<int>("@id");
        }

        public List<PersonModel> GetAllPersons()
        {
            List<PersonModel> persons;
            using (IDbConnection connection = new System.Data.SqlClient.SqlConnection(GlobalConfig.ConnectionString(db)))
            {
                persons = connection.Query<PersonModel>("dbo.spPeople_GetAll", commandType: CommandType.StoredProcedure).ToList();
            }
            return persons;
        }

        public List<TeamModel> GetAllTeams()
        {
            List<TeamModel> teams;
            using (IDbConnection connection = new System.Data.SqlClient.SqlConnection(GlobalConfig.ConnectionString(db)))
            {
                teams = connection.Query<TeamModel>("dbo.spTeams_GetAll", commandType: CommandType.StoredProcedure).ToList();

                foreach (var t in teams)
                {
                    var p = new DynamicParameters();
                    p.Add("@TeamId", t.Id);
                    t.TeamMembers = connection.Query<PersonModel>("dbo.spTeamMembers_GetByTeam", p, commandType: CommandType.StoredProcedure).ToList();
                }
            }
            return teams;
        }

        public List<TournamentModel> GetAllTournaments()
        {
            List<TournamentModel> output;
            List<TeamModel> allTeams = GetAllTeams();

            using (IDbConnection connection = new System.Data.SqlClient.SqlConnection(GlobalConfig.ConnectionString(db)))
            {
                output = connection.Query<TournamentModel>("dbo.spTournaments_GetAll", commandType: CommandType.StoredProcedure).ToList();

                foreach (TournamentModel t in output)
                {
                    var p = new DynamicParameters();
                    p.Add("@TournamentId", t.Id);

                    // Populate Prizes
                    t.Prizes = connection.Query<PrizeModel>("dbo.spPrizes_GetByTournament", p, commandType: CommandType.StoredProcedure).ToList();

                    // Populate Teams
                    List<TeamModel> enteredTeams = connection.Query<TeamModel>("dbo.spTeam_GetByTournament", p, commandType: CommandType.StoredProcedure).ToList();
                    t.EnteredTeams = enteredTeams
                        .Select(et => allTeams.FirstOrDefault(at => at.Id == et.Id) ?? et)
                        .ToList();

                    // Populate Rounds
                    p = new DynamicParameters();
                    p.Add("@TournamentId", t.Id);
                    List<MatchupModel> matchups = connection.Query<MatchupModel>("dbo.spMatchups_GetByTournament", p, commandType: CommandType.StoredProcedure).ToList();

                    foreach (MatchupModel m in matchups)
                    {
                        p = new DynamicParameters();
                        p.Add("@MatchupId", m.Id);
                        m.Entries = connection.Query<MatchupEntryModel>("dbo.spMatchupEntries_GetByMatchup", p, commandType: CommandType.StoredProcedure).ToList();

                        // Populate Winner
                        if (m.WinnerId > 0)
                        {
                            m.Winner = allTeams.FirstOrDefault(x => x.Id == m.WinnerId);
                        }

                        // Populate each entry (TeamCompeting, ParentMatchup)
                        foreach (MatchupEntryModel me in m.Entries)
                        {
                            if (me.TeamCompetingId > 0)
                            {
                                me.TeamCompeting = allTeams.FirstOrDefault(x => x.Id == me.TeamCompetingId);
                            }

                            if (me.ParentMatchupId > 0)
                            {
                                me.ParentMatchup = matchups.FirstOrDefault(x => x.Id == me.ParentMatchupId);
                            }
                        }
                    }

                    // Group matchups into rounds: List<List<MatchupModel>>
                    List<MatchupModel> currRow = new List<MatchupModel>();
                    int currRound = 1;

                    foreach (MatchupModel m in matchups)
                    {
                        if (m.MatchupRound > currRound)
                        {
                            if (currRow.Count > 0)
                            {
                                t.Rounds.Add(currRow);
                            }
                            currRow = new List<MatchupModel>();
                            currRound = m.MatchupRound;
                        }

                        currRow.Add(m);
                    }

                    if (currRow.Count > 0)
                    {
                        t.Rounds.Add(currRow);
                    }
                }
            }

            return output;
        }

        public void UpdateMatchup(MatchupModel model)
        {
            using (IDbConnection connection = new System.Data.SqlClient.SqlConnection(GlobalConfig.ConnectionString(db)))
            {
                connection.Open();
                using (IDbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var p = new DynamicParameters();
                        if (model.Winner != null)
                        {
                            p.Add("@id", model.Id);
                            p.Add("@WinnerId", model.Winner.Id);

                            connection.Execute("dbo.spMatchups_Update", p, transaction: transaction, commandType: CommandType.StoredProcedure);
                        }

                        foreach (MatchupEntryModel me in model.Entries)
                        {
                            if (me.TeamCompeting != null)
                            {
                                p = new DynamicParameters();
                                p.Add("@id", me.Id);
                                p.Add("@TeamCompetingId", me.TeamCompeting.Id);
                                p.Add("@Score", me.Score);

                                connection.Execute("dbo.spMatchupEntries_Update", p, transaction: transaction, commandType: CommandType.StoredProcedure);
                            }
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public void CompleteTournament(TournamentModel model)
        {
            using (IDbConnection connection = new System.Data.SqlClient.SqlConnection(GlobalConfig.ConnectionString(db)))
            {
                var p = new DynamicParameters();
                p.Add("@id", model.Id);

                connection.Execute("dbo.spTournaments_Complete", p, commandType: CommandType.StoredProcedure);
            }
        }
    }
}
