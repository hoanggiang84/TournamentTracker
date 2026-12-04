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
    public partial class TournamentViewer : Form
    {
        private TournamentModel tournament;
        private BindingList<int> rounds = new BindingList<int>();
        private BindingList<MatchupModel> selectedMatchups = new BindingList<MatchupModel>();

        public TournamentViewer(TournamentModel tournamentModel)
        {
            InitializeComponent();

            tournament = tournamentModel;
            tournament.OnTournamentComplete += Tournament_OnTournamentComplete;

            WireUpLists();
            LoadFormData();
            LoadRounds();
        }

        private void Tournament_OnTournamentComplete(object sender, DateTime e)
        {
            string summary = TournamentLogic.BuildTournamentCompletionSummary(tournament);
            MessageBox.Show(summary, "Tournament Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            this.Close();
        }

        private void LoadFormData()
        {
            labelTournament.Text = tournament.TournamentName;
        }

        private void WireUpLists()
        {
            comboBoxRound.DataSource = rounds;
            listBoxMatchup.DataSource = selectedMatchups;
            listBoxMatchup.DisplayMember = "DisplayName";
        }

        private void LoadRounds()
        {
            rounds.Clear();

            if (tournament.Rounds.Count == 0)
            {
                return;
            }

            rounds.Add(1);
            int currRound = 1;

            foreach (List<MatchupModel> matchups in tournament.Rounds)
            {
                if (matchups.Count > 0 && matchups.First().MatchupRound > currRound)
                {
                    currRound = matchups.First().MatchupRound;
                    rounds.Add(currRound);
                }
            }

            LoadMatchups(1);
        }

        private void comboBoxRound_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBoxRound.SelectedItem != null)
            {
                LoadMatchups((int)comboBoxRound.SelectedItem);
            }
        }

        private void LoadMatchups(int round)
        {
            foreach (List<MatchupModel> matchups in tournament.Rounds)
            {
                if (matchups.Count > 0 && matchups.First().MatchupRound == round)
                {
                    selectedMatchups.Clear();
                    foreach (MatchupModel m in matchups)
                    {
                        if (m.Winner == null || !checkBoxUnplayedOnly.Checked)
                        {
                            selectedMatchups.Add(m);
                        }
                    }
                    break;
                }
            }

            if (selectedMatchups.Count > 0)
            {
                LoadMatchup(selectedMatchups.First());
            }

            DisplayMatchupInfo();
        }

        private void DisplayMatchupInfo()
        {
            panelMatchUp.Visible = (selectedMatchups.Count > 0);
        }

        private void LoadMatchup(MatchupModel m)
        {
            if (m == null)
            {
                return;
            }

            for (int i = 0; i < m.Entries.Count; i++)
            {
                if (i == 0)
                {
                    if (m.Entries[0].TeamCompeting != null)
                    {
                        labelTeam1.Text = m.Entries[0].TeamCompeting.TeamName;
                        textBoxTeamOneScore.Text = m.Entries[0].Score.ToString();

                        labelTeam2.Text = "<bye>";
                        textBoxTwoScore.Text = "0";
                    }
                    else
                    {
                        labelTeam1.Text = "Not Yet Set";
                        textBoxTeamOneScore.Text = "";
                    }
                }

                if (i == 1)
                {
                    if (m.Entries[1].TeamCompeting != null)
                    {
                        labelTeam2.Text = m.Entries[1].TeamCompeting.TeamName;
                        textBoxTwoScore.Text = m.Entries[1].Score.ToString();
                    }
                    else
                    {
                        labelTeam2.Text = "Not Yet Set";
                        textBoxTwoScore.Text = "";
                    }
                }
            }
        }

        private void listBoxMatchup_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadMatchup((MatchupModel)listBoxMatchup.SelectedItem);
        }

        private void checkBoxUnplayedOnly_CheckedChanged(object sender, EventArgs e)
        {
            if (comboBoxRound.SelectedItem != null)
            {
                LoadMatchups((int)comboBoxRound.SelectedItem);
            }
        }

        private string ValidateData()
        {
            double teamOneScore = 0;
            double teamTwoScore = 0;

            bool scoreOneValid = double.TryParse(textBoxTeamOneScore.Text, out teamOneScore);
            bool scoreTwoValid = double.TryParse(textBoxTwoScore.Text, out teamTwoScore);

            if (!scoreOneValid)
            {
                return "The Score One value is not a valid number.";
            }
            else if (!scoreTwoValid)
            {
                return "The Score Two value is not a valid number.";
            }
            else if (teamOneScore == 0 && teamTwoScore == 0)
            {
                return "You did not enter a score for either team.";
            }
            else if (teamOneScore == teamTwoScore)
            {
                return "We do not allow ties in this application.";
            }

            return "";
        }

        private void buttonScore_Click(object sender, EventArgs e)
        {
            string errorMessage = ValidateData();
            if (errorMessage.Length > 0)
            {
                MessageBox.Show($"Input Error: {errorMessage}");
                return;
            }

            MatchupModel m = (MatchupModel)listBoxMatchup.SelectedItem;
            if (m == null)
            {
                return;
            }

            double teamOneScore = 0;
            double teamTwoScore = 0;

            for (int i = 0; i < m.Entries.Count; i++)
            {
                if (i == 0)
                {
                    if (m.Entries[0].TeamCompeting != null)
                    {
                        bool scoreValid = double.TryParse(textBoxTeamOneScore.Text, out teamOneScore);
                        if (scoreValid)
                        {
                            m.Entries[0].Score = teamOneScore;
                        }
                        else
                        {
                            MessageBox.Show("Please enter a valid score for team 1.");
                            return;
                        }
                    }
                }

                if (i == 1)
                {
                    if (m.Entries[1].TeamCompeting != null)
                    {
                        bool scoreValid = double.TryParse(textBoxTwoScore.Text, out teamTwoScore);
                        if (scoreValid)
                        {
                            m.Entries[1].Score = teamTwoScore;
                        }
                        else
                        {
                            MessageBox.Show("Please enter a valid score for team 2.");
                            return;
                        }
                    }
                }
            }

            try
            {
                TournamentLogic.UpdateTournamentResults(tournament);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"The application had the following error: {ex.Message}");
                return;
            }

            if (comboBoxRound.SelectedItem != null)
            {
                LoadMatchups((int)comboBoxRound.SelectedItem);
            }
        }
    }
}
