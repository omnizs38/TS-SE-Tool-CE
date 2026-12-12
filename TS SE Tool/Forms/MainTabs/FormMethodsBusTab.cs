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
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using TS_SE_Tool.Save.Items;
using TS_SE_Tool.Utilities;

namespace TS_SE_Tool
{
    public partial class FormMain
    {
        private TabPage tabPageBus;
        private NumericUpDown numericCoachExperience;
        private NumericUpDown numericCoachDistance;
        private NumericUpDown numericCoachFinishedJobs;
        private NumericUpDown numericCoachCancelledJobs;
        private NumericUpDown numericCoachPassengers;
        private NumericUpDown numericCoachStops;
        private NumericUpDown numericCoachGameTime;
        private NumericUpDown numericCoachPlayingTime;
        private CheckBox[,] coachSkillButtons = new CheckBox[6, 3];
        private Label labelCoachLevelValue;
        private Label labelCoachNextLevelValue;
        private Label labelCoachStopsValue;
        private Label labelCoachLogJobsValue;
        private Label labelCoachLogDistanceValue;
        private Label labelCoachLogPassengersValue;
        private Label labelCoachLogEarningsValue;
        private Label labelCoachCurrentJobValue;
        private Button buttonCoachDiscoverAll;
        private bool coachControlsLoading;

        private static readonly string[] CoachSkillNames =
        {
            "Longer duties", "Demanding timetables", "Premium service",
            "Cushioned journey", "Passenger favorite", "Eco-driving"
        };

        private static readonly string[] CoachSkillIconPaths =
        {
            @"img\coach_skill_long_duty.png",
            @"img\coach_skill_tight_schedule.png",
            @"img\coach_skill_satisfaction_decrease.png",
            @"img\coach_skill_low_acceleration.png",
            @"img\coach_skill_satisfaction_increase.png",
            @"img\coach_skill_ecodriving.png"
        };

        // Coach data lives in the economy block (bus_* statistics and skills) and the
        // player_bus_job chain. Blocks the model does not know are kept verbatim on save.
        private void CreateBusPanelControls()
        {
            tabPageBus = new TabPage("Coaches");
            tabPageBus.Name = "tabPageBus";
            tabPageBus.Padding = new Padding(3);
            tabPageBus.UseVisualStyleBackColor = true;
            tabControlMain.TabPages.Add(tabPageBus);

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 32,
                Padding = new Padding(8),
                AutoScroll = true
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));

            int row = 0;
            row = AddCoachHeader(layout, row, "labelCoachCareerHeader", "Coach career");
            row = AddCoachNumericRow(layout, row, "labelCoachExperience", "Coach experience points", int.MaxValue, out numericCoachExperience);
            row = AddCoachValueRow(layout, row, "labelCoachLevel", "Coach level", out labelCoachLevelValue);
            row = AddCoachValueRow(layout, row, "labelCoachNextLevel", "Next level XP", out labelCoachNextLevelValue);
            row = AddCoachNumericRow(layout, row, "labelCoachDistance", "Coach distance (km)", int.MaxValue, out numericCoachDistance);
            row = AddCoachNumericRow(layout, row, "labelCoachFinishedJobs", "Finished coach jobs", int.MaxValue, out numericCoachFinishedJobs);
            row = AddCoachNumericRow(layout, row, "labelCoachCancelledJobs", "Cancelled coach jobs", int.MaxValue, out numericCoachCancelledJobs);
            row = AddCoachNumericRow(layout, row, "labelCoachPassengers", "Total passengers", int.MaxValue, out numericCoachPassengers);
            row = AddCoachNumericRow(layout, row, "labelCoachStops", "Total bus stops", int.MaxValue, out numericCoachStops);
            row = AddCoachNumericRow(layout, row, "labelCoachGameTime", "Coach game time (min)", int.MaxValue, out numericCoachGameTime);
            row = AddCoachNumericRow(layout, row, "labelCoachPlayingTime", "Coach playing time (min)", int.MaxValue, out numericCoachPlayingTime);

            row = AddCoachHeader(layout, row, "labelCoachSkillsHeader", "Coach skills");
            for (int i = 0; i < CoachSkillNames.Length; i++)
            {
                Panel skillPanel = new Panel
                {
                    Name = "panelCoachSkill" + i.ToString(),
                    Height = 74,
                    Dock = DockStyle.Fill,
                    Margin = new Padding(0, 2, 0, 0)
                };
                layout.SetColumnSpan(skillPanel, 2);
                layout.Controls.Add(skillPanel, 0, row++);

                Panel skillIcon = new Panel
                {
                    Name = "panelCoachSkillIcon" + i.ToString(),
                    Location = new Point(0, 3),
                    Size = new Size(64, 64),
                    BackgroundImageLayout = ImageLayout.Zoom
                };
                try
                {
                    skillIcon.BackgroundImage = Bitmap.FromFile(CoachSkillIconPaths[i]);
                }
                catch (Exception ex)
                {
                    IO_Utilities.LogWriter("Could not load " + CoachSkillIconPaths[i] + ": " + ex.Message);
                }
                skillPanel.Controls.Add(skillIcon);

                Label skillName = new Label
                {
                    Name = "labelCoachSkill" + i.ToString(),
                    Text = CoachSkillNames[i],
                    AutoSize = true,
                    Location = new Point(72, 2)
                };
                skillPanel.Controls.Add(skillName);

                for (int j = 0; j < 3; j++)
                {
                    CheckBox button = new CheckBox
                    {
                        Name = "buttonCoachSkill" + i.ToString() + "_" + j.ToString(),
                        Tag = i * 10 + j,
                        Appearance = Appearance.Button,
                        FlatStyle = FlatStyle.Flat,
                        Size = new Size(48, 46),
                        Location = new Point(72 + (48 + 6) * j, 24),
                        BackgroundImage = SkillImgSBG[0],
                        BackgroundImageLayout = ImageLayout.Zoom,
                        Padding = new Padding(0, 0, 1, 2),
                        Text = ""
                    };
                    button.FlatAppearance.BorderSize = 0;
                    button.Click += CoachSkillButton_Click;
                    button.CheckedChanged += CoachSkillButton_CheckedChanged;
                    button.MouseEnter += CoachSkillButton_MouseEnter;
                    button.MouseLeave += CoachSkillButton_MouseLeave;
                    skillPanel.Controls.Add(button);
                    coachSkillButtons[i, j] = button;
                }
            }

            row = AddCoachHeader(layout, row, "labelCoachStopsHeader", "Bus stops");
            row = AddCoachValueRow(layout, row, "labelCoachStopsDiscovered", "Bus stops discovered", out labelCoachStopsValue);

            buttonCoachDiscoverAll = new Button
            {
                Name = "buttonCoachDiscoverAll",
                Text = "Discover all bus stops",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 4, 3, 4)
            };
            buttonCoachDiscoverAll.Click += CoachDiscoverAll_Click;
            layout.Controls.Add(buttonCoachDiscoverAll, 1, row);

            row = AddCoachHeader(layout, row + 1, "labelCoachLogHeader", "Coach job log");
            row = AddCoachValueRow(layout, row, "labelCoachLogJobs", "Logged coach jobs", out labelCoachLogJobsValue);
            row = AddCoachValueRow(layout, row, "labelCoachLogDistance", "Logged distance (km)", out labelCoachLogDistanceValue);
            row = AddCoachValueRow(layout, row, "labelCoachLogPassengers", "Logged passengers", out labelCoachLogPassengersValue);
            row = AddCoachValueRow(layout, row, "labelCoachLogEarnings", "Logged earnings", out labelCoachLogEarningsValue);

            Label currentJobLabel = new Label
            {
                Name = "labelCoachCurrentJob",
                Text = "Current coach job",
                AutoSize = true,
                Margin = new Padding(3, 12, 3, 3)
            };
            layout.SetColumnSpan(currentJobLabel, 2);
            layout.Controls.Add(currentJobLabel, 0, row++);

            labelCoachCurrentJobValue = new Label
            {
                Name = "labelCoachCurrentJobValue",
                Text = "-",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 4, 3, 3)
            };
            layout.SetColumnSpan(labelCoachCurrentJobValue, 2);
            layout.Controls.Add(labelCoachCurrentJobValue, 0, row++);

            Label note = new Label
            {
                Name = "labelCoachNote",
                Text = "Coaches DLC (ETS2 1.62+) only. Values are written when the save file is saved.",
                AutoSize = true,
                ForeColor = SystemColors.GrayText,
                Margin = new Padding(3, 12, 3, 3)
            };
            layout.SetColumnSpan(note, 2);
            layout.Controls.Add(note, 0, row);

            tabPageBus.Controls.Add(layout);

            if (TabpagesImages.Images.Count > 7)
                tabPageBus.ImageIndex = 7;
        }

        private int AddCoachHeader(TableLayoutPanel _layout, int _row, string _name, string _text)
        {
            Label header = new Label
            {
                Name = _name,
                Text = _text,
                AutoSize = true,
                Font = new Font(Font, FontStyle.Bold),
                Margin = new Padding(3, 12, 3, 4)
            };
            _layout.SetColumnSpan(header, 2);
            _layout.Controls.Add(header, 0, _row);

            return _row + 1;
        }

        private int AddCoachNumericRow(TableLayoutPanel _layout, int _row, string _labelName, string _text,
            decimal _maximum, out NumericUpDown _control)
        {
            Label label = new Label
            {
                Name = _labelName,
                Text = _text,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 6, 3, 3)
            };

            _control = new NumericUpDown
            {
                Name = "numeric" + _labelName.Substring("label".Length),
                Minimum = 0,
                Maximum = _maximum,
                Dock = DockStyle.Fill,
                Margin = new Padding(3, 4, 3, 4)
            };
            _control.ValueChanged += CoachNumeric_ValueChanged;

            _layout.Controls.Add(label, 0, _row);
            _layout.Controls.Add(_control, 1, _row);

            return _row + 1;
        }

        private int AddCoachValueRow(TableLayoutPanel _layout, int _row, string _labelName, string _text, out Label _value)
        {
            Label label = new Label
            {
                Name = _labelName,
                Text = _text,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 6, 3, 3)
            };

            _value = new Label
            {
                Name = _labelName + "Value",
                Text = "-",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 6, 3, 3)
            };

            _layout.Controls.Add(label, 0, _row);
            _layout.Controls.Add(_value, 1, _row);

            return _row + 1;
        }

        private void CoachNumeric_ValueChanged(object sender, EventArgs e)
        {
            if (coachControlsLoading || SiiNunitData == null || !CoachDataAvailable())
                return;

            Economy economy = SiiNunitData.Economy;

            economy.bus_experience_points = (int)numericCoachExperience.Value;
            economy.bus_total_distance = (int)numericCoachDistance.Value;
            economy.bus_finished_job_count = (int)numericCoachFinishedJobs.Value;
            economy.bus_cancelled_job_count = (int)numericCoachCancelledJobs.Value;
            economy.bus_total_passengers = (int)numericCoachPassengers.Value;
            economy.bus_total_stops = (int)numericCoachStops.Value;
            economy.bus_game_time = (int)numericCoachGameTime.Value;
            economy.bus_playing_time = (int)numericCoachPlayingTime.Value;

            UpdateCoachLevelLabels();
        }

        private void CoachDiscoverAll_Click(object sender, EventArgs e)
        {
            if (SiiNunitData == null || !CoachDataAvailable())
                return;

            foreach (string stop in SiiNunitData.Economy.bus_stops)
            {
                if (string.IsNullOrEmpty(stop) || stop == "null")
                    continue;

                if (SiiNunitData.SiiNitems.TryGetValue(stop, out object block) && block is Bus_stop busStop)
                    busStop.discovered = true;
            }

            UpdateCoachStopsLabel();
        }

        private void CoachSkillButton_Click(object sender, EventArgs e)
        {
            if (coachControlsLoading || SiiNunitData == null || !CoachDataAvailable())
                return;

            CheckBox button = sender as CheckBox;
            int key = (int)button.Tag;
            int skill = key / 10, rank = key % 10;
            int value = button.Checked ? rank + 1 : rank;

            for (int j = 0; j < 3; j++)
                coachSkillButtons[skill, j].Checked = j < value;

            SetCoachSkillValue(skill, value);
        }

        private void SetCoachSkillValue(int _skill, int _value)
        {
            Economy economy = SiiNunitData.Economy;

            switch (_skill)
            {
                case 0: economy.long_duty = _value; break;
                case 1: economy.tight_schedule = _value; break;
                case 2: economy.satisfaction_decrease = _value; break;
                case 3: economy.low_acceleration = _value; break;
                case 4: economy.satisfaction_increase = _value; break;
                case 5: economy.ecodriving = _value; break;
            }
        }

        private void CoachSkillButton_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox button = sender as CheckBox;

            button.BackgroundImage = button.Checked ? SkillImgSBG[3] : SkillImgSBG[0];
        }

        private void CoachSkillButton_MouseEnter(object sender, EventArgs e)
        {
            CheckBox button = sender as CheckBox;
            int key = (int)button.Tag;
            int skill = key / 10, rank = key % 10;

            for (int j = 0; j <= rank; j++)
                if (!coachSkillButtons[skill, j].Checked)
                    coachSkillButtons[skill, j].BackgroundImage = SkillImgSBG[1];

            for (int j = rank; j < 3; j++)
                if (coachSkillButtons[skill, j].Checked)
                    coachSkillButtons[skill, j].BackgroundImage = SkillImgSBG[0];
        }

        private void CoachSkillButton_MouseLeave(object sender, EventArgs e)
        {
            CheckBox button = sender as CheckBox;
            int key = (int)button.Tag;
            int skill = key / 10;

            for (int j = 0; j < 3; j++)
                coachSkillButtons[skill, j].BackgroundImage = coachSkillButtons[skill, j].Checked ? SkillImgSBG[3] : SkillImgSBG[0];
        }

        private void FillFormBusControls()
        {
            if (SiiNunitData == null)
                return;

            bool available = CoachDataAvailable();
            Economy economy = SiiNunitData.Economy;

            tabPageBus.Visible = GameType == "ETS2";

            coachControlsLoading = true;

            numericCoachExperience.Value = ClampCoachValue(economy.bus_experience_points, int.MaxValue);
            numericCoachDistance.Value = ClampCoachValue(economy.bus_total_distance, int.MaxValue);
            numericCoachFinishedJobs.Value = ClampCoachValue(economy.bus_finished_job_count, int.MaxValue);
            numericCoachCancelledJobs.Value = ClampCoachValue(economy.bus_cancelled_job_count, int.MaxValue);
            numericCoachPassengers.Value = ClampCoachValue(economy.bus_total_passengers, int.MaxValue);
            numericCoachStops.Value = ClampCoachValue(economy.bus_total_stops, int.MaxValue);
            numericCoachGameTime.Value = ClampCoachValue(economy.bus_game_time, int.MaxValue);
            numericCoachPlayingTime.Value = ClampCoachValue(economy.bus_playing_time, int.MaxValue);

            int[] coachSkillValues = { economy.long_duty ?? 0, economy.tight_schedule ?? 0, economy.satisfaction_decrease ?? 0, economy.low_acceleration ?? 0, economy.satisfaction_increase ?? 0, economy.ecodriving ?? 0 };

            for (int i = 0; i < coachSkillValues.Length; i++)
            {
                int value = Math.Min(3, Math.Max(0, coachSkillValues[i]));

                for (int j = 0; j < 3; j++)
                    coachSkillButtons[i, j].Checked = j < value;
            }

            UpdateCoachLevelLabels();
            UpdateCoachStopsLabel();
            UpdateCoachLogLabels();
            UpdateCoachCurrentJobLabel();
            SetCoachControlsEnabled(available);

            coachControlsLoading = false;
        }

        private void ClearBusControls()
        {
            if (numericCoachExperience == null)
                return;

            coachControlsLoading = true;

            tabPageBus.Visible = GameType == "ETS2";

            numericCoachExperience.Value = 0;
            numericCoachDistance.Value = 0;
            numericCoachFinishedJobs.Value = 0;
            numericCoachCancelledJobs.Value = 0;
            numericCoachPassengers.Value = 0;
            numericCoachStops.Value = 0;
            numericCoachGameTime.Value = 0;
            numericCoachPlayingTime.Value = 0;

            for (int i = 0; i < coachSkillButtons.GetLength(0); i++)
                for (int j = 0; j < coachSkillButtons.GetLength(1); j++)
                    coachSkillButtons[i, j].Checked = false;

            labelCoachLevelValue.Text = "-";
            labelCoachNextLevelValue.Text = "-";
            labelCoachStopsValue.Text = "-";
            labelCoachLogJobsValue.Text = "-";
            labelCoachLogDistanceValue.Text = "-";
            labelCoachLogPassengersValue.Text = "-";
            labelCoachLogEarningsValue.Text = "-";
            labelCoachCurrentJobValue.Text = "-";

            coachControlsLoading = false;

            SetCoachControlsEnabled(false);
        }

        // Coaches is ETS2-only and the save lists the DLC in info.sii dependencies.
        private bool CoachDataAvailable()
        {
            if (GameType != "ETS2" || MainSaveFileInfoData == null || MainSaveFileInfoData.Dependencies == null)
                return false;

            return MainSaveFileInfoData.Dependencies.Any(x => x.DepType == "dlc" && x.RawDepID == "eut2_coaches");
        }

        private void SetCoachControlsEnabled(bool _enabled)
        {
            NumericUpDown[] controls =
            {
                numericCoachExperience, numericCoachDistance, numericCoachFinishedJobs, numericCoachCancelledJobs,
                numericCoachPassengers, numericCoachStops, numericCoachGameTime, numericCoachPlayingTime
            };

            foreach (NumericUpDown control in controls)
                control.Enabled = _enabled;

            for (int i = 0; i < coachSkillButtons.GetLength(0); i++)
                for (int j = 0; j < coachSkillButtons.GetLength(1); j++)
                    coachSkillButtons[i, j].Enabled = _enabled;

            buttonCoachDiscoverAll.Enabled = _enabled;
        }

        private decimal ClampCoachValue(int _value, decimal _maximum)
        {
            if (_value < 0)
                return 0;

            return Math.Min(_value, _maximum);
        }

        private void UpdateCoachLevelLabels()
        {
            if (SiiNunitData == null)
                return;

            int[] level = SiiNunitData.Economy.getBusLvl();
            labelCoachLevelValue.Text = level[0].ToString();
            labelCoachNextLevelValue.Text = level[1].ToString();
        }

        private void UpdateCoachStopsLabel()
        {
            int discovered = 0, total = 0;

            foreach (string stop in SiiNunitData.Economy.bus_stops)
            {
                if (string.IsNullOrEmpty(stop) || stop == "null")
                    continue;

                total++;

                if (SiiNunitData.SiiNitems.TryGetValue(stop, out object block) && block is Bus_stop busStop && busStop.discovered)
                    discovered++;
            }

            labelCoachStopsValue.Text = discovered.ToString() + " / " + total.ToString();
        }

        private void UpdateCoachLogLabels()
        {
            int jobs = 0, distance = 0, passengers = 0, earnings = 0;

            if (SiiNunitData.SiiNitems.TryGetValue(SiiNunitData.Economy.bus_job_log, out object logBlock)
                && logBlock is Bus_job_Log jobLog)
            {
                foreach (string entryNameless in jobLog.entries)
                {
                    Dictionary<string, string> entry = ReadCoachBlock(entryNameless);

                    if (entry == null)
                        continue;

                    jobs++;
                    distance += CoachBlockInt(entry, "travelled_distance");
                    passengers += CoachBlockInt(entry, "total_passengers");
                    earnings += CoachBlockInt(entry, "reward");
                }
            }

            labelCoachLogJobsValue.Text = jobs.ToString();
            labelCoachLogDistanceValue.Text = distance.ToString();
            labelCoachLogPassengersValue.Text = passengers.ToString();
            labelCoachLogEarningsValue.Text = earnings.ToString();
        }

        private void UpdateCoachCurrentJobLabel()
        {
            Dictionary<string, string> job = ReadCoachBlock(SiiNunitData.Player.current_bus_job);

            if (job == null)
            {
                labelCoachCurrentJobValue.Text = "-";
                return;
            }

            int stages = CoachBlockInt(job, "stages");
            int stageIndex = CoachBlockInt(job, "stage_idx");
            int passengers = CoachBlockInt(job, "passengers");

            List<string> parts = new List<string>();
            parts.Add(CoachBlockValue(job, "job_type"));

            Dictionary<string, string> stage = ReadCoachBlock(CoachBlockValue(job, "stages[" + stageIndex.ToString() + "]"));

            if (stage != null)
            {
                parts.Add(CoachCityName(CoachBlockValue(stage, "source_bus_stop")) + " → " +
                    CoachCityName(CoachBlockValue(stage, "target_bus_stop")) +
                    " (" + CoachBlockInt(stage, "travelled_distance").ToString() + "/" +
                    CoachBlockInt(stage, "planned_distance").ToString() + " km)");
            }

            parts.Add(passengers.ToString() + " pax");

            if (stages > 0)
                parts.Add("stage " + (stageIndex + 1).ToString() + "/" + stages.ToString());

            labelCoachCurrentJobValue.Text = string.Join(" | ", parts.Where(x => !string.IsNullOrEmpty(x)));
        }

        // Reads the raw lines of blocks the save model keeps verbatim (player_bus_job, bus_job_log_entry).
        private Dictionary<string, string> ReadCoachBlock(string _nameless)
        {
            if (SiiNunitData == null || string.IsNullOrEmpty(_nameless) || _nameless == "null")
                return null;

            if (!SiiNunitData.SiiNitems.TryGetValue(_nameless, out object block) || !(block is Unidentified raw))
                return null;

            Dictionary<string, string> values = new Dictionary<string, string>();

            foreach (string line in raw.lines)
            {
                int colon = line.IndexOf(':');

                if (colon <= 0)
                    continue;

                values[line.Substring(0, colon).Trim()] = line.Substring(colon + 1).Trim().Trim('"');
            }

            return values;
        }

        private string CoachBlockValue(Dictionary<string, string> _block, string _tag)
        {
            if (_block != null && _block.TryGetValue(_tag, out string value))
                return value;

            return "";
        }

        private int CoachBlockInt(Dictionary<string, string> _block, string _tag)
        {
            int.TryParse(CoachBlockValue(_block, _tag), out int value);

            return value;
        }

        private string CoachCityName(string _busStop)
        {
            if (string.IsNullOrEmpty(_busStop))
                return "";

            string id = _busStop.StartsWith("bus_stop.city.")
                ? _busStop.Substring("bus_stop.city.".Length)
                : _busStop.Substring(_busStop.LastIndexOf('.') + 1);

            if (string.IsNullOrEmpty(id))
                return _busStop;

            City city = CitiesList.FirstOrDefault(x => x.CityName == id);

            if (city != null && !string.IsNullOrEmpty(city.CityNameTranslated))
                return city.CityNameTranslated;

            return char.ToUpper(id[0]) + id.Substring(1).Replace('_', ' ');
        }
    }
}
