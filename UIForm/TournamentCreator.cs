using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using TrackerLibrary;
using TrackerLibrary.Models;

namespace UIForm
{
    public partial class TournamentCreator : Form, IPrizeRequester, ITeamRequester
    {
        List<TeamModel> availableTeams = GlobalConfig.Connection.GetAllTeams();
        List<TeamModel> selectedTeams = new List<TeamModel>();
        List<PrizeModel> selectedPrizes = new List<PrizeModel>();

        public TournamentModel CreatedTournament { get; private set; }
        public TournamentCreator()
        {
            InitializeComponent();
            wireUpLists();
        }

        private void wireUpLists()
        {
            comboBoxSelectTeam.DataSource = null;
            comboBoxSelectTeam.DataSource = availableTeams;
            comboBoxSelectTeam.DisplayMember = "TeamName";

            listBoxTournamentTeams.DataSource = null;
            listBoxTournamentTeams.DataSource = selectedTeams;
            listBoxTournamentTeams.DisplayMember = "TeamName";

            listBoxPrizes.DataSource = null;
            listBoxPrizes.DataSource = selectedPrizes;
            listBoxPrizes.DisplayMember = "PlaceName";
        }

        private void buttonAddTeam_Click(object sender, EventArgs e)
        {
            TeamModel model = (TeamModel)comboBoxSelectTeam.SelectedItem;

            if (model != null)
            {
                availableTeams.Remove(model);
                selectedTeams.Add(model);
                wireUpLists();
            }
        }

        private void buttonRemoveSelectedTeam_Click(object sender, EventArgs e)
        {
            TeamModel model = (TeamModel)listBoxTournamentTeams.SelectedItem;

            if (model != null)
            {
                availableTeams.Add(model);
                selectedTeams.Remove(model);
                wireUpLists();
            }
        }

        private void buttonCreatePrize_Click(object sender, EventArgs e)
        {
            using (PrizeCreator prizeCreator = new PrizeCreator(this))
            {
                prizeCreator.ShowDialog(this);
            }
        }

        public void PrizeComplete(PrizeModel model)
        {
            if (selectedPrizes.Any(p => p.PlaceNumber == model.PlaceNumber))
            {
                MessageBox.Show($"A prize for place #{model.PlaceNumber} has already been added.", "Duplicate Prize Place", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            double totalPercentage = selectedPrizes.Sum(p => p.PrizePercentage) + model.PrizePercentage;
            if (totalPercentage > 100.0)
            {
                MessageBox.Show("Total prize percentages cannot exceed 100%.", "Invalid Prize Percentage", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            selectedPrizes.Add(model);
            wireUpLists();
        }

        private void linkLabelCreateNewTeam_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            using (TeamCreator teamCreator = new TeamCreator(this))
            {
                teamCreator.ShowDialog(this);
            }
        }

        public void TeamComplete(TeamModel model)
        {
            selectedTeams.Add(model);
            wireUpLists();
        }

        private void buttonRemovePrize_Click(object sender, EventArgs e)
        {
            PrizeModel model = (PrizeModel)listBoxPrizes.SelectedItem;

            if(model != null)
            {
                selectedPrizes.Remove(model);
                wireUpLists();
            }
                 
        }

        private void buttonCreateTournament_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(textBoxTournamentName.Text))
            {
                MessageBox.Show("You need to enter a tournament name.", "Invalid Name", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Create tournament model
            bool validEntryFee = decimal.TryParse(textBoxEntryFee.Text, out decimal entryFee);
            if (!validEntryFee || entryFee < 0)
            {
                MessageBox.Show("You need to enter a valid entry fee.", "Invalid Fee", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (selectedTeams.Count < 2)
            {
                MessageBox.Show("You need to select at least 2 teams to create a tournament.", "Not Enough Teams", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            TournamentModel tm = new TournamentModel();
            tm.TournamentName = textBoxTournamentName.Text.Trim();
            tm.EntryFee = entryFee;

            tm.Prizes.AddRange(selectedPrizes);
            tm.EnteredTeams.AddRange(selectedTeams);

            try
            {
                // Create our matchups
                TournamentLogic.CreateRounds(tm);

                // Create Tournament entry, prize entries, team entries, and rounds
                GlobalConfig.Connection.CreateTournament(tm);

                TournamentLogic.UpdateTournamentResults(tm);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not create tournament: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            CreatedTournament = tm;
            this.Close();
        }
    }
}
