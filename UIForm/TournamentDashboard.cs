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
    public partial class TournamentDashboard : Form
    {
        private List<TournamentModel> tournaments = GlobalConfig.Connection.GetAllTournaments();

        public TournamentDashboard()
        {
            InitializeComponent();

            WireUpLists();
        }

        private void WireUpLists()
        {
            comboBoxExistingTournament.DataSource = null;
            comboBoxExistingTournament.DataSource = tournaments;
            comboBoxExistingTournament.DisplayMember = "TournamentName";
        }

        private void buttonCreateTournament_Click(object sender, EventArgs e)
        {
            TournamentCreator frm = new TournamentCreator();
            frm.FormClosed += (s, args) =>
            {
                tournaments = GlobalConfig.Connection.GetAllTournaments();
                WireUpLists();
            };
            frm.Show();
        }

        private void buttonLoadTournament_Click(object sender, EventArgs e)
        {
            TournamentModel tm = (TournamentModel)comboBoxExistingTournament.SelectedItem;

            if (tm == null)
            {
                return;
            }

            TournamentViewer frm = new TournamentViewer(tm);
            frm.Show();
        }
    }
}
