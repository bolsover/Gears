using System;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Bolsover.Gears.Calculator.Analysis;
using Bolsover.Gears.Model.Analysis;

namespace Bolsover.Gears.Gui.Views
{
    /// <summary>Background search for rated external spur and helical gear-pair candidates.</summary>
    public sealed class GearPairDesignerDialog : Form
    {
        private readonly NumericUpDown _targetRatio = Number(1.0m, 100.0m, 3.0m, 3, 0.1m, 90);
        private readonly NumericUpDown _ratioTolerance = Number(0.0m, 100.0m, 2.0m, 2, 0.5m, 90);
        private readonly NumericUpDown _inputPower = Number(0.001m, 100000m, 5.0m, 3, 0.5m, 90);
        private readonly NumericUpDown _inputSpeed = Number(0.001m, 100000m, 1000m, 2, 100m, 90);
        private readonly NumericUpDown _minPittingSafety = Number(0.1m, 100m, 1.0m, 2, 0.1m, 90);
        private readonly NumericUpDown _minBendingSafety = Number(0.1m, 100m, 1.4m, 2, 0.1m, 90);
        private readonly ComboBox _material = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 250 };
        private readonly ComboBox _ranking = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
        private readonly DataGridView _results = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoGenerateColumns = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        private readonly Label _status = new Label { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(6) };
        private readonly Button _searchButton = new Button { Text = "Search", AutoSize = true };
        private readonly Button _cancelSearchButton = new Button { Text = "Cancel search", AutoSize = true, Enabled = false };
        private readonly Button _createTrainButton = new Button { Text = "Create new train", AutoSize = true, Enabled = false };
        private readonly Button _closeButton = new Button { Text = "Close", AutoSize = true, DialogResult = DialogResult.Cancel };
        private CancellationTokenSource _cancellation;

        public GearPairDesignerDialog()
        {
            Text = "Gear pair design assistant";
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(920, 600);
            Size = new Size(1120, 720);
            Font = new Font("Segoe UI", 9f);

            _material.DataSource = MaterialLibrary.BuiltInMaterials.Where(MaterialLibrary.IsRated).ToList();
            _material.DisplayMember = nameof(GearMaterial.Name);
            _material.ValueMember = nameof(GearMaterial.Id);
            _material.SelectedValue = GearPairRequirements.DefaultMaterialId;
            _ranking.Items.Add(GearPairRankingCriterion.CentreDistance);
            _ranking.Items.Add(GearPairRankingCriterion.EstimatedMass);
            _ranking.SelectedItem = GearPairRankingCriterion.CentreDistance;

            BuildLayout();
            _searchButton.Click += async (sender, args) => await RunSearch();
            _cancelSearchButton.Click += (sender, args) => _cancellation?.Cancel();
            _createTrainButton.Click += CreateSelectedTrain;
            _results.SelectionChanged += (sender, args) => _createTrainButton.Enabled = SelectedRowCandidate() != null;
            FormClosing += (sender, args) => _cancellation?.Cancel();
            AcceptButton = _searchButton;
            CancelButton = _closeButton;
        }

        public GearPairCandidate SelectedCandidate { get; private set; }

        private void BuildLayout()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(8) };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var inputs = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 4, RowCount = 4 };
            inputs.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            inputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            inputs.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            inputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            AddInput(inputs, 0, 0, "Target ratio", _targetRatio);
            AddInput(inputs, 1, 0, "Ratio tolerance (%)", _ratioTolerance);
            AddInput(inputs, 0, 1, "Input power (kW)", _inputPower);
            AddInput(inputs, 1, 1, "Input speed (rpm)", _inputSpeed);
            AddInput(inputs, 0, 2, "Minimum pitting safety", _minPittingSafety);
            AddInput(inputs, 1, 2, "Minimum bending safety", _minBendingSafety);
            AddInput(inputs, 0, 3, "Rated material", _material);
            AddInput(inputs, 1, 3, "Rank by", _ranking);

            var resultsPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            resultsPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            resultsPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _status.Text = "Searches standard modules, tooth counts, helix angles and face widths. Results are screening estimates, not certified ratings.";
            resultsPanel.Controls.Add(_status, 0, 0);
            ConfigureResultColumns();
            resultsPanel.Controls.Add(_results, 0, 1);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
            buttons.Controls.Add(_closeButton);
            buttons.Controls.Add(_createTrainButton);
            buttons.Controls.Add(_cancelSearchButton);
            buttons.Controls.Add(_searchButton);

            layout.Controls.Add(inputs, 0, 0);
            layout.Controls.Add(resultsPanel, 0, 1);
            layout.Controls.Add(buttons, 0, 2);
            Controls.Add(layout);
        }

        private void ConfigureResultColumns()
        {
            AddColumn("module", "Module (mm)", "0.###");
            AddColumn("pinion", "Pinion teeth", "0");
            AddColumn("wheel", "Wheel teeth", "0");
            AddColumn("ratio", "Ratio", "0.###");
            AddColumn("centre", "Centre distance (mm)", "0.##");
            AddColumn("helix", "Helix angle (°)", "0.#");
            AddColumn("width", "Face width (mm)", "0.##");
            AddColumn("contact", "Pitting SF", "0.##");
            AddColumn("bending", "Bending SF", "0.##");
            AddColumn("mass", "Estimated mass (kg)", "0.###");
        }

        private void AddColumn(string name, string header, string format)
        {
            _results.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                DefaultCellStyle = { Format = format }
            });
        }

        private static void AddInput(TableLayoutPanel panel, int pair, int row, string labelText, Control editor)
        {
            var labelColumn = pair == 0 ? 0 : 2;
            var editorColumn = labelColumn + 1;
            panel.Controls.Add(new Label { Text = labelText, AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(4, 6, 8, 0) },
                labelColumn, row);
            editor.Anchor = AnchorStyles.Left;
            panel.Controls.Add(editor, editorColumn, row);
        }

        private async Task RunSearch()
        {
            if (_cancellation != null) return;

            var requirements = new GearPairRequirements
            {
                TargetRatio = (double)_targetRatio.Value,
                RatioTolerancePercent = (double)_ratioTolerance.Value,
                InputPowerKw = (double)_inputPower.Value,
                InputSpeedRpm = (double)_inputSpeed.Value,
                MinPittingSafety = (double)_minPittingSafety.Value,
                MinBendingSafety = (double)_minBendingSafety.Value,
                MaterialId = (_material.SelectedItem as GearMaterial)?.Id,
                RankingCriterion = (GearPairRankingCriterion)_ranking.SelectedItem
            };

            _cancellation = new CancellationTokenSource();
            var token = _cancellation.Token;
            SetSearchState(true);
            _results.Rows.Clear();
            _status.Text = "Searching in the background…";
            try
            {
                var result = await Task.Run(() => GearPairDesigner.Search(requirements, token), token);
                if (IsDisposed) return;
                ShowResults(result);
            }
            catch (OperationCanceledException)
            {
                if (!IsDisposed) _status.Text = "Search cancelled. No candidate was added to the current train.";
            }
            catch (Exception exception)
            {
                if (!IsDisposed) _status.Text = "Search failed: " + exception.Message;
            }
            finally
            {
                _cancellation?.Dispose();
                _cancellation = null;
                if (!IsDisposed) SetSearchState(false);
            }
        }

        private void ShowResults(GearPairSearchResult result)
        {
            foreach (var candidate in result.Candidates)
            {
                var rowIndex = _results.Rows.Add(candidate.ModuleMm, candidate.PinionTeeth, candidate.WheelTeeth, candidate.Ratio,
                    candidate.CentreDistanceMm, candidate.HelixAngleDeg, candidate.FaceWidthMm,
                    Math.Min(candidate.Rating.PinionContactSafetyFactor ?? 0.0, candidate.Rating.WheelContactSafetyFactor ?? 0.0),
                    Math.Min(candidate.Rating.PinionBendingSafetyFactor ?? 0.0, candidate.Rating.WheelBendingSafetyFactor ?? 0.0),
                    candidate.EstimatedMassKg);
                _results.Rows[rowIndex].Tag = candidate;
            }

            _status.Text = result.HasCandidates
                ? $"Found {result.Candidates.Count} ranked candidates. Estimated mass assumes solid steel-equivalent blanks; verify all screening assumptions before design use."
                : "No candidates met the ratio and safety targets. Limits reached: " + string.Join("; ", result.RejectionSummary);
            if (_results.Rows.Count > 0) _results.Rows[0].Selected = true;
            _createTrainButton.Enabled = SelectedRowCandidate() != null;
        }

        private void SetSearchState(bool searching)
        {
            _targetRatio.Enabled = !searching;
            _ratioTolerance.Enabled = !searching;
            _inputPower.Enabled = !searching;
            _inputSpeed.Enabled = !searching;
            _minPittingSafety.Enabled = !searching;
            _minBendingSafety.Enabled = !searching;
            _material.Enabled = !searching;
            _ranking.Enabled = !searching;
            _searchButton.Enabled = !searching;
            _cancelSearchButton.Enabled = searching;
            _createTrainButton.Enabled = !searching && SelectedRowCandidate() != null;
        }

        private void CreateSelectedTrain(object sender, EventArgs e)
        {
            SelectedCandidate = SelectedRowCandidate();
            if (SelectedCandidate == null) return;
            DialogResult = DialogResult.OK;
            Close();
        }

        private GearPairCandidate SelectedRowCandidate()
            => _results.SelectedRows.Count == 1 ? _results.SelectedRows[0].Tag as GearPairCandidate : null;

        private static NumericUpDown Number(decimal minimum, decimal maximum, decimal value, int decimalPlaces, decimal increment, int width)
        {
            return new NumericUpDown
            {
                Minimum = minimum,
                Maximum = maximum,
                Value = value,
                DecimalPlaces = decimalPlaces,
                Increment = increment,
                Width = width
            };
        }
    }
}
