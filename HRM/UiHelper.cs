using System;
using System.Drawing;
using System.Windows.Forms;

namespace HRM
{
    /// <summary>
    /// Factory helpers for creating consistently-styled controls.
    /// </summary>
    internal static class UiHelper
    {
        // ── Labels ────────────────────────────────────────────────────
        public static Label MakeLabel(string text, int x, int y,
            Font font = null, Color? color = null)
        {
            return new Label
            {
                Text      = text,
                AutoSize  = true,
                Location  = new Point(x, y),
                Font      = font  ?? AppTheme.FontLabel,
                ForeColor = color ?? AppTheme.TextMid
            };
        }

        public static Label MakeValueLabel(string text, int x, int y,
            Font font = null, Color? color = null)
        {
            return new Label
            {
                Text      = text,
                AutoSize  = true,
                Location  = new Point(x, y),
                Font      = font  ?? AppTheme.FontBold,
                ForeColor = color ?? AppTheme.TextDark
            };
        }

        // ── Buttons ───────────────────────────────────────────────────
        public static Button PrimaryButton(string text, int x, int y,
            int w = 120, int h = 32, Color? back = null)
        {
            var btn = new Button
            {
                Text          = text,
                Location      = new Point(x, y),
                Size          = new Size(w, h),
                BackColor     = back ?? AppTheme.Primary,
                ForeColor     = AppTheme.White,
                FlatStyle     = FlatStyle.Flat,
                Font          = AppTheme.FontBold,
                Cursor        = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize         = 0;
            btn.FlatAppearance.MouseOverBackColor  = AppTheme.PrimaryHover;
            return btn;
        }

        public static Button DangerButton(string text, int x, int y,
            int w = 120, int h = 32)
        {
            var btn = PrimaryButton(text, x, y, w, h, AppTheme.Danger);
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(153, 27, 27);
            return btn;
        }

        public static Button SuccessButton(string text, int x, int y,
            int w = 120, int h = 32)
        {
            var btn = PrimaryButton(text, x, y, w, h, AppTheme.Success);
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(15, 118, 60);
            return btn;
        }

        public static Button SecondaryButton(string text, int x, int y,
            int w = 120, int h = 32)
        {
            var btn = new Button
            {
                Text          = text,
                Location      = new Point(x, y),
                Size          = new Size(w, h),
                BackColor     = AppTheme.White,
                ForeColor     = AppTheme.TextMid,
                FlatStyle     = FlatStyle.Flat,
                Font          = AppTheme.FontBody,
                Cursor        = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor        = AppTheme.Border;
            btn.FlatAppearance.BorderSize         = 1;
            btn.FlatAppearance.MouseOverBackColor = AppTheme.SurfaceAlt;
            return btn;
        }

        // ── TextBox ───────────────────────────────────────────────────
        public static TextBox MakeTextBox(int x, int y, int w = 200, int h = 26,
            bool multiline = false)
        {
            return new TextBox
            {
                Location  = new Point(x, y),
                Size      = new Size(w, multiline ? h : 24),
                Font      = AppTheme.FontBody,
                BackColor = AppTheme.White,
                ForeColor = AppTheme.TextDark,
                Multiline = multiline,
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        // ── ComboBox ──────────────────────────────────────────────────
        public static ComboBox MakeComboBox(int x, int y, int w = 200,
            ComboBoxStyle style = ComboBoxStyle.DropDownList)
        {
            return new ComboBox
            {
                Location      = new Point(x, y),
                Width         = w,
                DropDownStyle = style,
                Font          = AppTheme.FontBody,
                BackColor     = AppTheme.White,
                ForeColor     = AppTheme.TextDark,
                FlatStyle     = FlatStyle.Flat
            };
        }

        // ── Panel header ──────────────────────────────────────────────
        public static Panel MakeSectionHeader(string title, DockStyle dock = DockStyle.Top,
            int height = 52)
        {
            var panel = new Panel
            {
                Dock      = dock,
                Height    = height,
                BackColor = AppTheme.Primary
            };
            var lbl = new Label
            {
                Text      = title,
                Font      = AppTheme.FontH2,
                ForeColor = AppTheme.White,
                AutoSize  = false,
                Dock      = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding   = new Padding(20, 0, 0, 0)
            };
            panel.Controls.Add(lbl);
            return panel;
        }

        // ── Separator ─────────────────────────────────────────────────
        public static Panel MakeSeparator(int x, int y, int width)
        {
            return new Panel
            {
                Location  = new Point(x, y),
                Size      = new Size(width, 1),
                BackColor = AppTheme.BorderLight
            };
        }

        // ── Style a DataGridView ──────────────────────────────────────
        public static void StyleGrid(DataGridView dgv, bool readOnly = true)
        {
            dgv.BackgroundColor                 = AppTheme.White;
            dgv.GridColor                       = AppTheme.BorderLight;
            dgv.BorderStyle                     = BorderStyle.None;
            dgv.AllowUserToAddRows              = false;
            dgv.AllowUserToDeleteRows           = false;
            dgv.ReadOnly                        = readOnly;
            dgv.SelectionMode                   = DataGridViewSelectionMode.FullRowSelect;
            dgv.MultiSelect                     = false;
            dgv.RowHeadersVisible               = false;
            dgv.AutoSizeColumnsMode             = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.ColumnHeadersHeightSizeMode     = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgv.RowTemplate.Height              = 34;
            dgv.Font                            = AppTheme.FontBody;
            dgv.EnableHeadersVisualStyles       = false;

            // Header style
            dgv.ColumnHeadersDefaultCellStyle.BackColor          = AppTheme.SurfaceAlt;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor          = AppTheme.TextMid;
            dgv.ColumnHeadersDefaultCellStyle.Font               = AppTheme.FontBold;
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = AppTheme.SurfaceAlt;
            dgv.ColumnHeadersDefaultCellStyle.Padding            = new Padding(4, 0, 0, 0);

            // Row style
            dgv.DefaultCellStyle.BackColor          = AppTheme.White;
            dgv.DefaultCellStyle.ForeColor          = AppTheme.TextDark;
            dgv.DefaultCellStyle.SelectionBackColor = AppTheme.GridSelect;
            dgv.DefaultCellStyle.SelectionForeColor = AppTheme.GridSelectText;
            dgv.DefaultCellStyle.Padding            = new Padding(4, 0, 0, 0);
            dgv.AlternatingRowsDefaultCellStyle.BackColor = AppTheme.GridAlt;
        }

        // ── Status pill label ─────────────────────────────────────────
        public static (Color back, Color fore) GetStatusColors(string status)
        {
            return status?.ToLower() switch
            {
                "approved"  => (AppTheme.SuccessLight, AppTheme.Success),
                "odobreno"  => (AppTheme.SuccessLight, AppTheme.Success),
                "pending"   => (AppTheme.WarningLight, AppTheme.Warning),
                "na čekanju" => (AppTheme.WarningLight, AppTheme.Warning),
                "rejected"  => (AppTheme.DangerLight,  AppTheme.Danger),
                "odbijeno"  => (AppTheme.DangerLight,  AppTheme.Danger),
                "cancelled" => (Color.FromArgb(241,245,249), AppTheme.TextMuted),
                "otkazano"  => (Color.FromArgb(241,245,249), AppTheme.TextMuted),
                _           => (AppTheme.PrimaryLight, AppTheme.Primary)
            };
        }
    }
}
