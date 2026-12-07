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
        private readonly Dictionary<int, TournamentViewer> openViewers = new Dictionary<int, TournamentViewer>();

        public TournamentDashboard()
        {
            InitializeComponent();

            WireUpLists();
        }

        private void RefreshTournaments()
        {
            tournaments = GlobalConfig.Connection.GetAllTournaments();
            WireUpLists();
        }

        private void WireUpLists()
        {
            comboBoxExistingTournament.DataSource = null;
            comboBoxExistingTournament.DataSource = tournaments;
            comboBoxExistingTournament.DisplayMember = "TournamentName";
        }

        private void OpenTournamentViewer(TournamentModel tm)
        {
            if (tm == null)
            {
                return;
            }

            if (openViewers.TryGetValue(tm.Id, out TournamentViewer existingViewer) && !existingViewer.IsDisposed)
            {
                existingViewer.BringToFront();
                existingViewer.Focus();
                return;
            }

            TournamentViewer viewer = new TournamentViewer(tm);
            openViewers[tm.Id] = viewer;
            viewer.FormClosed += (s, args) =>
            {
                openViewers.Remove(tm.Id);
                if (!this.IsDisposed)
                {
                    RefreshTournaments();
                }
            };
            viewer.Show();
        }

        private void buttonCreateTournament_Click(object sender, EventArgs e)
        {
            TournamentCreator frm = new TournamentCreator();
            frm.FormClosed += (s, args) =>
            {
                if (!this.IsDisposed)
                {
                    RefreshTournaments();
                    if (frm.CreatedTournament != null)
                    {
                        TournamentModel loaded = tournaments.FirstOrDefault(t => t.Id == frm.CreatedTournament.Id)
                            ?? frm.CreatedTournament;
                        OpenTournamentViewer(loaded);
                    }
                }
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

            OpenTournamentViewer(tm);
        }
    }
}
