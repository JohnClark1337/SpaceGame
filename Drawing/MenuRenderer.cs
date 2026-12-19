using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SpaceGame.Models;
using SpaceGame.Systems;
using Color = Microsoft.Xna.Framework.Color;
using Vector2 = SpaceGame.Systems.Vector2;
using XnaVector2 = Microsoft.Xna.Framework.Vector2;

namespace SpaceGame.Drawing;

public class MenuRenderer
{
    private readonly SpriteBatch _spriteBatch;
    private readonly Texture2D _pixel;
    private readonly SpriteFont _font;
    private readonly SpriteFont _titleFont;
    private readonly GalaxyRenderer _galaxyRenderer;

    public MenuRenderer(SpriteBatch spriteBatch, Texture2D pixel, SpriteFont font, SpriteFont titleFont)
    {
        _spriteBatch = spriteBatch;
        _pixel = pixel;
        _font = font;
        _titleFont = titleFont;
        _galaxyRenderer = new GalaxyRenderer(spriteBatch, pixel, font, titleFont);
    }

    public void DrawMenu(
        string currentMenu, object menuSystem,
        int menuSelection, int priceScroll, int systemInfoScroll, ref int systemInfoMaxScroll,
        Player player, Galaxy galaxy, RouteManager routeManager, GameTime gameTime,
        Dictionary<string, List<AttackState>> activeAttacks,
        int screenW, int screenH)
    {
        var sys = menuSystem as StarSystemData;
        int panelW;
        int panelH;
        string title;
        string footer;

        switch (currentMenu)
        {
            case "SystemInfo":
                panelW = 780; panelH = 610;
                title = sys?.Name ?? "System Info";
                footer = "[Tab] View Quests   [Up/Dn] Scroll   [ESC] Close";
                break;
            case "UpgradeShop":
                panelW = 780; panelH = 540;
                title = $"{sys?.Name ?? "System"} - Upgrade Shop";
                footer = "[Enter] Buy   [ESC] Back";
                break;
            case "QuestBoard":
                panelW = 780; panelH = 540;
                title = $"{sys?.Name ?? "System"} - Quest Board";
                footer = "[ESC] Back";
                break;
            default:
                panelW = 560; panelH = 420;
                title = "Paused";
                footer = "[Enter] Select   [ESC] Resume";
                break;
        }

        using var panel = CockpitPanelRenderer.Begin(
            _spriteBatch, _pixel, _font, _titleFont, gameTime,
            title, screenW, screenH, panelW, panelH, footer);

        int textX = panel.Content.X;
        int textY = panel.Content.Y;

        switch (currentMenu)
        {
            case "SystemInfo":
                DrawSystemInfo(textX, ref textY, panel.Bounds, menuSystem,
                    ref menuSelection, ref priceScroll, ref systemInfoScroll, ref systemInfoMaxScroll,
                    player, galaxy, routeManager, gameTime, activeAttacks, screenW, screenH);
                break;
            case "UpgradeShop":
                DrawUpgradeShop(panel.Content, textX, ref textY, menuSystem, menuSelection, player, galaxy);
                break;
            case "QuestBoard":
                DrawQuestBoard(panel.Content, textX, ref textY, menuSystem, menuSelection, galaxy);
                break;
            default:
                DrawPauseMenu(panel.Content, textX, ref textY, menuSelection);
                break;
        }
    }

    private void DrawPauseMenu(
        Microsoft.Xna.Framework.Rectangle content,
        int textX, ref int textY, int menuSelection)
    {
        string[] options = { "New Game", "Save Game", "Load Game", "Training Mode", "Controls", "Quit" };
        for (int i = 0; i < options.Length; i++)
        {
            bool selected = menuSelection == i;
            Color c = selected ? Color.Yellow : new Color(200, 220, 255);
            string prefix = selected ? "> " : "  ";

            var row = new Microsoft.Xna.Framework.Rectangle(content.X, textY - 2, content.Width, 28);
            CockpitPanelRenderer.DrawRowBackground(_spriteBatch, _pixel, row, selected, i % 2 == 1);

            DrawUtils.DrawSpacedText(_spriteBatch, _font, prefix + options[i],
                textX + 8, textY, c);
            textY += 30;
        }

    }

    private void DrawSystemInfo(
        int textX, ref int textY, Microsoft.Xna.Framework.Rectangle panelBounds,
        object menuSystem,
        ref int menuSelection, ref int priceScroll, ref int systemInfoScroll, ref int systemInfoMaxScroll,
        Player player, Galaxy galaxy, RouteManager routeManager, GameTime gameTime,
        Dictionary<string, List<AttackState>> activeAttacks,
        int screenW, int screenH)
    {
        var sys = menuSystem as StarSystemData;
        if (sys == null) return;
        int scrollOffset = -systemInfoScroll;

        // Scissor region for scrolling content
        _spriteBatch.End();
        var prevRect = _spriteBatch.GraphicsDevice.ScissorRectangle;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
            null, new RasterizerState { ScissorTestEnable = true });
        _spriteBatch.GraphicsDevice.ScissorRectangle = new Microsoft.Xna.Framework.Rectangle(
            panelBounds.X + 1, panelBounds.Y + 1, panelBounds.Width - 2, panelBounds.Height - 2);

        // Description
        float descWidth = panelBounds.Width - 60;
        var descLines = DrawUtils.WordWrap(_font, sys.Description, descWidth);
        foreach (var line in descLines)
        {
            DrawUtils.DrawSpacedText(_spriteBatch, _font, line, textX, textY + scrollOffset, Color.White * 0.8f);
            textY += 20;
        }
        textY += 8;

        // Faction
        DrawUtils.DrawSpacedText(_spriteBatch, _font, $"Faction: {sys.Faction ?? "None"}", textX, textY + scrollOffset, Color.Cyan);
        textY += 20;
        DrawUtils.DrawSpacedText(_spriteBatch, _font, $"Hostility Level: {sys.Hostility}/10", textX, textY + scrollOffset,
            sys.Hostility > 3 ? Color.OrangeRed : Color.LimeGreen);
        textY += 20;

        if (activeAttacks.ContainsKey(sys.Id))
        {
            float pulse = MathF.Sin((float)gameTime.TotalGameTime.TotalSeconds * 3f) * 0.2f + 0.8f;
            DrawUtils.DrawSpacedText(_spriteBatch, _font, "*** UNDER ATTACK ***", textX, textY + scrollOffset,
                new Color(255, 120, 0) * pulse);
            textY += 22;
        }

        if (sys.Services.Count > 0)
        {
            DrawUtils.DrawSpacedText(_spriteBatch, _font, "Services: " + string.Join(", ", sys.Services), textX, textY + scrollOffset, Color.Yellow * 0.9f);
            textY += 26;
        }

        // Mini system map
        DrawMiniSystemMap(panelBounds.X, panelBounds.Y, panelBounds.Width, panelBounds.Height, sys);

        textY += 12;

        // Resource price comparison
        var currentSys = galaxy.CurrentSystem;
        if (currentSys != null && currentSys.Id != sys.Id)
        {
            DrawPriceComparison(textX, ref textY, ref priceScroll, scrollOffset,
                panelBounds.X, panelBounds.Y, panelBounds.Width, panelBounds.Height,
                sys, currentSys, galaxy);
        }
        else if (currentSys != null && currentSys.Id == sys.Id)
        {
            DrawUtils.DrawSpacedText(_spriteBatch, _font, "-- Current system --",
                textX, textY + scrollOffset, Color.Gray * 0.6f);
            textY += 22;
        }

        _spriteBatch.End();
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
        _spriteBatch.GraphicsDevice.ScissorRectangle = prevRect;

        int shortcutAreaY = panelBounds.Bottom - 48;
        systemInfoMaxScroll = Math.Max(0, textY - shortcutAreaY);
        systemInfoScroll = Math.Min(systemInfoScroll, systemInfoMaxScroll);
    }

    private void DrawMiniSystemMap(int px, int py, int panelW, int panelH, StarSystemData sys)
    {
        float mapCx = px + panelW - 105;
        float mapCy = py + panelH - 105;
        float mapR = 85;
        DrawUtils.DrawRect(_spriteBatch, _pixel, mapCx - mapR - 3, mapCy - mapR - 3, mapR * 2 + 6, mapR * 2 + 6, new Color(60, 60, 100));

        float miniSysR = 0f;
        foreach (var p in sys.Planets)
            if (p.OrbitRadius > miniSysR) miniSysR = p.OrbitRadius;
        if (sys.Station != null && sys.Station.OrbitRadius > miniSysR)
            miniSysR = sys.Station.OrbitRadius;
        miniSysR = MathF.Max(MathF.Max(miniSysR, 1f) * 1.1f, sys.StarRadius * 2f);
        float mScale = mapR / miniSysR;

        float mStarR = MathF.Max(sys.StarRadius * mScale, 3f);
        DrawUtils.FillCircle(_spriteBatch, _pixel, mapCx, mapCy, mStarR, DrawUtils.ParseColor(sys.Color) * 0.5f);
        DrawUtils.DrawCircle(_spriteBatch, _pixel, mapCx, mapCy, mStarR, DrawUtils.ParseColor(sys.Color));

        foreach (var p in sys.Planets)
            DrawUtils.DrawCircle(_spriteBatch, _pixel, mapCx, mapCy, p.OrbitRadius * mScale, new Color(60, 60, 80, 100));
        if (sys.Station != null)
            DrawUtils.DrawCircle(_spriteBatch, _pixel, mapCx, mapCy, sys.Station.OrbitRadius * mScale, new Color(60, 80, 100, 100));

        float ang = 0;
        foreach (var p in sys.Planets)
        {
            float ppx = mapCx + MathF.Cos(ang) * p.OrbitRadius * mScale;
            float ppy = mapCy + MathF.Sin(ang) * p.OrbitRadius * mScale;
            DrawUtils.FillCircle(_spriteBatch, _pixel, ppx, ppy, MathF.Max(p.Radius * mScale, 2f), DrawUtils.ParseColor(p.Color));
            ang += 1.5f;
        }

        if (sys.Station != null)
        {
            float stAngle = sys.Station.Angle;
            float stx = mapCx + MathF.Cos(stAngle) * sys.Station.OrbitRadius * mScale;
            float sty = mapCy + MathF.Sin(stAngle) * sys.Station.OrbitRadius * mScale;
            Color stCol = sys.Hostility >= 3 ? new Color(200, 60, 60) : Color.LightBlue;
            DrawUtils.FillCircle(_spriteBatch, _pixel, stx, sty, MathF.Max(sys.Station.Radius * mScale, 2f), stCol);
        }

        string mapLabel = "System";
        var mapSz = _font.MeasureString(mapLabel);
        DrawUtils.DrawSpacedText(_spriteBatch, _font, mapLabel,
            mapCx - mapSz.X / 2f, mapCy + mapR + 8, Color.Gray * 0.7f);
    }

    private void DrawPriceComparison(
        int textX, ref int textY, ref int priceScroll, int scrollOffset,
        int px, int py, int panelW, int panelH,
        StarSystemData sys, StarSystemData currentSys, Galaxy galaxy)
    {
        float scale = 1.3f;
        int pageSize = 5;

        DrawUtils.DrawSpacedText(_spriteBatch, _font, "--- Market Prices vs Current ---",
            textX, textY + scrollOffset, Color.Gold, scale);
        textY += (int)(26 * scale);

        float col1 = textX;
        float col2 = textX + 155;
        float col3 = textX + 365;
        float col4 = textX + 575;
        float tableW = 620;
        int lineH = (int)(20 * scale);
        int headerSize = (int)(18 * scale);

        // Header
        DrawUtils.DrawSpacedText(_spriteBatch, _font, "Resource", col1, textY + scrollOffset, Color.Gray * 0.7f, scale);
        DrawUtils.DrawSpacedText(_spriteBatch, _font, "Selected (B/S)", col2 + 18, textY + scrollOffset, Color.Gray * 0.7f, scale);
        DrawUtils.DrawSpacedText(_spriteBatch, _font, "Current (B/S)", col3 + 18, textY + scrollOffset, Color.Gray * 0.7f, scale);
        DrawUtils.DrawSpacedText(_spriteBatch, _font, "Action", col4 + 18, textY + scrollOffset, Color.Gray * 0.7f, scale);
        float headerY = textY;
        textY += headerSize;

        float hdrLine = textY + scrollOffset - 4;
        DrawUtils.DrawLine(_spriteBatch, _pixel, col1, hdrLine, col1 + tableW, hdrLine, new Color(80, 80, 120) * 0.5f);

        float sepBottom = textY + pageSize * lineH + 4;
        DrawUtils.DrawLine(_spriteBatch, _pixel, col2 - 2, headerY + scrollOffset - 2, col2 - 2, sepBottom + scrollOffset, new Color(80, 80, 120) * 0.3f);
        DrawUtils.DrawLine(_spriteBatch, _pixel, col3 - 2, headerY + scrollOffset - 2, col3 - 2, sepBottom + scrollOffset, new Color(80, 80, 120) * 0.3f);
        DrawUtils.DrawLine(_spriteBatch, _pixel, col4 - 2, headerY + scrollOffset - 2, col4 - 2, sepBottom + scrollOffset, new Color(80, 80, 120) * 0.3f);

        var allRes = galaxy.AllResources;
        int total = allRes.Count;
        int maxScroll = Math.Max(0, total - pageSize);
        if (priceScroll > maxScroll) priceScroll = maxScroll;

        for (int i = priceScroll; i < priceScroll + pageSize && i < total; i++)
        {
            var res = allRes[i];
            int hereBuy = galaxy.Economy.GetBuyPrice(sys.Id, res.Id);
            int hereSell = galaxy.Economy.GetSellPrice(sys.Id, res.Id);
            int curBuy = galaxy.Economy.GetBuyPrice(currentSys.Id, res.Id);
            int curSell = galaxy.Economy.GetSellPrice(currentSys.Id, res.Id);

            DrawUtils.DrawSpacedText(_spriteBatch, _font, $"[{res.Symbol}] {res.Name}",
                col1, textY + scrollOffset, Color.White * 0.7f, scale);

            string price = $"{hereBuy}/{hereSell}";
            float pw = _font.MeasureString(price).X * scale;
            DrawUtils.DrawSpacedText(_spriteBatch, _font, price,
                col2 + (182 - pw) / 2f, textY + scrollOffset, Color.White * 0.7f, scale);

            string curPrice = $"{curBuy}/{curSell}";
            float cw = _font.MeasureString(curPrice).X * scale;
            DrawUtils.DrawSpacedText(_spriteBatch, _font, curPrice,
                col3 + (182 - cw) / 2f, textY + scrollOffset, Color.White * 0.7f, scale);

            Color c = Color.White * 0.75f;
            string hint = "";
            if (curBuy < hereSell) { hint = "BUY"; c = Color.LightGreen; }
            else if (hereBuy < curSell) { hint = "SELL"; c = Color.Orange; }

            if (hint != "")
            {
                float hw = _font.MeasureString(hint).X * scale;
                DrawUtils.DrawSpacedText(_spriteBatch, _font, hint,
                    col4 + (40 - hw) / 2f, textY + scrollOffset, c, scale);
            }

            float rowLine = textY + lineH;
            DrawUtils.DrawLine(_spriteBatch, _pixel, col1, rowLine + scrollOffset, col1 + tableW, rowLine + scrollOffset, new Color(60, 60, 90) * 0.3f);
            textY += lineH;
        }

        // Empty rows
        int drawn = Math.Min(pageSize, total - priceScroll);
        for (int i = drawn; i < pageSize; i++)
        {
            float rowLine = textY + lineH;
            DrawUtils.DrawLine(_spriteBatch, _pixel, col1, rowLine + scrollOffset, col1 + tableW, rowLine + scrollOffset, new Color(60, 60, 90) * 0.3f);
            textY += lineH;
        }

        // Scroll bar
        if (maxScroll > 0)
        {
            float scrollBarX = col1 + tableW + 6;
            float scrollBarH = pageSize * lineH;
            float thumbH = scrollBarH * pageSize / total;
            float thumbY = textY - scrollBarH + priceScroll * (scrollBarH - thumbH) / maxScroll;

            DrawUtils.DrawLine(_spriteBatch, _pixel, scrollBarX, textY - scrollBarH + scrollOffset, scrollBarX, textY + scrollOffset, new Color(60, 60, 100) * 0.5f);
            DrawUtils.DrawRect(_spriteBatch, _pixel, scrollBarX - 2, thumbY + scrollOffset, 4, thumbH, new Color(120, 120, 180) * 0.7f);
        }

        textY += 8;
    }

    private void DrawUpgradeShop(
        Microsoft.Xna.Framework.Rectangle content,
        int textX, ref int textY, object menuSystem, int menuSelection, Player player, Galaxy galaxy)
    {
        var sys = menuSystem as StarSystemData;
        if (sys == null) return;
        var upgrades = galaxy.GetAvailableUpgradesForSystem(sys.Id, player);

        DrawUtils.DrawSpacedText(_spriteBatch, _font, $"Your Credits: {player.Credits}",
            textX, textY, Color.Gold);
        textY += 30;

        if (upgrades.Count == 0)
        {
            DrawUtils.DrawSpacedText(_spriteBatch, _font, "No upgrades available.", textX, textY, Color.Gray);
        }
        else
        {
            for (int i = 0; i < upgrades.Count; i++)
            {
                var up = upgrades[i];
                bool selected = menuSelection == i;
                bool canAfford = player.Credits >= up.Cost;
                Color nameColor = selected ? (canAfford ? Color.Lime : Color.Red) : (canAfford ? Color.White : Color.Gray * 0.5f);
                string prefix = selected ? "> " : "  ";

                var row = new Microsoft.Xna.Framework.Rectangle(content.X, textY - 2, content.Width, 44);
                CockpitPanelRenderer.DrawRowBackground(_spriteBatch, _pixel, row, selected, i % 2 == 1);

                DrawUtils.DrawSpacedText(_spriteBatch, _font, $"{prefix}{up.Name}  -  {up.Cost}cr",
                    textX + 8, textY, nameColor);
                textY += 20;
                DrawUtils.DrawSpacedText(_spriteBatch, _font, $"     {up.Description}",
                    textX + 16, textY, Color.White * 0.5f);
                textY += 26;
            }
        }

    }

    private void DrawQuestBoard(
        Microsoft.Xna.Framework.Rectangle content,
        int textX, ref int textY, object menuSystem, int menuSelection, Galaxy galaxy)
    {
        var sys = menuSystem as StarSystemData;
        if (sys == null) return;
        var quests = galaxy.AvailableQuests.Where(q => q.GiverSystem == sys.Id).ToList();

        if (quests.Count == 0)
        {
            DrawUtils.DrawSpacedText(_spriteBatch, _font, "No quests available here.",
                textX, textY, Color.Gray);
        }
        else
        {
            for (int i = 0; i < quests.Count; i++)
            {
                var q = quests[i];
                bool selected = menuSelection == i;
                Color c = selected ? Color.Yellow : Color.White;
                string prefix = selected ? "> " : "  ";

                var row = new Microsoft.Xna.Framework.Rectangle(content.X, textY - 2, content.Width, 62);
                CockpitPanelRenderer.DrawRowBackground(_spriteBatch, _pixel, row, selected, i % 2 == 1);

                DrawUtils.DrawSpacedText(_spriteBatch, _font, $"{prefix}{q.Name}",
                    textX + 8, textY, c);
                textY += 20;
                DrawUtils.DrawSpacedText(_spriteBatch, _font, $"     {q.Description}",
                    textX + 16, textY, Color.White * 0.5f);
                textY += 18;
                DrawUtils.DrawSpacedText(_spriteBatch, _font, $"     Reward: {q.RewardCredits}cr" +
                    (q.RewardUpgrade != null ? $" + {q.RewardUpgrade}" : ""),
                    textX + 16, textY, Color.Yellow * 0.7f);
                textY += 26;
            }
        }

    }

    public void DrawControls(GameTime gameTime, ref int controlsScroll, int screenW, int screenH)
    {
        using var panel = CockpitPanelRenderer.Begin(
            _spriteBatch, _pixel, _font, _titleFont, gameTime,
            "Controls", screenW, screenH, 1040, 620,
            "[Up/Dn] Scroll   [ESC] Back");

        var sections = new List<(string Title, string[] Lines)>
        {
            ("Galaxy View", new[]
            {
                "Up / W        Select route up",
                "Down / S      Select route down",
                "Enter         Travel along selected route",
                "E             Enter system",
            }),
            ("System View (Flight)", new[]
            {
                "W / Up        Thrust forward",
                "S / Down      Thrust backward",
                "A / Left      Rotate left",
                "D / Right     Rotate right",
                "Shift         Boost",
                "E             Dock / Undock / Interact",
                "F             Fire primary weapon",
                "Space         Auto-fire (hold)",
                "1 Key         Weapon 1 (Cannon)",
                "2 Key         Weapon 2 (Laser)",
                "3 Key         Weapon 3 (Missile)",
                "Tab           Target nearest enemy",
                "R             Repair",
                "C             Use Energy Canister",
                "O             Cycle combat target",
                "N             Target nearest enemy",
            }),
            ("System View (Docked)", new[]
            {
                "Up / W        Navigate up",
                "Down / S      Navigate down",
                "Enter         Buy / Select",
                "Back          Sell",
                "U             Upgrade shop",
                "ESC           Undock",
            }),
            ("Training Mode", new[]
            {
                "F1            Spawn menu",
                "Up / W        Navigate spawn menu",
                "Down / S      Navigate spawn menu",
                "Enter         Spawn selected ship",
                "Y             Sacrifice health",
                "ESC           Pause / Resume",
            }),
            ("General", new[]
            {
                "ESC           Pause menu / Back",
                "T             System map",
                "G             Galaxy map",
                "I             Inventory",
                "Q             Quest log",
                "F5            Quick save",
                "F9            Quick load",
            }),
        };

        int margin = panel.Content.X;
        int topY = panel.Content.Y;
        int bottomY = panel.Content.Bottom - 6;
        int visibleH = Math.Max(60, bottomY - topY);
        int columnGap = 32;
        int minColumnW = 300;
        int availableW = Math.Max(minColumnW, panel.Content.Width);
        int columns = Math.Clamp(availableW / (minColumnW + columnGap), 1, 3);
        int columnW = (availableW - columnGap * (columns - 1)) / columns;

        var columnsLines = new List<List<(string text, bool header, int lineH)>>(columns);
        var colHeights = new int[columns];
        for (int i = 0; i < columns; i++) columnsLines.Add(new List<(string text, bool header, int lineH)>());

        foreach (var section in sections)
        {
            int bestCol = 0;
            for (int i = 1; i < columns; i++)
                if (colHeights[i] < colHeights[bestCol]) bestCol = i;

            columnsLines[bestCol].Add((section.Title, true, 28));
            colHeights[bestCol] += 28;
            foreach (var line in section.Lines)
            {
                int extra = 0;
                var sz = _font.MeasureString(line);
                if (sz.X > columnW - 10)
                    extra = 18 * (int)(sz.X / Math.Max(1, columnW - 10));
                int h = 20 + extra;
                columnsLines[bestCol].Add(("  " + line, false, h));
                colHeights[bestCol] += h;
            }
            columnsLines[bestCol].Add(("", false, 10));
            colHeights[bestCol] += 10;
        }

        int contentHeight = colHeights.Length > 0 ? colHeights.Max() : 0;
        int maxScrollPx = Math.Max(0, contentHeight - visibleH);
        int maxScrollSteps = (int)MathF.Ceiling(maxScrollPx / 20f);
        controlsScroll = Math.Clamp(controlsScroll, 0, maxScrollSteps);
        int scrollPx = Math.Clamp(controlsScroll * 20, 0, maxScrollPx);

        for (int c = 0; c < columns; c++)
        {
            float x = margin + c * (columnW + columnGap);
            float y = topY - scrollPx;
            foreach (var item in columnsLines[c])
            {
                if (item.lineH <= 0) continue;
                if (y + item.lineH >= topY && y <= bottomY)
                {
                    if (!string.IsNullOrEmpty(item.text))
                    {
                        if (item.header)
                        {
                            DrawUtils.DrawSpacedText(_spriteBatch, _font, item.text, x, y, new Color(255, 200, 100));
                        }
                        else
                        {
                            // Wrap long lines within the column.
                            var wrapped = DrawUtils.WordWrap(_font, item.text.TrimStart(), columnW - 10);
                            float ly = y;
                            foreach (var wl in wrapped)
                            {
                                DrawUtils.DrawSpacedText(_spriteBatch, _font, "  " + wl, x, ly, Color.Gray * 0.9f);
                                ly += 18;
                            }
                            y += Math.Max(item.lineH, wrapped.Count * 18);
                            continue;
                        }
                    }
                }
                y += item.lineH;
            }
        }

        if (maxScrollPx > 0)
        {
            float trackX = panel.Content.Right - 4;
            float trackY = topY;
            float trackH = visibleH;
            _spriteBatch.Draw(_pixel, new Microsoft.Xna.Framework.Rectangle((int)trackX, (int)trackY, 4, (int)trackH), new Color(60, 60, 90) * 0.6f);
            float thumbH = Math.Max(20f, trackH * (visibleH / (float)contentHeight));
            float thumbY = trackY + (trackH - thumbH) * (scrollPx / (float)maxScrollPx);
            _spriteBatch.Draw(_pixel, new Microsoft.Xna.Framework.Rectangle((int)trackX, (int)thumbY, 4, (int)thumbH), new Color(140, 140, 190) * 0.8f);
        }
    }
}
