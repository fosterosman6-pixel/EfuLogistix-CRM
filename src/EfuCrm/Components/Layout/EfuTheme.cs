using MudBlazor;

namespace EfuCrm.Components.Layout;

/// <summary>EfuLogistix brand: navy for authority, lime for the spark (from the brand kit tokens).</summary>
public static class EfuTheme
{
    public const string Navy = "#0A2253";
    public const string Navy700 = "#1E3A78";
    public const string Lime = "#A6D41C";
    public const string Lime600 = "#4D7300";
    public const string Lime100 = "#EEF8D2";
    public const string Surface100 = "#F3F5F9";
    public const string Ink = "#0F1B38";
    public const string Muted = "#566079";
    public const string Line = "#DCE1EA";
    public const string Warning = "#9A5B00";
    public const string Danger = "#B42318";

    public static readonly MudTheme Theme = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = Navy,
            PrimaryContrastText = "#FFFFFF",
            Secondary = Lime,
            SecondaryContrastText = Navy,
            Tertiary = Navy700,
            Info = Navy700,
            Success = Lime600,
            Warning = Warning,
            Error = Danger,
            Background = Surface100,
            Surface = "#FFFFFF",
            AppbarBackground = "#FFFFFF",
            AppbarText = Ink,
            DrawerBackground = Navy,
            DrawerText = "#C9D3E8",
            DrawerIcon = "#C9D3E8",
            TextPrimary = Ink,
            TextSecondary = Muted,
            LinesDefault = Line,
            TableLines = Line,
            Divider = Line,
            ActionDefault = Muted,
        },
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "12px",
            DrawerWidthLeft = "260px"
        }
    };
}
