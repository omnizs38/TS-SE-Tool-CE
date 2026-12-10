/*
   Copyright 2016-2022 LIPtoH <liptoh.codebase@gmail.com>

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

       http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
*/
using System;
using System.Drawing;
using System.Windows.Forms;

namespace TS_SE_Tool
{
    public partial class FormMain
    {
        private TabPage tabPageBus;
        private NumericUpDown numericBusExperience;
        private NumericUpDown numericBusDistance;
        private NumericUpDown numericBusFinishedJobs;
        private NumericUpDown numericBusCancelledJobs;
        private NumericUpDown numericBusPassengers;
        private NumericUpDown numericBusStops;
        private NumericUpDown numericBusGameTime;
        private NumericUpDown numericBusPlayingTime;
        private Label labelBusCurrentJobValue;
        private bool busControlsLoading;

        // Coaches DLC stores its statistics in economy.bus_*; the save model already reads and writes them.
        private void CreateBusPanelControls()
        {
            tabPageBus = new TabPage("Bus / Coaches");
            tabPageBus.Name = "tabPageBus";
            tabPageBus.Padding = new Padding(3);
            tabPageBus.UseVisualStyleBackColor = true;
            tabControlMain.TabPages.Add(tabPageBus);

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 10,
                Padding = new Padding(8),
                AutoScroll = true
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));

            AddBusRow(layout, 0, "Bus experience points", out numericBusExperience);
            AddBusRow(layout, 1, "Bus distance (km)", out numericBusDistance);
            AddBusRow(layout, 2, "Finished bus jobs", out numericBusFinishedJobs);
            AddBusRow(layout, 3, "Cancelled bus jobs", out numericBusCancelledJobs);
            AddBusRow(layout, 4, "Total passengers", out numericBusPassengers);
            AddBusRow(layout, 5, "Total bus stops", out numericBusStops);
            AddBusRow(layout, 6, "Bus game time (minutes)", out numericBusGameTime);
            AddBusRow(layout, 7, "Bus playing time (minutes)", out numericBusPlayingTime);

            Label currentJobLabel = new Label
            {
                Name = "labelBusCurrentJob",
                Text = "Current bus job:",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 8, 3, 3)
            };

            labelBusCurrentJobValue = new Label
            {
                Name = "labelBusCurrentJobValue",
                Text = "none",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 8, 3, 3)
            };

            layout.Controls.Add(currentJobLabel, 0, 8);
            layout.Controls.Add(labelBusCurrentJobValue, 1, 8);

            Label note = new Label
            {
                Name = "labelBusNote",
                Text = "Coaches DLC only. Values are applied when the save file is written.",
                AutoSize = true,
                ForeColor = SystemColors.GrayText,
                Margin = new Padding(3, 12, 3, 3)
            };
            layout.SetColumnSpan(note, 2);
            layout.Controls.Add(note, 0, 9);

            tabPageBus.Controls.Add(layout);
        }

        private void AddBusRow(TableLayoutPanel _layout, int _row, string _text, out NumericUpDown _control)
        {
            Label label = new Label
            {
                Name = "labelBus" + _row,
                Text = _text,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 6, 3, 3)
            };

            _control = new NumericUpDown
            {
                Name = "numericBus" + _row,
                Minimum = 0,
                Maximum = int.MaxValue,
                Dock = DockStyle.Fill,
                Margin = new Padding(3, 4, 3, 4)
            };
            _control.ValueChanged += BusNumeric_ValueChanged;

            _layout.Controls.Add(label, 0, _row);
            _layout.Controls.Add(_control, 1, _row);
        }

        private void BusNumeric_ValueChanged(object sender, EventArgs e)
        {
            if (busControlsLoading || SiiNunitData == null)
                return;

            SiiNunitData.Economy.bus_experience_points = (int)numericBusExperience.Value;
            SiiNunitData.Economy.bus_total_distance = (int)numericBusDistance.Value;
            SiiNunitData.Economy.bus_finished_job_count = (int)numericBusFinishedJobs.Value;
            SiiNunitData.Economy.bus_cancelled_job_count = (int)numericBusCancelledJobs.Value;
            SiiNunitData.Economy.bus_total_passengers = (int)numericBusPassengers.Value;
            SiiNunitData.Economy.bus_total_stops = (int)numericBusStops.Value;
            SiiNunitData.Economy.bus_game_time = (int)numericBusGameTime.Value;
            SiiNunitData.Economy.bus_playing_time = (int)numericBusPlayingTime.Value;
        }

        private void FillFormBusControls()
        {
            if (SiiNunitData == null)
                return;

            busControlsLoading = true;

            numericBusExperience.Value = ClampBusValue(SiiNunitData.Economy.bus_experience_points);
            numericBusDistance.Value = ClampBusValue(SiiNunitData.Economy.bus_total_distance);
            numericBusFinishedJobs.Value = ClampBusValue(SiiNunitData.Economy.bus_finished_job_count);
            numericBusCancelledJobs.Value = ClampBusValue(SiiNunitData.Economy.bus_cancelled_job_count);
            numericBusPassengers.Value = ClampBusValue(SiiNunitData.Economy.bus_total_passengers);
            numericBusStops.Value = ClampBusValue(SiiNunitData.Economy.bus_total_stops);
            numericBusGameTime.Value = ClampBusValue(SiiNunitData.Economy.bus_game_time);
            numericBusPlayingTime.Value = ClampBusValue(SiiNunitData.Economy.bus_playing_time);

            string currentBusJob = SiiNunitData.Player.current_bus_job;
            labelBusCurrentJobValue.Text = string.IsNullOrEmpty(currentBusJob) || currentBusJob == "null"
                ? "none"
                : currentBusJob;

            busControlsLoading = false;
        }

        private void ClearBusControls()
        {
            if (numericBusExperience == null)
                return;

            busControlsLoading = true;

            numericBusExperience.Value = 0;
            numericBusDistance.Value = 0;
            numericBusFinishedJobs.Value = 0;
            numericBusCancelledJobs.Value = 0;
            numericBusPassengers.Value = 0;
            numericBusStops.Value = 0;
            numericBusGameTime.Value = 0;
            numericBusPlayingTime.Value = 0;

            if (labelBusCurrentJobValue != null)
                labelBusCurrentJobValue.Text = "none";

            busControlsLoading = false;
        }

        private decimal ClampBusValue(int _value)
        {
            if (_value < 0)
                return 0;

            return _value;
        }
    }
}
