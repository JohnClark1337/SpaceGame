using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Color = Microsoft.Xna.Framework.Color;
using Rectangle = Microsoft.Xna.Framework.Rectangle;

namespace SpaceGame.Drawing;

/// <summary>
/// A disposable CRT panel. Construct it with <see cref="CockpitPanelRenderer.Begin"/>,
/// draw dialog content inside <see cref="Content"/>, then dispose it to apply the
/// scanline/tracking overlay and redraw the footer.
/// </summary>
public readonly struct CockpitPanel : System.IDisposable
{
    private readonly SpriteBatch _spriteBatch;
    private readonly Texture2D _pixel;
    private readonly SpriteFont _font;
    private readonly Rectangle _screen;
    private readonly string? _footer;
    private readonly int _titleBarHeight;
    private readonly int _footerHeight;

    public Rectangle Bounds { get; }
    public Rectangle Content { get; }
    public Rectangle TabBar { get; }
    public int TitleBarHeight => _titleBarHeight;

    public CockpitPanel(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        SpriteFont font,
        Rectangle screen,
        Rectangle content,
        Rectangle tabBar,
        string? footer,
        int titleBarHeight,
        int footerHeight)
    {
        _spriteBatch = spriteBatch;
        _pixel = pixel;
        _font = font;
        _screen = screen;
        _footer = footer;
        _titleBarHeight = titleBarHeight;
        _footerHeight = footerHeight;
        Bounds = screen;
        Content = content;
        TabBar = tabBar;
    }

    public void Dispose() =>
        CockpitPanelRenderer.DrawScreenOverlay(
            _spriteBatch, _pixel, _font, _screen, _footer, _titleBarHeight, _footerHeight);
}

/// <summary>
/// Shared silver cockpit frame + blue CRT screen renderer for menus and dialogs.
/// Fake instrument controls are driven deterministically from GameTime so they
/// move at slow, stable, varied speeds without needing mutable per-screen state.
/// </summary>
public static class CockpitPanelRenderer
{
    // The game draws with BlendState.AlphaBlend (One / InverseSourceAlpha), so any
    // colour with alpha below 255 must have its RGB premultiplied. Use A(...) for
    // translucent colours; raw Color(r, g, b) is only for opaque fills.
    private static Color A(int r, int g, int b, int a)
    {
        a = Math.Clamp(a, 0, 255);
        float f = a / 255f;
        return new Color(
            (byte)Math.Clamp((int)MathF.Round(r * f), 0, 255),
            (byte)Math.Clamp((int)MathF.Round(g * f), 0, 255),
            (byte)Math.Clamp((int)MathF.Round(b * f), 0, 255),
            (byte)a);
    }

    private static readonly Color BackgroundDim = A(2, 6, 18, 214);
    private static readonly Color SilverLight = new(238, 244, 255);
    private static readonly Color Silver = new(146, 158, 183);
    private static readonly Color SilverDark = new(72, 83, 106);
    private static readonly Color SilverShadow = new(27, 33, 47);
    private static readonly Color Bezel = new(105, 118, 145);
    private static readonly Color ScreenFill = new(11, 27, 75);
    private static readonly Color ScreenTop = new(23, 46, 120);
    private static readonly Color ScreenLine = new(116, 154, 255);
    private static readonly Color Cyan = new(103, 241, 255);
    private static readonly Color Yellow = new(242, 211, 74);
    private static readonly Color Lime = new(139, 240, 122);
    private static readonly Color Orange = new(255, 152, 102);
    private static readonly Color MutedBlue = new(101, 135, 207);
    private static readonly Color DimBlue = new(52, 87, 171);
    private static readonly Color PaleBlue = new(143, 183, 255);
    private static readonly Color Ink = new(10, 20, 56);

    // CRT texture lines are 70% transparent. Their colours stay close to the
    // screen fill so they remain barely visible rather than reading as grid art.
    private const int CrtLineAlpha = 76;
    private static readonly Color ScanlineDark = A(8, 22, 62, CrtLineAlpha);
    private static readonly Color ScanlineAccent = A(26, 50, 112, CrtLineAlpha);
    private static readonly Color GridLine = A(28, 50, 108, CrtLineAlpha);
    private static readonly Color TrackingGlow = A(34, 60, 125, CrtLineAlpha);

    private const int ScreenCornerRadius = 18;

    private static readonly Color[] MetalBands =
    {
        new(238, 244, 255),
        new(205, 215, 232),
        new(160, 172, 196),
        new(112, 125, 151),
        new(78, 90, 114),
        new(105, 118, 145),
        new(154, 166, 190),
        new(216, 226, 242)
    };

    public static CockpitPanel Begin(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        SpriteFont font,
        SpriteFont titleFont,
        GameTime gameTime,
        string title,
        int screenW,
        int screenH,
        int panelW,
        int panelH,
        string? footer = null,
        int titleBarH = 64,
        int padding = 20,
        int footerH = 44,
        int tabBarH = 0)
    {
        panelW = Math.Max(320, Math.Min(panelW, screenW - 24));
        panelH = Math.Max(220, Math.Min(panelH, screenH - 24));
        titleBarH = Math.Clamp(titleBarH, 42, Math.Max(42, panelH / 3));
        footerH = Math.Clamp(footerH, 28, Math.Max(28, panelH / 5));
        tabBarH = Math.Clamp(tabBarH, 0, Math.Max(0, panelH / 3));

        int px = (screenW - panelW) / 2;
        int py = (screenH - panelH) / 2;
        var screen = new Rectangle(px, py, panelW, panelH);

        float t = (float)gameTime.TotalGameTime.TotalSeconds;

        int tabTop = screen.Y + titleBarH;
        var tabBar = new Rectangle(
            screen.X + padding,
            tabTop + 8,
            Math.Max(0, screen.Width - padding * 2),
            Math.Max(0, tabBarH - 14));

        int contentTop = tabTop + tabBarH + 14;
        int contentBottom = screen.Bottom - footerH - 18;
        int contentHeight = Math.Max(0, contentBottom - contentTop);
        var content = new Rectangle(
            screen.X + padding,
            contentTop,
            Math.Max(0, screen.Width - padding * 2),
            contentHeight);

        DrawBackground(spriteBatch, pixel, screenW, screenH);
        DrawCockpitSurround(spriteBatch, pixel, screenW, screenH, screen, t, title);
        DrawSilverBezel(spriteBatch, pixel, screen);
        DrawCrtBase(spriteBatch, pixel, screen, titleBarH);
        DrawTitle(spriteBatch, pixel, titleFont, title, screen, titleBarH, padding);

        if (tabBarH > 0)
            DrawTabStrip(spriteBatch, pixel, screen, titleBarH, tabBarH);

        if (contentHeight > 0)
            DrawContentWell(spriteBatch, pixel, content);

        DrawCornerCuts(spriteBatch, pixel, screen);

        return new CockpitPanel(
            spriteBatch, pixel, font, screen, content, tabBar, footer, titleBarH, footerH);
    }

    public static void DrawScreenOverlay(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        SpriteFont font,
        Rectangle screen,
        string? footer,
        int titleBarHeight,
        int footerHeight)
    {
        // Horizontal scanlines and a few brighter tracking bands over the whole CRT.
        for (int y = screen.Y + 2; y < screen.Bottom - 2; y += 4)
        {
            int inset = RoundedInset(y - screen.Y, screen.Height, ScreenCornerRadius) + 1;
            int width = screen.Width - inset * 2;
            if (width <= 0) continue;

            Color lineColor = ((y - screen.Y) % 12 == 0)
                ? ScanlineAccent
                : ScanlineDark;
            spriteBatch.Draw(pixel, new Rectangle(screen.X + inset, y, width, 1), lineColor);
        }

        int[] bands = { 118, 246, 398, 512 };
        foreach (int offset in bands)
        {
            int y = screen.Y + offset;
            if (y < screen.Y + 8 || y >= screen.Bottom - 8) continue;

            int inset = RoundedInset(y - screen.Y, screen.Height, ScreenCornerRadius) + 2;
            int width = screen.Width - inset * 2;
            if (width <= 0) continue;

            spriteBatch.Draw(pixel, new Rectangle(screen.X + inset, y, width, 1), TrackingGlow);
            spriteBatch.Draw(pixel, new Rectangle(screen.X + inset, y + 2, width, 2), ScanlineDark);
        }

        // Redraw divider and footer so they stay crisp above the CRT texture.
        int dividerY = screen.Y + titleBarHeight;
        spriteBatch.Draw(pixel, new Rectangle(screen.X + 2, dividerY, screen.Width - 4, 2), ScreenLine);
        spriteBatch.Draw(pixel, new Rectangle(screen.X + 2, dividerY + 2, screen.Width - 4, 1), new Color(32, 60, 140));

        int footerY = screen.Bottom - footerHeight;
        spriteBatch.Draw(pixel, new Rectangle(screen.X + 2, footerY, screen.Width - 4, 1), A(41, 71, 143, 210));
        spriteBatch.Draw(pixel, new Rectangle(screen.X + 2, footerY + 1, screen.Width - 4, 1), A(5, 10, 32, 170));
        spriteBatch.Draw(pixel, new Rectangle(screen.X + 2, footerY + 2, screen.Width - 4, footerHeight - 2),
            A(10, 19, 56, 90));

        if (!string.IsNullOrWhiteSpace(footer))
        {
            // Small status "chip" icon, like the mockup's footer prompt.
            int iconX = screen.X + 20;
            int iconY = screen.Bottom - 26;
            spriteBatch.Draw(pixel, new Rectangle(iconX, iconY, 9, 9), A(103, 241, 255, 220));
            spriteBatch.Draw(pixel, new Rectangle(iconX + 2, iconY + 2, 5, 5), A(8, 20, 58, 255));
            spriteBatch.Draw(pixel, new Rectangle(iconX + 3, iconY + 3, 3, 3), A(103, 241, 255, 200));

            DrawUtils.DrawSpacedText(spriteBatch, font, footer,
                screen.X + 36, screen.Bottom - 28, A(143, 183, 255, 235));

            string code = "SYS-01";
            var codeSize = font.MeasureString(code);
            var footerSize = font.MeasureString(footer);
            if (screen.X + 36 + footerSize.X + 40 < screen.Right - codeSize.X - 20)
            {
                DrawUtils.DrawSpacedText(spriteBatch, font, code,
                    screen.Right - codeSize.X - 20, screen.Bottom - 28,
                    A(71, 105, 182, 190));
            }
        }

        // Blocky rounded corners hide the square fill at the CRT edges.
        DrawCornerCuts(spriteBatch, pixel, screen);
    }

    public static void DrawTabs(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        SpriteFont font,
        Rectangle tabBar,
        string[] tabs,
        int selected)
    {
        if (tabs.Length == 0 || tabBar.Width <= 0 || tabBar.Height <= 0) return;

        int gap = 8;
        int textPad = 18;
        var labels = new string[tabs.Length];
        var widths = new int[tabs.Length];
        int totalW = gap * (tabs.Length - 1);

        for (int i = 0; i < tabs.Length; i++)
        {
            labels[i] = "[ " + tabs[i].ToUpperInvariant() + " ]";
            widths[i] = Math.Max(84, (int)font.MeasureString(labels[i]).X + textPad * 2);
            totalW += widths[i];
        }

        if (totalW > tabBar.Width)
        {
            int each = Math.Max(60, (tabBar.Width - gap * (tabs.Length - 1)) / tabs.Length);
            for (int i = 0; i < widths.Length; i++) widths[i] = each;
        }

        int h = Math.Min(tabBar.Height, 34);
        int y = tabBar.Y + (tabBar.Height - h) / 2;
        int x = tabBar.X;

        for (int i = 0; i < tabs.Length; i++)
        {
            var r = new Rectangle(x, y, widths[i], h);
            bool active = i == selected;

            if (active)
            {
                spriteBatch.Draw(pixel, r, Yellow);
                spriteBatch.Draw(pixel, new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, 3), Color.White * 0.55f);
                spriteBatch.Draw(pixel, new Rectangle(r.X + 3, r.Bottom - 5, r.Width - 6, 3), A(138, 108, 0, 170));
                DrawUtils.DrawRect(spriteBatch, pixel, r.X, r.Y, r.Width, r.Height, new Color(255, 240, 166));
            }
            else
            {
                spriteBatch.Draw(pixel, r, A(10, 23, 67, 240));
                spriteBatch.Draw(pixel, new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, 2), A(143, 183, 255, 42));
                DrawUtils.DrawRect(spriteBatch, pixel, r.X, r.Y, r.Width, r.Height, new Color(71, 105, 182));
            }

            Color textColor = active ? Ink : MutedBlue;
            var labelSize = font.MeasureString(labels[i]);
            DrawUtils.DrawSpacedText(
                spriteBatch, font, labels[i],
                r.X + (r.Width - labelSize.X) / 2f,
                r.Y + (r.Height - font.LineSpacing) / 2f,
                textColor);

            x += widths[i] + gap;
        }
    }

    public static void DrawTableHeader(SpriteBatch spriteBatch, Texture2D pixel, Rectangle r)
    {
        if (r.Width <= 0 || r.Height <= 0) return;
        spriteBatch.Draw(pixel, r, A(27, 58, 142, 225));
        spriteBatch.Draw(pixel, new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, 2), A(143, 183, 255, 80));
        spriteBatch.Draw(pixel, new Rectangle(r.X + 1, r.Bottom - 2, r.Width - 2, 1), A(103, 241, 255, 110));
        DrawUtils.DrawRect(spriteBatch, pixel, r.X, r.Y, r.Width, r.Height, A(78, 122, 218, 160));
    }

    public static void DrawRowBackground(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Rectangle r,
        bool selected,
        bool alternate)
    {
        if (r.Width <= 0 || r.Height <= 0) return;

        if (selected)
        {
            spriteBatch.Draw(pixel, r, A(37, 75, 166, 240));
            spriteBatch.Draw(pixel, new Rectangle(r.X, r.Y, 5, r.Height), Yellow);
            spriteBatch.Draw(pixel, new Rectangle(r.X + 6, r.Y + 1, r.Width - 7, 1), A(143, 183, 255, 80));
            DrawUtils.DrawRect(spriteBatch, pixel, r.X, r.Y, r.Width, r.Height, Yellow);
        }
        else if (alternate)
        {
            spriteBatch.Draw(pixel, r, A(95, 134, 220, 20));
        }
    }

    private static void DrawBackground(SpriteBatch spriteBatch, Texture2D pixel, int screenW, int screenH)
    {
        spriteBatch.Draw(pixel, new Rectangle(0, 0, screenW, screenH), BackgroundDim);

        // Major / minor blueprint grid, kept dark so the silver consoles and CRT pop.
        for (int x = 0; x < screenW; x += 16)
        {
            bool major = x % 32 == 0;
            Color c = major ? A(52, 87, 175, 82) : A(29, 54, 121, 46);
            spriteBatch.Draw(pixel, new Rectangle(x, 0, 1, screenH), c);
        }
        for (int y = 0; y < screenH; y += 16)
        {
            bool major = y % 32 == 0;
            Color c = major ? A(52, 87, 175, 82) : A(29, 54, 121, 46);
            spriteBatch.Draw(pixel, new Rectangle(0, y, screenW, 1), c);
        }

        for (int y = 8; y < screenH; y += 16)
        {
            for (int x = (y / 16 % 2) * 8; x < screenW; x += 16)
                spriteBatch.Draw(pixel, new Rectangle(x, y, 2, 2), A(143, 183, 255, 22));
        }

        // C64-style colour rails.
        spriteBatch.Draw(pixel, new Rectangle(0, 0, screenW, 5), A(103, 241, 255, 200));
        spriteBatch.Draw(pixel, new Rectangle(0, 5, screenW, 3), A(242, 211, 74, 190));
        spriteBatch.Draw(pixel, new Rectangle(0, screenH - 8, screenW, 3), A(139, 240, 122, 170));
        spriteBatch.Draw(pixel, new Rectangle(0, screenH - 5, screenW, 5), A(103, 241, 255, 180));

        DrawCornerBrace(spriteBatch, pixel, 0, 0, 74, 8, false, false);
        DrawCornerBrace(spriteBatch, pixel, screenW - 74, 0, 74, 8, true, false);
        DrawCornerBrace(spriteBatch, pixel, 0, screenH - 74, 74, 8, false, true);
        DrawCornerBrace(spriteBatch, pixel, screenW - 74, screenH - 74, 74, 8, true, true);
    }

    private static void DrawCornerBrace(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        int x,
        int y,
        int length,
        int thickness,
        bool right,
        bool bottom)
    {
        var fill = A(10, 19, 56, 235);
        var edge = A(111, 142, 224, 210);
        int horizontalX = x;
        int verticalX = right ? x + length - thickness : x;

        spriteBatch.Draw(pixel, new Rectangle(horizontalX, y, length, thickness), fill);
        spriteBatch.Draw(pixel, new Rectangle(verticalX, y, thickness, length), fill);
        spriteBatch.Draw(pixel, new Rectangle(horizontalX, y, length, 2), edge);
        spriteBatch.Draw(pixel, new Rectangle(verticalX, y, 2, length), edge);

        if (bottom)
        {
            spriteBatch.Draw(pixel, new Rectangle(horizontalX, y + length - 2, length, 2), edge);
            spriteBatch.Draw(pixel, new Rectangle(verticalX + 2, y, thickness - 2, length), fill);
        }
    }

    private static void DrawCockpitSurround(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        int screenW,
        int screenH,
        Rectangle screen,
        float t,
        string seed)
    {
        int sideW = Math.Clamp((screenW - screen.Width) / 2 - 22, 0, 190);
        int topH = Math.Clamp(screen.Y - 10, 0, 52);
        int bottomH = Math.Clamp(screenH - screen.Bottom - 10, 0, 52);

        if (topH >= 22)
        {
            var top = new Rectangle(14, 8, screenW - 28, topH - 6);
            DrawMetalPanel(spriteBatch, pixel, top);
            DrawHeaderDetails(spriteBatch, pixel, top, t, seed, false);
        }

        if (bottomH >= 22)
        {
            var bottom = new Rectangle(14, screenH - bottomH + 2, screenW - 28, bottomH - 8);
            DrawMetalPanel(spriteBatch, pixel, bottom);
            DrawHeaderDetails(spriteBatch, pixel, bottom, t, seed, true);
        }

        if (sideW >= 74)
        {
            int consoleY = Math.Max(64, screen.Y - 6);
            int consoleH = Math.Min(screen.Height + 12, screenH - consoleY - 58);
            if (consoleH > 160)
            {
                DrawSideConsole(spriteBatch, pixel, new Rectangle(14, consoleY, sideW - 14, consoleH), t, seed + "-L", false);
                DrawSideConsole(spriteBatch, pixel, new Rectangle(screenW - sideW, consoleY, sideW - 14, consoleH), t, seed + "-R", true);

                // Panel seams running from the consoles toward the CRT bezel.
                for (int i = 0; i < 4; i++)
                {
                    int y = consoleY + 28 + i * (consoleH - 56) / 4;
                    DrawUtils.DrawLine(spriteBatch, pixel, 14 + sideW - 14, y, screen.X - 14, y, A(166, 180, 208, 150));
                    DrawUtils.DrawLine(spriteBatch, pixel, screen.Right + 14, y, screenW - sideW, y, A(166, 180, 208, 150));
                }
            }
        }
    }

    private static void DrawHeaderDetails(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Rectangle r,
        float t,
        string seed,
        bool bottom)
    {
        int pad = 9;
        int h = Math.Max(8, r.Height - pad * 2);

        if (bottom)
        {
            int switchW = Math.Min(24, Math.Max(14, r.Width / 34));
            int switchH = Math.Max(10, Math.Min(h, 30));
            for (int i = 0; i < 4; i++)
                DrawSwitch(spriteBatch, pixel, r.X + pad + i * (switchW + 10), r.Y + (r.Height - switchH) / 2, switchW, switchH, i);

            int stripX = r.X + pad + 4 * (switchW + 10) + 14;
            int stripW = Math.Min(340, Math.Max(80, r.Right - stripX - 180));
            if (stripW > 60)
                DrawDataStrip(spriteBatch, pixel, new Rectangle(stripX, r.Y + pad + 2, stripW, Math.Max(8, h - 4)), t, seed, 2);

            int lampX = r.Right - 128;
            int lampY = r.Y + (r.Height - 10) / 2;
            DrawStatusLamp(spriteBatch, pixel, lampX, lampY, Cyan);
            DrawStatusLamp(spriteBatch, pixel, lampX + 18, lampY, Lime);
            DrawStatusLamp(spriteBatch, pixel, lampX + 36, lampY, Yellow);
            DrawStatusLamp(spriteBatch, pixel, lampX + 54, lampY, Orange);
        }
        else
        {
            int leftW = Math.Min(360, Math.Max(140, r.Width / 3));
            DrawDataStrip(spriteBatch, pixel, new Rectangle(r.X + pad, r.Y + pad, leftW, h), t, seed, 0);

            int centerW = Math.Min(420, Math.Max(160, r.Width / 3));
            int centerX = r.X + (r.Width - centerW) / 2;
            if (centerX > r.X + leftW + 30)
                DrawDataStrip(spriteBatch, pixel, new Rectangle(centerX, r.Y + pad, centerW, h), t, seed, 1);

            int lampX = r.Right - 128;
            int lampY = r.Y + (r.Height - 10) / 2;
            DrawStatusLamp(spriteBatch, pixel, lampX, lampY, Lime);
            DrawStatusLamp(spriteBatch, pixel, lampX + 18, lampY, Cyan);
            DrawStatusLamp(spriteBatch, pixel, lampX + 36, lampY, Yellow);
            DrawStatusLamp(spriteBatch, pixel, lampX + 54, lampY, Orange);
        }
    }

    private static void DrawSideConsole(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Rectangle r,
        float t,
        string seed,
        bool mirror)
    {
        DrawMetalPanel(spriteBatch, pixel, r);

        int pad = 8;
        int y = r.Y + pad;
        DrawDataStrip(spriteBatch, pixel, new Rectangle(r.X + pad, y, r.Width - pad * 2, 14), t, seed, 0);
        y += 24;

        int knobCols = r.Width >= 118 ? 2 : 1;
        int knobCount = Math.Clamp(r.Height / 230, 1, 3);
        int knobR = Math.Clamp(r.Width / 6, 10, 18);
        int knobRows = (knobCount + knobCols - 1) / knobCols;
        float cellW = (r.Width - pad * 2) / (float)knobCols;

        for (int i = 0; i < knobCount; i++)
        {
            int col = i % knobCols;
            int row = i / knobCols;
            float cx = r.X + pad + cellW * (col + 0.5f);
            float cy = y + knobR + row * (knobR * 2 + 16);
            if (cx - knobR < r.X + pad || cx + knobR > r.Right - pad) continue;
            if (cy + knobR > r.Bottom - 76) continue;

            float speed = 0.055f + Rand(seed, i, 1) * 0.13f;
            float phase = Rand(seed, i, 2) * MathF.PI * 2f;
            float angle = MathF.Sin(t * speed * MathF.PI * 2f + phase) * 2.1f - MathF.PI / 2f;
            DrawKnob(spriteBatch, pixel, cx, cy, knobR, angle);
        }

        y += knobRows * (knobR * 2 + 16) + 8;

        int meterH = Math.Clamp(r.Height / 7, 56, 88);
        if (y + meterH < r.Bottom - 132)
        {
            DrawMeterBank(spriteBatch, pixel, new Rectangle(r.X + pad, y, r.Width - pad * 2, meterH), t, seed);
            y += meterH + 8;
        }

        int keyH = Math.Clamp(r.Height / 3, 72, 132);
        if (y + keyH < r.Bottom - 92)
        {
            DrawKeyMatrix(spriteBatch, pixel, new Rectangle(r.X + pad, y, r.Width - pad * 2, keyH), t, seed);
            y += keyH + 8;
        }

        if (y + 8 < r.Bottom - 80)
        {
            DrawWarningStripe(spriteBatch, pixel, new Rectangle(r.X + pad, y, r.Width - pad * 2, 8));
            y += 12;
        }

        int switchH = Math.Min(46, r.Bottom - 72 - y);
        if (switchH > 30)
        {
            DrawSwitchBank(spriteBatch, pixel, new Rectangle(r.X + pad, y, r.Width - pad * 2, switchH), t, seed);
            y += switchH + 6;
        }

        int ventH = r.Bottom - 70 - y;
        if (ventH > 24)
            DrawVent(spriteBatch, pixel, new Rectangle(r.X + pad, y, r.Width - pad * 2, ventH));

        int barY = r.Bottom - 62;
        for (int i = 0; i < 3; i++)
        {
            var bar = new Rectangle(r.X + 10, barY + i * 16, r.Width - 20, 10);
            float speed = 0.07f + Rand(seed, i, 3) * 0.16f;
            float phase = Rand(seed, i, 4) * MathF.PI * 2f;
            float fill = 0.16f + 0.76f * (0.5f + 0.5f * MathF.Sin(t * speed * MathF.PI * 2f + phase));
            Color c = i == 0 ? Cyan : (i == 1 ? Yellow : Lime);
            DrawBar(spriteBatch, pixel, bar, fill, c);
        }

        DrawRivet(spriteBatch, pixel, r.X + 5, r.Y + 5);
        DrawRivet(spriteBatch, pixel, r.Right - 11, r.Y + 5);
        DrawRivet(spriteBatch, pixel, r.X + 5, r.Bottom - 11);
        DrawRivet(spriteBatch, pixel, r.Right - 11, r.Bottom - 11);

        for (int i = 0; i < 3; i++)
        {
            Color c = i == 0 ? Lime : (i == 1 ? Yellow : Orange);
            spriteBatch.Draw(pixel, new Rectangle(r.X + 12 + i * 12, r.Bottom - 20, 7, 7), c);
        }

        if (mirror)
            spriteBatch.Draw(pixel, new Rectangle(r.X + 8, r.Y + 30, r.Width - 16, 3), A(242, 211, 74, 150));
    }

    private static void DrawMetalPanel(SpriteBatch spriteBatch, Texture2D pixel, Rectangle r)
    {
        for (int i = 0; i < MetalBands.Length; i++)
        {
            int y0 = r.Y + i * r.Height / MetalBands.Length;
            int y1 = r.Y + (i + 1) * r.Height / MetalBands.Length;
            spriteBatch.Draw(pixel, new Rectangle(r.X, y0, r.Width, y1 - y0), MetalBands[i]);
        }

        for (int y = r.Y; y < r.Bottom; y += 3)
        {
            Color c = ((y - r.Y) % 6 == 0)
                ? A(255, 255, 255, 24)
                : A(0, 0, 0, 26);
            spriteBatch.Draw(pixel, new Rectangle(r.X, y, r.Width, 1), c);
        }

        spriteBatch.Draw(pixel, new Rectangle(r.X, r.Y, r.Width, 2), SilverLight);
        spriteBatch.Draw(pixel, new Rectangle(r.X, r.Y, 2, r.Height), SilverLight);
        spriteBatch.Draw(pixel, new Rectangle(r.X, r.Bottom - 2, r.Width, 2), SilverShadow);
        spriteBatch.Draw(pixel, new Rectangle(r.Right - 2, r.Y, 2, r.Height), SilverShadow);
        DrawUtils.DrawRect(spriteBatch, pixel, r.X, r.Y, r.Width, r.Height, Bezel);
    }

    private static void DrawSilverBezel(SpriteBatch spriteBatch, Texture2D pixel, Rectangle screen)
    {
        FillRoundedRect(spriteBatch, pixel, Inflate(screen, 14), 30, new Color(3, 7, 20) * 0.88f);
        FillRoundedRect(spriteBatch, pixel, Inflate(screen, 12), 28, new Color(43, 51, 70));
        FillRoundedRect(spriteBatch, pixel, Inflate(screen, 10), 26, new Color(200, 210, 230));
        FillRoundedRect(spriteBatch, pixel, Inflate(screen, 8), 24, Bezel);
        FillRoundedRect(spriteBatch, pixel, Inflate(screen, 6), 22, new Color(12, 22, 52));

        var brushed = Inflate(screen, 12);
        for (int y = brushed.Y; y < brushed.Bottom; y += 3)
        {
            Color c = ((y - brushed.Y) % 6 == 0)
                ? A(255, 255, 255, 34)
                : A(0, 0, 0, 34);
            spriteBatch.Draw(pixel, new Rectangle(brushed.X, y, brushed.Width, 1), c);
        }

        // Chrome edge highlights and shadow.
        spriteBatch.Draw(pixel, new Rectangle(screen.X - 10, screen.Y - 10, screen.Width + 20, 2), A(255, 255, 255, 150));
        spriteBatch.Draw(pixel, new Rectangle(screen.X - 10, screen.Y - 10, 2, screen.Height + 20), A(255, 255, 255, 120));
        spriteBatch.Draw(pixel, new Rectangle(screen.X - 10, screen.Bottom + 8, screen.Width + 20, 2), A(0, 0, 0, 170));
        spriteBatch.Draw(pixel, new Rectangle(screen.Right + 8, screen.Y - 10, 2, screen.Height + 20), A(0, 0, 0, 160));

        DrawRivet(spriteBatch, pixel, screen.X - 12, screen.Y - 12);
        DrawRivet(spriteBatch, pixel, screen.Right + 4, screen.Y - 12);
        DrawRivet(spriteBatch, pixel, screen.X - 12, screen.Bottom + 4);
        DrawRivet(spriteBatch, pixel, screen.Right + 4, screen.Bottom + 4);
    }

    private static void DrawCrtBase(SpriteBatch spriteBatch, Texture2D pixel, Rectangle screen, int titleBarH)
    {
        // CRT glass gradient from a brighter top to a deep navy bottom.
        FillRoundedGradient(spriteBatch, pixel, screen, ScreenCornerRadius,
            new Color(19, 41, 110), new Color(8, 19, 58));

        // Server-room style grid and dither behind the content.
        for (int x = screen.X + 16; x < screen.Right - 8; x += 32)
            spriteBatch.Draw(pixel, new Rectangle(x, screen.Y + titleBarH + 4, 1, screen.Height - titleBarH - 8), GridLine);
        for (int y = screen.Y + titleBarH + 8; y < screen.Bottom - 8; y += 28)
            spriteBatch.Draw(pixel, new Rectangle(screen.X + 8, y, screen.Width - 16, 1), GridLine);

        // Title bar glass.
        FillRoundedGradient(
            spriteBatch, pixel,
            new Rectangle(screen.X, screen.Y, screen.Width, titleBarH),
            ScreenCornerRadius, new Color(34, 64, 154), ScreenTop,
            roundTop: true, roundBottom: false);

        spriteBatch.Draw(pixel, new Rectangle(screen.X + 3, screen.Y + 3, screen.Width - 6, 2), A(143, 183, 255, 110));
        spriteBatch.Draw(pixel, new Rectangle(screen.X + 2, screen.Y + titleBarH - 2, screen.Width - 4, 2), A(5, 10, 32, 170));
        spriteBatch.Draw(pixel, new Rectangle(screen.X + 2, screen.Y + titleBarH, screen.Width - 4, 2), ScreenLine);
    }

    private static void DrawTitle(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        SpriteFont titleFont,
        string title,
        Rectangle screen,
        int titleBarH,
        int padding)
    {
        // Pixel diamond marker, like the mockup's title bullet.
        int iconX = screen.X + padding;
        int iconCx = iconX + 8;
        int iconTop = screen.Y + (titleBarH - 14) / 2;
        int[] diamondRows = { 2, 4, 6, 8, 10, 12, 14, 14, 12, 10, 8, 6, 4, 2 };
        for (int row = 0; row < diamondRows.Length; row++)
        {
            int half = diamondRows[row] / 2;
            spriteBatch.Draw(pixel, new Rectangle(iconCx - half, iconTop + row, half * 2, 1), Cyan);
        }
        int[] diamondCut = { 2, 4, 6, 6, 4, 2 };
        for (int row = 0; row < diamondCut.Length; row++)
        {
            int half = diamondCut[row] / 2;
            spriteBatch.Draw(pixel, new Rectangle(iconCx - half, iconTop + 4 + row, half * 2, 1), new Color(10, 22, 62));
        }
        spriteBatch.Draw(pixel, new Rectangle(iconCx - 1, iconTop + 6, 2, 2), Yellow);

        string label = title.ToUpperInvariant();
        float titleX = screen.X + padding + 24;
        float titleY = screen.Y + Math.Max(2f, (titleBarH - titleFont.LineSpacing) / 2f);

        // Soft phosphor glow + crisp cyan face.
        DrawUtils.DrawSpacedText(spriteBatch, titleFont, label, titleX + 1, titleY + 1, A(24, 90, 150, 190));
        DrawUtils.DrawSpacedText(spriteBatch, titleFont, label, titleX, titleY, Cyan);
    }

    private static void DrawTabStrip(SpriteBatch spriteBatch, Texture2D pixel, Rectangle screen, int titleBarH, int tabBarH)
    {
        int y = screen.Y + titleBarH + 2;
        spriteBatch.Draw(pixel, new Rectangle(screen.X + 2, y, screen.Width - 4, tabBarH - 2), A(8, 20, 58, 150));
        spriteBatch.Draw(pixel, new Rectangle(screen.X + 2, y + tabBarH - 3, screen.Width - 4, 1), A(41, 71, 143, 180));
    }

    private static void DrawContentWell(SpriteBatch spriteBatch, Texture2D pixel, Rectangle content)
    {
        var well = Inflate(content, 8);
        if (well.Width < 28 || well.Height < 28) return;

        // Double-step blue panel: dark outer keyline, bright inner edge, gradient fill.
        FillRoundedRect(spriteBatch, pixel, well, 11, new Color(22, 48, 116));
        FillRoundedRect(spriteBatch, pixel, new Rectangle(well.X + 1, well.Y + 1, well.Width - 2, well.Height - 2),
            10, new Color(78, 122, 218));

        var inner = new Rectangle(well.X + 2, well.Y + 2, well.Width - 4, well.Height - 4);
        FillRoundedGradient(spriteBatch, pixel, inner, 9,
            new Color(24, 52, 124), new Color(11, 29, 82));

        // Top bevel highlight and inner glow line.
        FillRoundedRect(spriteBatch, pixel,
            new Rectangle(inner.X + 10, inner.Y, inner.Width - 20, 2), 1, A(143, 183, 255, 90));
        spriteBatch.Draw(pixel, new Rectangle(inner.X + 14, inner.Y + 3, inner.Width - 28, 1), A(103, 241, 255, 55));
        spriteBatch.Draw(pixel, new Rectangle(inner.X + 12, inner.Bottom - 2, inner.Width - 24, 2), A(5, 10, 32, 190));
    }

    private static void DrawCornerCuts(SpriteBatch spriteBatch, Texture2D pixel, Rectangle screen)
    {
        const int cut = 9;
        Color bezelColor = Bezel;
        spriteBatch.Draw(pixel, new Rectangle(screen.X, screen.Y, cut, cut), bezelColor);
        spriteBatch.Draw(pixel, new Rectangle(screen.Right - cut, screen.Y, cut, cut), bezelColor);
        spriteBatch.Draw(pixel, new Rectangle(screen.X, screen.Bottom - cut, cut, cut), bezelColor);
        spriteBatch.Draw(pixel, new Rectangle(screen.Right - cut, screen.Bottom - cut, cut, cut), bezelColor);
    }

    private static void DrawDataStrip(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Rectangle r,
        float t,
        string seed,
        int channel)
    {
        spriteBatch.Draw(pixel, r, A(8, 18, 45, 235));
        DrawUtils.DrawRect(spriteBatch, pixel, r.X, r.Y, r.Width, r.Height, new Color(63, 99, 189));

        float speed = 0.05f + Rand(seed, channel, 5) * 0.11f;
        float phase = Rand(seed, channel, 6) * MathF.PI * 2f;
        float wave = 0.5f + 0.5f * MathF.Sin(t * speed * MathF.PI * 2f + phase);
        int litW = Math.Max(2, (int)(r.Width * (0.2f + 0.72f * wave)));
        Color c = channel % 3 == 0 ? Cyan : (channel % 3 == 1 ? Yellow : Lime);
        int segW = Math.Max(4, r.Height - 6);
        int litEnd = Math.Min(r.Width - 4, litW);
        for (int sx = 2; sx < litEnd; sx += segW + 4)
        {
            int w = Math.Min(segW, litEnd - sx);
            if (w > 0)
                spriteBatch.Draw(pixel, new Rectangle(r.X + sx, r.Y + 3, w, r.Height - 6), c * 0.8f);
        }

        for (int x = r.X + 12; x < r.Right - 4; x += 18)
            spriteBatch.Draw(pixel, new Rectangle(x, r.Y + 2, 1, r.Height - 4), A(0, 0, 0, 80));
    }

    private static void DrawMeterBank(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Rectangle r,
        float t,
        string seed)
    {
        if (r.Width < 40 || r.Height < 30) return;
        spriteBatch.Draw(pixel, r, A(8, 18, 45, 235));
        DrawUtils.DrawRect(spriteBatch, pixel, r.X, r.Y, r.Width, r.Height, new Color(63, 99, 189));

        int pad = 8;
        int blockGap = 5;
        int blockW = Math.Max(8, (r.Width - pad * 2 - blockGap * 5) / 6);
        int blockH = Math.Min(14, Math.Max(8, (r.Height - 36) / 2));

        for (int i = 0; i < 6; i++)
        {
            bool lit = i < 3;
            Color c = i < 2 ? Lime : (i < 4 ? Yellow : new Color(42, 70, 142));
            var block = new Rectangle(r.X + pad + i * (blockW + blockGap), r.Y + pad, blockW, blockH);
            spriteBatch.Draw(pixel, block, lit ? c : new Color(42, 70, 142));
            spriteBatch.Draw(pixel, new Rectangle(block.X, block.Y, block.Width, 2),
                lit ? Color.White * 0.35f : A(143, 183, 255, 60));
            DrawUtils.DrawRect(spriteBatch, pixel, block.X, block.Y, block.Width, block.Height,
                lit ? c * 0.8f : new Color(63, 99, 189));
        }

        int barY = r.Y + pad + blockH + 10;
        for (int i = 0; i < 3; i++)
        {
            var bar = new Rectangle(r.X + pad, barY + i * 10, r.Width - pad * 2, 6);
            float speed = 0.06f + Rand(seed, i, 7) * 0.14f;
            float phase = Rand(seed, i, 8) * MathF.PI * 2f;
            float fill = 0.18f + 0.72f * (0.5f + 0.5f * MathF.Sin(t * speed * MathF.PI * 2f + phase));
            DrawBar(spriteBatch, pixel, bar, fill, i == 0 ? Cyan : (i == 1 ? Yellow : Orange));
        }
    }

    private static void DrawKeyMatrix(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Rectangle r,
        float t,
        string seed)
    {
        if (r.Width < 40 || r.Height < 40) return;
        spriteBatch.Draw(pixel, r, A(8, 18, 45, 235));
        DrawUtils.DrawRect(spriteBatch, pixel, r.X, r.Y, r.Width, r.Height, new Color(63, 99, 189));

        int pad = 7;
        int cols = 5;
        int rows = 5;
        int gap = 3;
        int keyW = Math.Max(6, (r.Width - pad * 2 - gap * (cols - 1)) / cols);
        int keyH = Math.Max(6, Math.Min(18, (r.Height - pad * 2 - 12 - gap * (rows - 1)) / rows));
        int startY = r.Y + pad;
        int frame = (int)(t * 0.25f);

        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < cols; col++)
            {
                int x = r.X + pad + col * (keyW + gap);
                int y = startY + row * (keyH + gap);
                if (x + keyW > r.Right - pad || y + keyH > r.Bottom - pad - 8) continue;

                bool lit = (row * 7 + col * 3 + frame) % 19 == 0;
                Color c = lit
                    ? (col % 3 == 0 ? Cyan : (col % 3 == 1 ? Yellow : Lime))
                    : new Color(23, 42, 102);
                var key = new Rectangle(x, y, keyW, keyH);
                spriteBatch.Draw(pixel, key, c);
                if (lit)
                    spriteBatch.Draw(pixel, new Rectangle(x, y, keyW, 2), Color.White * 0.4f);
                DrawUtils.DrawRect(spriteBatch, pixel, key.X, key.Y, key.Width, key.Height,
                    lit ? c * 0.75f : new Color(77, 113, 201));
            }
        }

        int stripY = r.Bottom - pad - 6;
        spriteBatch.Draw(pixel, new Rectangle(r.X + pad, stripY, r.Width - pad * 2, 5), new Color(10, 19, 56));
        spriteBatch.Draw(pixel, new Rectangle(r.X + pad, stripY, (int)((r.Width - pad * 2) * 0.65f), 5),
            A(103, 241, 255, 170));
    }

    private static void DrawSwitchBank(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Rectangle r,
        float t,
        string seed)
    {
        if (r.Width < 40 || r.Height < 24) return;
        spriteBatch.Draw(pixel, r, A(8, 18, 45, 235));
        DrawUtils.DrawRect(spriteBatch, pixel, r.X, r.Y, r.Width, r.Height, new Color(63, 99, 189));

        int pad = 8;
        int count = 3;
        int sw = Math.Min(26, Math.Max(12, (r.Width - pad * 2 - 12 * (count - 1)) / count));
        int sh = Math.Min(r.Height - 14, 40);
        int startX = r.X + pad;

        for (int i = 0; i < count; i++)
            DrawSwitch(spriteBatch, pixel, startX + i * (sw + 12), r.Y + (r.Height - sh) / 2, sw, sh, i);

        int stripY = r.Bottom - 7;
        spriteBatch.Draw(pixel, new Rectangle(r.X + pad, stripY, r.Width - pad * 2, 3), A(101, 135, 207, 170));
        spriteBatch.Draw(pixel, new Rectangle(r.X + pad, stripY, (int)((r.Width - pad * 2) * 0.6f), 3), A(52, 87, 175, 200));
    }

    private static void DrawSwitch(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        int x,
        int y,
        int w,
        int h,
        int index)
    {
        if (w < 8 || h < 12) return;
        spriteBatch.Draw(pixel, new Rectangle(x, y, w, h), new Color(8, 16, 50));
        DrawUtils.DrawRect(spriteBatch, pixel, x, y, w, h, new Color(107, 140, 228));

        int toggleH = Math.Max(5, h / 3);
        int toggleY = index % 2 == 0 ? y + 3 : y + h - toggleH - 3;
        Color toggle = index % 3 == 0 ? Yellow : (index % 3 == 1 ? Cyan : Lime);
        spriteBatch.Draw(pixel, new Rectangle(x + 3, toggleY, w - 6, toggleH), toggle);
        spriteBatch.Draw(pixel, new Rectangle(x + 3, toggleY, Math.Max(2, (w - 6) / 3), 2), Color.White * 0.55f);
    }

    private static void DrawWarningStripe(SpriteBatch spriteBatch, Texture2D pixel, Rectangle r)
    {
        if (r.Width <= 0 || r.Height <= 0) return;
        for (int x = r.X; x < r.Right; x += 12)
        {
            int w1 = Math.Min(6, r.Right - x);
            spriteBatch.Draw(pixel, new Rectangle(x, r.Y, w1, r.Height), A(242, 211, 74, 170));
            int w2 = Math.Min(6, r.Right - x - 6);
            if (w2 > 0)
                spriteBatch.Draw(pixel, new Rectangle(x + 6, r.Y, w2, r.Height), A(17, 27, 70, 220));
        }
        DrawUtils.DrawRect(spriteBatch, pixel, r.X, r.Y, r.Width, r.Height, new Color(63, 99, 189));
    }

    private static void DrawVent(SpriteBatch spriteBatch, Texture2D pixel, Rectangle r)
    {
        if (r.Width < 24 || r.Height < 16) return;
        spriteBatch.Draw(pixel, r, A(8, 18, 45, 235));
        DrawUtils.DrawRect(spriteBatch, pixel, r.X, r.Y, r.Width, r.Height, new Color(63, 99, 189));

        for (int y = r.Y + 5; y < r.Bottom - 4; y += 5)
        {
            spriteBatch.Draw(pixel, new Rectangle(r.X + 6, y, r.Width - 12, 2), new Color(5, 12, 38));
            spriteBatch.Draw(pixel, new Rectangle(r.X + 6, y + 2, r.Width - 12, 1), A(143, 183, 255, 45));
        }
    }

    private static void DrawStatusLamp(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        int x,
        int y,
        Color color)
    {
        spriteBatch.Draw(pixel, new Rectangle(x, y, 10, 10), SilverShadow);
        spriteBatch.Draw(pixel, new Rectangle(x + 1, y + 1, 8, 8), color);
        spriteBatch.Draw(pixel, new Rectangle(x + 2, y + 2, 3, 2), Color.White * 0.6f);
    }

    private static void DrawKnob(SpriteBatch spriteBatch, Texture2D pixel, float cx, float cy, float r, float angle)
    {
        DrawUtils.FillCircle(spriteBatch, pixel, cx, cy, r, SilverShadow);
        DrawUtils.DrawCircle(spriteBatch, pixel, cx, cy, r, SilverLight);
        DrawUtils.FillCircle(spriteBatch, pixel, cx, cy, r * 0.74f, Silver);
        DrawUtils.DrawCircle(spriteBatch, pixel, cx, cy, r * 0.74f, Bezel);

        // Gradient-like lower shading for a chunkier metal cap.
        DrawUtils.FillCircle(spriteBatch, pixel, cx, cy + r * 0.22f, r * 0.48f, SilverDark);
        DrawUtils.FillCircle(spriteBatch, pixel, cx, cy, r * 0.46f, Silver);

        float ix = cx + MathF.Cos(angle) * r * 0.62f;
        float iy = cy + MathF.Sin(angle) * r * 0.62f;
        DrawUtils.DrawLine(spriteBatch, pixel, cx, cy, ix, iy, Yellow);
        DrawUtils.FillCircle(spriteBatch, pixel, cx, cy, 2f, SilverShadow);
    }

    private static void DrawBar(SpriteBatch spriteBatch, Texture2D pixel, Rectangle r, float fill, Color c)
    {
        spriteBatch.Draw(pixel, r, A(10, 18, 42, 240));
        int innerW = (int)((r.Width - 4) * Math.Clamp(fill, 0f, 1f));
        if (innerW > 0)
        {
            spriteBatch.Draw(pixel, new Rectangle(r.X + 2, r.Y + 2, innerW, r.Height - 4), c * 0.85f);
            spriteBatch.Draw(pixel, new Rectangle(r.X + 2, r.Y + 2, innerW, Math.Max(1, (r.Height - 4) / 3)),
                Color.White * 0.25f);
        }

        DrawUtils.DrawRect(spriteBatch, pixel, r.X, r.Y, r.Width, r.Height, SilverDark);
        for (int x = r.X + 12; x < r.Right - 2; x += 12)
            spriteBatch.Draw(pixel, new Rectangle(x, r.Y + 2, 1, r.Height - 4), A(0, 0, 0, 80));
    }

    private static void DrawRivet(SpriteBatch spriteBatch, Texture2D pixel, int x, int y)
    {
        spriteBatch.Draw(pixel, new Rectangle(x, y, 8, 8), SilverShadow);
        spriteBatch.Draw(pixel, new Rectangle(x + 1, y + 1, 6, 6), SilverLight);
        spriteBatch.Draw(pixel, new Rectangle(x + 2, y + 2, 3, 2), Silver);
    }

    private static void FillRoundedGradient(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Rectangle r,
        int radius,
        Color top,
        Color bottom,
        bool roundTop = true,
        bool roundBottom = true)
    {
        if (r.Width <= 0 || r.Height <= 0) return;

        int maxRadius = Math.Min(r.Width, r.Height) / 2;
        int topRadius = roundTop ? Math.Clamp(radius, 0, maxRadius) : 0;
        int bottomRadius = roundBottom ? Math.Clamp(radius, 0, maxRadius) : 0;
        float denom = Math.Max(1, r.Height - 1);

        for (int dy = 0; dy < r.Height; dy++)
        {
            int inset = RowInset(dy, r.Height, topRadius, bottomRadius);
            int width = r.Width - inset * 2;
            if (width <= 0) continue;

            Color color = Color.Lerp(top, bottom, dy / denom);
            spriteBatch.Draw(pixel, new Rectangle(r.X + inset, r.Y + dy, width, 1), color);
        }
    }

    private static void FillRoundedRect(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Rectangle r,
        int radius,
        Color color,
        bool roundTop = true,
        bool roundBottom = true)
    {
        if (r.Width <= 0 || r.Height <= 0) return;

        int maxRadius = Math.Min(r.Width, r.Height) / 2;
        int topRadius = roundTop ? Math.Clamp(radius, 0, maxRadius) : 0;
        int bottomRadius = roundBottom ? Math.Clamp(radius, 0, maxRadius) : 0;

        for (int dy = 0; dy < r.Height; dy++)
        {
            int inset = RowInset(dy, r.Height, topRadius, bottomRadius);
            int width = r.Width - inset * 2;
            if (width > 0)
                spriteBatch.Draw(pixel, new Rectangle(r.X + inset, r.Y + dy, width, 1), color);
        }
    }

    private static int RoundedInset(int y, int height, int radius) =>
        RowInset(y, height, radius, radius);

    private static int RowInset(int dy, int height, int topRadius, int bottomRadius)
    {
        int top = topRadius > 0 ? CornerInset(dy, topRadius) : 0;
        int bottom = bottomRadius > 0 ? CornerInset(height - 1 - dy, bottomRadius) : 0;
        return Math.Max(top, bottom);
    }

    private static int CornerInset(int fromEdge, int radius)
    {
        if (radius <= 0 || fromEdge >= radius) return 0;

        float r = radius;
        float d = radius - fromEdge;
        return (int)MathF.Ceiling(radius - MathF.Sqrt(MathF.Max(0f, r * r - d * d)));
    }

    private static Rectangle Inflate(Rectangle r, int amount) =>
        new(r.X - amount, r.Y - amount, r.Width + amount * 2, r.Height + amount * 2);

    private static float Rand(string seed, int index, int salt)
    {
        unchecked
        {
            uint h = 2166136261;
            for (int i = 0; i < seed.Length; i++)
                h = (h ^ seed[i]) * 16777619;

            h ^= (uint)(index * 374761393 + salt * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xFFFF) / 65535f;
        }
    }
}
