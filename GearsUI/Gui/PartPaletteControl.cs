using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Bolsover.Gears.Gui.DragDrop;

namespace Bolsover.Gears.Gui.Views
{
    public sealed class PartSpecEventArgs : EventArgs
    {
        public PartSpecEventArgs(PartSpec part)
        {
            Part = part ?? throw new ArgumentNullException(nameof(part));
        }

        public PartSpec Part { get; }
    }

    public sealed class PartPaletteControl : UserControl
    {
        private static readonly string[] GroupOrder =
        {
            "Shaft", "Spur and Helical", "Bevel", "Worm", "Cycloidal", "Timing pulley", "Sprocket", "Mating parts"
        };

        private readonly ToolTip _toolTip = new ToolTip();
        private readonly List<Image> _images = new List<Image>();
        private readonly List<PalettePartButton> _buttons = new List<PalettePartButton>();
        private readonly List<string> _groupNames = new List<string>();
        private readonly FlowLayoutPanel _groups;

        public PartPaletteControl()
        {
            AutoScaleMode = AutoScaleMode.Dpi;
            MinimumSize = new Size(190, 100);
            _groups = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(4)
            };
            Controls.Add(_groups);
            BuildGroups();
        }

        public event EventHandler<PartSpecEventArgs> PartActivated;

        public IReadOnlyList<PartSpec> AvailableParts => PartCatalogue.All;
        public IReadOnlyList<string> GroupNames => _groupNames;
        public int PartButtonCount => _buttons.Count;

        private void BuildGroups()
        {
            var groups = PartCatalogue.All.GroupBy(part => part.Group).ToDictionary(group => group.Key, group => group.ToList());
            foreach (var groupName in GroupOrder)
            {
                if (!groups.TryGetValue(groupName, out var parts)) continue;
                var contents = CreateGroupContents();
                if (groupName == "Timing pulley")
                {
                    AddTimingPulleyItems(contents, parts);
                }
                else if (groupName == "Sprocket")
                {
                    AddSprocketItem(contents, parts);
                }
                else
                {
                    foreach (var part in parts)
                    {
                        contents.Controls.Add(CreatePartButton(part, () => part, part.Caption));
                    }
                }

                var group = new GroupBox
                {
                    Text = groupName,
                    Width = 224,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    Padding = new Padding(8)
                };
                group.Controls.Add(contents);
                _groups.Controls.Add(group);
                _groupNames.Add(groupName);
            }
        }

        private static FlowLayoutPanel CreateGroupContents()
        {
            return new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Width = 204,
                MaximumSize = new Size(204, 0),
                Margin = new Padding(0)
            };
        }

        private void AddTimingPulleyItems(FlowLayoutPanel contents, IReadOnlyList<PartSpec> parts)
        {
            foreach (var family in parts.GroupBy(part => part.BeltProfile.Family))
            {
                var profiles = family.ToList();
                var selected = profiles[0];
                var row = CreateProfileRow();
                PalettePartButton button = null;
                Action<PartSpec> updateSelection = profile =>
                {
                    selected = profile;
                    if (button != null) SetToolTip(button, profile);
                };
                button = CreatePartButton(profiles[0], () => selected, family.Key);
                var selector = CreateProfileSelector(profiles, updateSelection);
                row.Controls.Add(button);
                row.Controls.Add(selector);
                contents.Controls.Add(row);
            }
        }

        private void AddSprocketItem(FlowLayoutPanel contents, IReadOnlyList<PartSpec> parts)
        {
            var selected = parts[0];
            var row = CreateProfileRow();
            PalettePartButton button = null;
            Action<PartSpec> updateSelection = profile =>
            {
                selected = profile;
                if (button != null) SetToolTip(button, profile);
            };
            button = CreatePartButton(selected, () => selected, "Roller chain");
            var selector = CreateProfileSelector(parts, updateSelection);
            row.Controls.Add(button);
            row.Controls.Add(selector);
            contents.Controls.Add(row);
        }

        private static FlowLayoutPanel CreateProfileRow()
        {
            return new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Width = 198,
                Margin = new Padding(0, 2, 0, 2)
            };
        }

        private ComboBox CreateProfileSelector(IReadOnlyList<PartSpec> profiles, Action<PartSpec> selectionChanged)
        {
            var selector = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 116,
                Margin = new Padding(2, 18, 0, 0),
                DropDownWidth = 180,
                AccessibleName = "Part profile"
            };
            foreach (var profile in profiles) selector.Items.Add(new ProfileChoice(profile));
            selector.SelectedIndex = 0;
            selector.SelectedIndexChanged += (sender, args) =>
            {
                if (selector.SelectedItem is ProfileChoice choice) selectionChanged(choice.Part);
            };
            _toolTip.SetToolTip(selector, "Choose the profile or size to add.");
            return selector;
        }

        private PalettePartButton CreatePartButton(PartSpec iconPart, Func<PartSpec> selectedPart, string caption)
        {
            var icon = PartIconFactory.Create(iconPart, Scale(34));
            _images.Add(icon);
            var button = new PalettePartButton(selectedPart, ActivatePart)
            {
                Text = caption,
                Image = icon,
                ImageAlign = ContentAlignment.MiddleCenter,
                TextAlign = ContentAlignment.BottomCenter,
                TextImageRelation = TextImageRelation.ImageAboveText,
                Width = Scale(78),
                Height = Scale(70),
                Margin = new Padding(2),
                Padding = new Padding(2),
                FlatStyle = FlatStyle.Standard,
                AccessibleName = caption
            };
            _buttons.Add(button);
            SetToolTip(button, selectedPart());
            return button;
        }

        private int Scale(int logicalPixels)
        {
            return Math.Max(1, (int)Math.Round(logicalPixels * DeviceDpi / 96.0));
        }

        private void SetToolTip(Control control, PartSpec part)
        {
            _toolTip.SetToolTip(control,
                part.Caption + ". Double-click or press Enter to add; drag into the 3D view to choose a target.");
        }

        private void ActivatePart(PartSpec part)
        {
            PartActivated?.Invoke(this, new PartSpecEventArgs(part));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _toolTip.Dispose();
                foreach (var image in _images) image.Dispose();
            }

            base.Dispose(disposing);
        }

        private sealed class ProfileChoice
        {
            public ProfileChoice(PartSpec part)
            {
                Part = part;
            }

            public PartSpec Part { get; }
            public override string ToString() => Part.Caption;
        }

        private sealed class PalettePartButton : Button
        {
            private readonly Func<PartSpec> _selectedPart;
            private readonly Action<PartSpec> _activate;
            private Point _mouseDown;
            private bool _trackingMouse;

            public PalettePartButton(Func<PartSpec> selectedPart, Action<PartSpec> activate)
            {
                _selectedPart = selectedPart;
                _activate = activate;
                TabStop = true;
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    _mouseDown = e.Location;
                    _trackingMouse = true;
                }

                base.OnMouseDown(e);
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                if (_trackingMouse && (e.Button & MouseButtons.Left) == MouseButtons.Left)
                {
                    var dragSize = SystemInformation.DragSize;
                    if (Math.Abs(e.X - _mouseDown.X) >= dragSize.Width / 2 ||
                        Math.Abs(e.Y - _mouseDown.Y) >= dragSize.Height / 2)
                    {
                        _trackingMouse = false;
                        var part = _selectedPart();
                        var data = new DataObject(PartSpec.DragDataFormat, part.Key);
                        DoDragDrop(data, DragDropEffects.Copy);
                    }
                }

                base.OnMouseMove(e);
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                _trackingMouse = false;
                base.OnMouseUp(e);
            }

            protected override void OnMouseDoubleClick(MouseEventArgs e)
            {
                base.OnMouseDoubleClick(e);
                if (e.Button == MouseButtons.Left) _activate(_selectedPart());
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    _activate(_selectedPart());
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    return;
                }

                base.OnKeyDown(e);
            }
        }
    }
}
