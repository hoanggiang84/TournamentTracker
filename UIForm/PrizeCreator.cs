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
    public partial class PrizeCreator : Form
    {
        IPrizeRequester callingForm;
        public PrizeCreator(IPrizeRequester caller)
        {
            InitializeComponent();

            callingForm = caller;
        }

        private void buttonCreatePrize_Click(object sender, EventArgs e)
        {
            if (validateForm())
            {
                PrizeModel model = new PrizeModel(
                    textBoxPlaceName.Text.Trim(),
                    textBoxPlaceNumber.Text.Trim(),
                    textBoxPrizeAmount.Text.Trim(),
                    textBoxPrizePercentage.Text.Trim());

                try
                {
                    GlobalConfig.Connection.CreatePrize(model);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Could not save prize: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                callingForm.PrizeComplete(model);
                this.Close();
            }
            else
            {
                MessageBox.Show("This form has invalid information. Please check it and try again");
            }
        }

        private bool validateForm()
        {
            bool output = true;
            bool placeNumberValid = int.TryParse(textBoxPlaceNumber.Text, out int placeNumber);
            if (placeNumberValid == false)
            {
                output = false;
            }

            if (placeNumber < 1)
            {
                output = false;
            }

            if (string.IsNullOrWhiteSpace(textBoxPlaceName.Text))
            {
                output = false;
            }

            bool prizeAmountValid = decimal.TryParse(textBoxPrizeAmount.Text, out decimal prizeAmount);
            bool prizePercentageValid = double.TryParse(textBoxPrizePercentage.Text, out double prizePercentage);

            if (prizeAmountValid == false)
            {
                output = false;
            }

            if (prizePercentageValid == false)
            {
                output = false;
            }

            if (prizeAmount < 0 || (prizeAmount <= 0 && prizePercentage <= 0.0))
            {
                output = false;
            }

            if (prizePercentage < 0.0 || prizePercentage > 100.0)
            {
                output = false;
            }

            return output;
        }

        private void UpdatePrizeInputMode()
        {
            textBoxPrizeAmount.Enabled = radioButtonAmount.Checked;
            textBoxPrizePercentage.Enabled = radioButtonPercentage.Checked;

            if (radioButtonAmount.Checked)
            {
                textBoxPrizePercentage.Text = "0";
            }
            else if (radioButtonPercentage.Checked)
            {
                textBoxPrizeAmount.Text = "0";
            }
        }

        private void radioButtonAmount_CheckedChanged(object sender, EventArgs e)
        {
            UpdatePrizeInputMode();
        }

        private void radioButtonPercentage_CheckedChanged(object sender, EventArgs e)
        {
            UpdatePrizeInputMode();
        }
    }
}
