using MudBlazor;

namespace Hephaestus.Orchestrator.Web;

public static class HephaestusTheme
{
    private static readonly string[] Sans = ["Inter", "system-ui", "-apple-system", "Segoe UI", "sans-serif"];

    public static readonly MudTheme Theme = new()
    {
        PaletteDark = new PaletteDark
        {
            Primary = "#ff6b2c",
            PrimaryContrastText = "#160b05",
            Secondary = "#ffb547",
            Info = "#4ea1ff",
            Success = "#3fb950",
            Error = "#f85149",
            Warning = "#d29922",
            Background = "#0f1115",
            Surface = "#161a20",
            DrawerBackground = "#12151a",
            DrawerText = "#e6e8eb",
            DrawerIcon = "#8b93a1",
            AppbarBackground = "#0f1115",
            AppbarText = "#e6e8eb",
            TextPrimary = "#e6e8eb",
            TextSecondary = "#8b93a1",
            TextDisabled = "#5a616d",
            ActionDefault = "#8b93a1",
            LinesDefault = "#262b33",
            LinesInputs = "#333944",
            Divider = "#262b33",
            TableLines = "#262b33",
            TableHover = "#1c2129",
            OverlayDark = "rgba(5,6,8,0.7)"
        },
        PaletteLight = new PaletteLight
        {
            Primary = "#e8590c",
            Secondary = "#c27c0e",
            Info = "#1f6feb",
            Success = "#1a7f37",
            Error = "#cf222e",
            Warning = "#9a6700",
            Background = "#f6f7f9",
            Surface = "#ffffff",
            DrawerBackground = "#fbfbfc",
            AppbarBackground = "#ffffff",
            AppbarText = "#1f2328",
            TextPrimary = "#1f2328",
            TextSecondary = "#656d76",
            LinesDefault = "#e4e7eb",
            Divider = "#e4e7eb",
            TableLines = "#e4e7eb",
            TableHover = "#f3f4f6"
        },
        Typography = new Typography
        {
            Default = new DefaultTypography { FontFamily = Sans },
            H5 = new H5Typography { FontFamily = Sans, FontWeight = "650", LetterSpacing = "-0.01em" },
            H6 = new H6Typography { FontFamily = Sans, FontWeight = "600" },
            Button = new ButtonTypography { FontFamily = Sans, FontWeight = "600", TextTransform = "none" },
            Overline = new OverlineTypography { FontFamily = Sans, FontWeight = "600", LetterSpacing = "0.12em" }
        },
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "6px",
            AppbarHeight = "52px"
        }
    };
}
