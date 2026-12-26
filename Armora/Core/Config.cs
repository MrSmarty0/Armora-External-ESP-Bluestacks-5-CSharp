using System.Drawing;

namespace AotForms
{
    public enum EspBoxStyle
    {
        Corner = 0,
        Full = 1,
        Filled = 2
    }

    public enum EspLineOrigin
    {
        Top = 0,
        Center = 1,
        Bottom = 2
    }

    internal static class Config
    {
        internal static string SelectedGamePackage = "auto";
        internal static bool NoCache = false;

        // Master & visual ESP toggles
        internal static volatile bool EnableESP = true;
        internal static volatile bool ESPBox = true;
        internal static EspBoxStyle BoxStyle = EspBoxStyle.Corner;
        internal static volatile bool ESPLine = true;
        internal static EspLineOrigin LineOrigin = EspLineOrigin.Top;
        internal static volatile bool ESPSkeleton = true;
        internal static volatile bool ESPHealth = true;
        internal static volatile bool ESPName = true;
        internal static volatile bool ESPDistance = true;
        internal static volatile bool ESPWeapon = true;
        internal static volatile bool ESPHeadDot = true;
        internal static volatile bool ShowHudBadge = true;

        // Filters & adjustable tuning
        internal static volatile bool IgnoreKnocked = false;
        internal static volatile bool IgnoreBots = false;
        internal static float ESPMaxDistance = 400f;
        internal static float BoxThickness = 1.5f;
        internal static float SkeletonThickness = 1.2f;
        internal static float LineThickness = 1.0f;
        internal static float FontSize = 8.5f;
        internal static int BoxFillAlpha = 35;
        internal static int OverlaySleepMs = 8;

        // Colors
        internal static Color BoxColor = Color.FromArgb(248, 113, 113);
        internal static Color BotColor = Color.FromArgb(56, 189, 248);
        internal static Color KnockedColor = Color.FromArgb(250, 204, 21);
        internal static Color SkeletonColor = Color.FromArgb(226, 232, 240);
        internal static Color LineColor = Color.FromArgb(180, 255, 255, 255);
        internal static Color TextColor = Color.White;

        internal static void ResetDefaults()
        {
            EnableESP = true;
            ESPBox = true;
            BoxStyle = EspBoxStyle.Corner;
            ESPLine = true;
            LineOrigin = EspLineOrigin.Top;
            ESPSkeleton = true;
            ESPHealth = true;
            ESPName = true;
            ESPDistance = true;
            ESPWeapon = true;
            ESPHeadDot = true;
            ShowHudBadge = true;
            IgnoreKnocked = false;
            IgnoreBots = false;
            ESPMaxDistance = 400f;
            BoxThickness = 1.5f;
            SkeletonThickness = 1.2f;
            LineThickness = 1.0f;
            FontSize = 8.5f;
            BoxFillAlpha = 35;
            OverlaySleepMs = 8;
            BoxColor = Color.FromArgb(248, 113, 113);
            BotColor = Color.FromArgb(56, 189, 248);
            KnockedColor = Color.FromArgb(250, 204, 21);
            SkeletonColor = Color.FromArgb(226, 232, 240);
            LineColor = Color.FromArgb(180, 255, 255, 255);
            TextColor = Color.White;
        }
    }
}
