using System;
using System.Drawing;
using System.Windows.Forms;

namespace BadVibes.Core.UI
{
    /// <summary>
    /// The vatSys window colours that BadVibes uses. The plugin fills this from the active profile
    /// (vatsys.Colours), so BadVibes follows each division's colour scheme. The defaults are the
    /// values in the VATPAC Australia profile, for use outside vatSys.
    /// </summary>
    public sealed class Palette
    {
        public Color WindowBackground { get; set; } = Color.FromArgb(160, 170, 170);
        public Color GenericText { get; set; } = Color.FromArgb(96, 0, 0);
        public Color InteractiveText { get; set; } = Color.FromArgb(0, 0, 96);
        public Color NonInteractiveText { get; set; } = Color.FromArgb(90, 90, 90);
        public Color WindowButtonDepressed { get; set; } = Color.FromArgb(130, 146, 146);
        public Color WindowButtonSelected { get; set; } = Color.FromArgb(0, 0, 96);
        public Color WindowWarning { get; set; } = Color.FromArgb(255, 255, 0);
        public Color WindowEmergency { get; set; } = Color.FromArgb(209, 46, 46);
    }

    /// <summary>
    /// Builds controls that look like vatSys controls: grey windows, raised 3D buttons, sunken fields,
    /// and the Terminus font that vatSys uses for its windows.
    /// </summary>
    public static class Theme
    {
        /// <summary>Width of the content column of the fixed-size windows, in pixels at 96 dpi.</summary>
        internal const int ContentWidth = 860;

        public static Palette Colours { get; set; } = new Palette();

        /// <summary>The vatSys window font (Terminus bold, 16 px). The plugin sets this from vatSys.</summary>
        public static Font Font { get; set; } = CreateDefaultFont();

        internal enum Text
        {
            Generic,
            Info,
            Error,
        }

        internal static void ApplyForm(Form form, string title)
        {
            form.Text = title;
            form.BackColor = Colours.WindowBackground;
            form.ForeColor = Colours.GenericText;
            form.Font = Font;
            form.FormBorderStyle = FormBorderStyle.FixedToolWindow;
            form.ShowInTaskbar = false;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.AutoScaleMode = AutoScaleMode.Dpi;
            form.KeyPreview = true;
        }

        internal static Label Label(string text, Text kind = Text.Generic)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                ForeColor = kind == Text.Info ? Colours.NonInteractiveText : kind == Text.Error ? Colours.WindowEmergency : Colours.GenericText,
                MaximumSize = new Size(ContentWidth, 0), // Long labels wrap inside the window.
                Margin = new Padding(0, 6, 0, 2),
            };
        }

        /// <summary>A label with the vatSys warning background, for a message that needs attention.</summary>
        internal static Label WarningLabel(string text, int width)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                MaximumSize = new Size(width, 0),
                BackColor = Colours.WindowWarning,
                ForeColor = Colours.InteractiveText,
                Padding = new Padding(4),
                Margin = new Padding(0, 4, 0, 4),
            };
        }

        internal static TextBox TextBox(bool multiline = false, bool readOnly = false)
        {
            return new TextBox
            {
                BackColor = Colours.WindowBackground,
                ForeColor = readOnly ? Colours.NonInteractiveText : Colours.InteractiveText,
                BorderStyle = BorderStyle.Fixed3D,
                Multiline = multiline,
                ReadOnly = readOnly,
                ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None,
                Margin = new Padding(0, 2, 0, 4),
            };
        }

        /// <summary>Applies the field look to a list, a checked list or a combo box.</summary>
        internal static T Field<T>(T control) where T : Control
        {
            control.BackColor = Colours.WindowBackground;
            control.ForeColor = Colours.InteractiveText;
            switch (control)
            {
                case ListBox l: l.BorderStyle = BorderStyle.Fixed3D; break;
                case ListView v:
                    v.BorderStyle = BorderStyle.Fixed3D;
                    v.OwnerDraw = true;
                    v.DrawColumnHeader += DrawHeader;
                    v.DrawItem += (s, e) => e.DrawDefault = true;
                    v.DrawSubItem += (s, e) => e.DrawDefault = true;
                    break;
                case ComboBox c: c.FlatStyle = FlatStyle.Flat; break;
            }

            return control;
        }

        internal static Button Button(string text) => new VatsysButton { Text = text };

        /// <summary>A reason button: a radio button that looks like a vatSys button and fills when selected.</summary>
        internal static RadioButton ReasonButton(string text) => new VatsysToggle { Text = text };

        internal static CheckBox CheckBox(string text)
        {
            return new CheckBox
            {
                Text = text,
                AutoSize = true,
                ForeColor = Colours.InteractiveText,
                Margin = new Padding(0, 2, 16, 2),
            };
        }

        internal static FlowLayoutPanel ButtonRow()
        {
            return new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                Dock = DockStyle.Bottom,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(10, 6, 10, 10),
                WrapContents = false,
            };
        }

        private static Font CreateDefaultFont()
        {
            var terminus = new Font("Terminus (TTF)", 16f, FontStyle.Bold, GraphicsUnit.Pixel);
            if (terminus.Name == "Terminus (TTF)") return terminus;
            terminus.Dispose();
            return new Font("Consolas", 13f, FontStyle.Bold, GraphicsUnit.Pixel); // vatSys installs Terminus, so this is for builds without vatSys.
        }

        private static void DrawHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            using (var back = new SolidBrush(Colours.WindowButtonDepressed))
            {
                e.Graphics.FillRectangle(back, e.Bounds);
            }

            ControlPaint.DrawBorder3D(e.Graphics, e.Bounds, Border3DStyle.RaisedInner);
            var text = Rectangle.Inflate(e.Bounds, -4, 0);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, Font, text, Colours.GenericText, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }

        /// <summary>Draws a button as vatSys does: raised, sunken while pressed, interactive text colour.</summary>
        private sealed class VatsysButton : Button
        {
            private bool _pressed;

            public VatsysButton()
            {
                AutoSize = true;
                MinimumSize = new Size(90, 30);
                Margin = new Padding(6, 2, 0, 2);
                Padding = new Padding(8, 2, 8, 2);
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                _pressed = true;
                Invalidate();
                base.OnMouseDown(e);
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                _pressed = false;
                Invalidate();
                base.OnMouseUp(e);
            }

            protected override void OnPaint(PaintEventArgs e) =>
                PaintButton(e.Graphics, ClientRectangle, Text, _pressed, false, Enabled, Focused, TextFormatFlags.HorizontalCenter);
        }

        private sealed class VatsysToggle : RadioButton
        {
            public VatsysToggle()
            {
                Appearance = Appearance.Button;
                Height = 30;
                Margin = new Padding(0, 0, 6, 6);
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            }

            protected override void OnPaint(PaintEventArgs e) =>
                PaintButton(e.Graphics, ClientRectangle, Text, Checked, Checked, Enabled, Focused, TextFormatFlags.Left);
        }

        private static void PaintButton(Graphics g, Rectangle r, string text, bool sunken, bool selected, bool enabled, bool focused, TextFormatFlags align)
        {
            Color back = selected ? Colours.WindowButtonSelected : sunken ? Colours.WindowButtonDepressed : Colours.WindowBackground;
            Color fore = !enabled ? Colours.NonInteractiveText : selected ? Colours.WindowBackground : Colours.InteractiveText;
            using (var brush = new SolidBrush(back))
            {
                g.FillRectangle(brush, r);
            }

            ControlPaint.DrawBorder3D(g, r, sunken ? Border3DStyle.Sunken : Border3DStyle.Raised);
            TextRenderer.DrawText(g, text, Font, Rectangle.Inflate(r, -8, 0), fore,
                align | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);

            if (focused)
            {
                ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(r, -4, -4), fore, back);
            }
        }
    }
}
