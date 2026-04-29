using System.Drawing;

namespace HRM
{
    /// <summary>
    /// Central design system — colours, fonts, and helper factories.
    /// Reference AppTheme.* everywhere instead of hard-coding colours.
    /// </summary>
    internal static class AppTheme
    {
        // ── Palette ───────────────────────────────────────────────────
        public static readonly Color Primary        = Color.FromArgb(30,  80, 162);  // deep blue
        public static readonly Color PrimaryHover   = Color.FromArgb(22,  60, 130);
        public static readonly Color PrimaryLight   = Color.FromArgb(219, 234, 254);
        public static readonly Color Accent         = Color.FromArgb(5,  150, 105);  // teal-green
        public static readonly Color Success        = Color.FromArgb(22,  163,  74);
        public static readonly Color SuccessLight   = Color.FromArgb(220, 252, 231);
        public static readonly Color Warning        = Color.FromArgb(180, 100,   0);
        public static readonly Color WarningLight   = Color.FromArgb(254, 243, 199);
        public static readonly Color Danger         = Color.FromArgb(185,  28,  28);
        public static readonly Color DangerLight    = Color.FromArgb(254, 226, 226);
        public static readonly Color Surface        = Color.FromArgb(248, 250, 252);
        public static readonly Color SurfaceAlt     = Color.FromArgb(241, 245, 249);
        public static readonly Color Border         = Color.FromArgb(203, 213, 225);
        public static readonly Color BorderLight    = Color.FromArgb(226, 232, 240);
        public static readonly Color TextDark       = Color.FromArgb( 15,  23,  42);
        public static readonly Color TextMid        = Color.FromArgb( 71,  85, 105);
        public static readonly Color TextMuted      = Color.FromArgb(148, 163, 184);
        public static readonly Color White          = Color.White;
        public static readonly Color GridAlt        = Color.FromArgb(248, 250, 252);
        public static readonly Color GridSelect     = Color.FromArgb(219, 234, 254);
        public static readonly Color GridSelectText = Color.FromArgb( 15,  23,  42);

        // ── Fonts ─────────────────────────────────────────────────────
        public static readonly Font FontSmall   = new Font("Segoe UI", 8F);
        public static readonly Font FontBody    = new Font("Segoe UI", 9F);
        public static readonly Font FontBold    = new Font("Segoe UI Semibold", 9F);
        public static readonly Font FontLabel   = new Font("Segoe UI", 8.5F);
        public static readonly Font FontH3      = new Font("Segoe UI Semibold", 10.5F);
        public static readonly Font FontH2      = new Font("Segoe UI Semibold", 13F);
        public static readonly Font FontH1      = new Font("Segoe UI Semibold", 18F);
        public static readonly Font FontNumber  = new Font("Segoe UI Semibold", 22F);
    }
}
