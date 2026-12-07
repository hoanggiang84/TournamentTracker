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

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            tournament.OnTournamentComplete -= Tournament_OnTournamentComplete;
            base.OnFormClosed(e);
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
                DisplayMatchupInfo();
                return;
            }

            foreach (List<MatchupModel> matchups in tournament.Rounds)
            {
                if (matchups.Count > 0)
                {
                    int roundNumber = matchups.First().MatchupRound;
                    if (!rounds.Contains(roundNumber))
                    {
                        rounds.Add(roundNumber);
                    }
                }
            }

            if (rounds.Count > 0)
            {
                LoadMatchups(rounds.First());
            }
            else
            {
                DisplayMatchupInfo();
            }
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

            labelTeam1.Text = "Not Yet Set";
            textBoxTeamOneScore.Text = string.Empty;
            labelTeam2.Text = "<bye>";
            textBoxTwoScore.Text = "0";

            for (int i = 0; i < m.Entries.Count; i++)
            {
                if (i == 0)
                {
                    if (m.Entries[0].TeamCompeting != null)
                    {
                        labelTeam1.Text = m.Entries[0].TeamCompeting.TeamName;
                        textBoxTeamOneScore.Text = m.Entries[0].Score.ToString();
                    }
                    else
                    {
                        labelTeam1.Text = "Not Yet Set";
                        textBoxTeamOneScore.Text = string.Empty;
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
                        textBoxTwoScore.Text = string.Empty;
                    }
                }
            }

            bool canScore = m.Winner == null
                && m.Entries.Count == 2
                && m.Entries.All(entry => entry.TeamCompeting != null);

            textBoxTeamOneScore.Enabled = canScore;
            textBoxTwoScore.Enabled = canScore;
            buttonScore.Enabled = canScore;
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

        private string ValidateData(out double teamOneScore, out double teamTwoScore)
        {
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
            MatchupModel m = (MatchupModel)listBoxMatchup.SelectedItem;
            if (m == null)
            {
                return;
            }

            if (m.Winner != null)
            {
                MessageBox.Show("This matchup has already been scored.");
                return;
            }

            if (m.Entries.Count < 2 || m.Entries.Any(entry => entry.TeamCompeting == null))
            {
                MessageBox.Show("Both teams must be determined before scoring this matchup.");
                return;
            }

            string errorMessage = ValidateData(out double teamOneScore, out double teamTwoScore);
            if (errorMessage.Length > 0)
            {
                MessageBox.Show($"Input Error: {errorMessage}");
                return;
            }

            double previousScoreOne = m.Entries[0].Score;
            double previousScoreTwo = m.Entries[1].Score;

            m.Entries[0].Score = teamOneScore;
            m.Entries[1].Score = teamTwoScore;

            try
            {
                TournamentLogic.UpdateTournamentResults(tournament);
            }
            catch (Exception ex)
            {
                m.Entries[0].Score = previousScoreOne;
                m.Entries[1].Score = previousScoreTwo;
                MessageBox.Show($"The application had the following error: {ex.Message}");
                return;
            }

            if (!this.IsDisposed && comboBoxRound.SelectedItem != null)
            {
                LoadMatchups((int)comboBoxRound.SelectedItem);
            }
        }
    }
}
