namespace TrackerLibrary.Models
{
    public class MatchupEntryModel
    {
        public int Id { get; set; }

        public int TeamCompetingId { get; set; }
        public TeamModel TeamCompeting { get; set; }
        public double Score { get; set; }

        public int ParentMatchupId { get; set; }

        /// <summary>
        /// Represents the matchup that 
        /// this team come from as a winner
        /// </summary>
        public MatchupModel ParentMatchup { get; set; }
    }
}