using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Oxide.Game.Rust.Cui;
using UnityEngine;

namespace Oxide.Plugins
{
    [Info("XavWelcomeScreen", "Xavlios", "1.1.0")]
    [Description("Tabbed welcome screen with server info, rules and commands")]
    public class XavWelcomeScreen : RustPlugin
    {
        #region Fields

        private Configuration _config;

        private const string UI_ROOT    = "WelcomeScreen_Root";
        private const string UI_PANEL   = "WS_Panel";
        private const string CMD_CLOSE  = "xav.welcomescreen.close";
        private const string CMD_TAB    = "xav.welcomescreen.tab";
        private const string PERM_SKIP  = "xavwelcomescreen.bypass";

        private static readonly string[] TabLabels = { "General", "Server rules", "Commands" };

        private const string FONT_BOLD = "robotocondensed-bold.ttf";
        private const string FONT_BODY = "robotocondensed-regular.ttf";
        private const string FONT_SIGN = "permanentmarker.ttf";
        private const string FONT_CODE = "droidsansmono.ttf";

        // Pixels on Rust's 1280x720 UI canvas. Fixed size, so ultrawide screens don't stretch it.
        private const int W = 920, H = 580, PAD = 32, INNER = W - PAD * 2;
        private const int HEADER_H = 104, TABS_H = 44, FOOTER_H = 72, CONTENT_Y = HEADER_H + TABS_H;
        private const int ROW_H = 38, PER_PAGE = 8;

        #endregion

        #region Configuration

        private class Configuration
        {
            public bool   Enabled    = true;
            public float  ShowDelay  = 2f;
            public int    MaxPlayers = 100;

            public string ServerName = "SERVER NAME";
            public string Tagline    = "Your tagline goes here";
            public string DiscordUrl = "discord.gg/yourinvite";
            public string WebsiteUrl = "www.example.com";

            // Replace: without it, loading appends the saved list to these defaults on every reload.
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
            public List<StatCard> StatCards = new List<StatCard>
            {
                new StatCard { Label = "WIPE SCHEDULE", Value = "Monthly", Sub = "First Thursday", Accent = "0.94 0.71 0.27 1.0" },
                new StatCard { Label = "GATHER RATE", Value = "1x", Sub = "Vanilla rates", Accent = "0.94 0.71 0.27 1.0" },
                new StatCard { Label = "TEAM SIZE", Value = "Any", Sub = "No team limit", Accent = "0.94 0.71 0.27 1.0" }
            };

            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
            public List<string> Features = new List<string>
            {
                "Active Admins",
                "Friendly Community",
                "Regular Wipes",
                "Fair Play",
                "Beginner Friendly",
                "Solo and Team Play",
                "Community Events",
                "Discord Support"
            };

            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
            public List<string> Rules = new List<string>
            {
                "<color=#FF4545>No</color> cheating, scripting or exploiting.",
                "<color=#FF4545>No</color> harassment, hate speech or personal attacks.",
                "<color=#FF4545>No</color> advertising other servers.",
                "<color=#FF4545>No</color> chat spam.",
                "<color=#E8B422>Report</color> bugs to an admin instead of abusing them.",
                "<color=#E8B422>Respect</color> admin decisions."
            };

            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
            public List<CommandEntry> Commands = new List<CommandEntry>
            {
                new CommandEntry { Cmd = "/info | /help", Desc = "Open this menu" },
                new CommandEntry { Cmd = "F1 > combatlog", Desc = "Show your recent combat in the console" },
                new CommandEntry { Cmd = "F1 > kill", Desc = "Kill your character so you can respawn" },
                new CommandEntry { Cmd = "F7", Desc = "Report a player" },
                new CommandEntry { Cmd = "/example", Desc = "Add your own commands in the config file" }
            };

            public ColorTheme Colors = new ColorTheme();
        }

        private class StatCard
        {
            public string Label;
            public string Value;
            public string Sub;
            public string Accent = "0.94 0.71 0.27 1.0";
        }

        private class CommandEntry
        {
            public string Cmd;
            public string Desc;
        }

        private class ColorTheme
        {
            public string Overlay       = "0.04 0.035 0.03 0.62";
            public string Panel         = "0.13 0.125 0.115 1.0";
            public string SidebarBg     = "0.095 0.09 0.083 1.0";
            public string SidebarDiv    = "0.22 0.21 0.195 1.0";
            public string TitleBarBg    = "0.64 0.21 0.14 1.0";
            public string CardBg        = "0.18 0.172 0.16 1.0";
            public string Accent        = "0.86 0.36 0.25 1.0";
            public string Gold          = "0.94 0.71 0.27 1.0";
            public string TextPrimary   = "0.95 0.92 0.88 1.0";
            public string TextSecondary = "0.70 0.67 0.62 1.0";
            public string TitleText     = "0.98 0.94 0.90 1.0";
            public string PlayBtn       = "0.36 0.50 0.20 1.0";
            public string RuleNumColor  = "0.94 0.71 0.27 1.0";
        }

        protected override void LoadConfig()
        {
            base.LoadConfig();
            try
            {
                _config = Config.ReadObject<Configuration>();
                if (_config == null) LoadDefaultConfig();
            }
            catch
            {
                // Don't save here: that would overwrite the admin's file because of one typo.
                PrintError("Config has a JSON error, so defaults are in use until you fix it. Your file was not changed.");
                LoadDefaultConfig();
                return;
            }
            UpgradeConfig();
            SaveConfig();
        }

        // Cleans up configs written by 1.0.x. Custom colours are left alone.
        private void UpgradeConfig()
        {
            _config.Features  = _config.Features.Distinct().ToList();
            _config.Rules     = _config.Rules.Distinct().ToList();
            _config.Commands  = _config.Commands.GroupBy(x => x.Cmd + "\n" + x.Desc).Select(g => g.First()).ToList();
            _config.StatCards = _config.StatCards.GroupBy(x => x.Label + "\n" + x.Value + "\n" + x.Sub).Select(g => g.First()).ToList();

            if (_config.Colors.Panel != "0.07 0.075 0.095 0.98" || _config.Colors.Accent != "0.0 0.75 0.85 1.0") return;
            _config.Colors = new ColorTheme();
            foreach (var card in _config.StatCards)
                if (card.Accent == "0.0 0.75 0.85 1.0" || card.Accent == "0.91 0.71 0.13 1.0") card.Accent = _config.Colors.Gold;
        }

        protected override void LoadDefaultConfig() => _config = new Configuration();
        protected override void SaveConfig()        => Config.WriteObject(_config);

        #endregion

        #region Oxide Hooks

        private void Init()
        {
            permission.RegisterPermission(PERM_SKIP, this);
            cmd.AddConsoleCommand(CMD_CLOSE, this, nameof(CcClose));
            cmd.AddConsoleCommand(CMD_TAB,   this, nameof(CcTab));
        }

        private void OnPlayerConnected(BasePlayer player)
        {
            if (!_config.Enabled || player == null) return;
            if (permission.UserHasPermission(player.UserIDString, PERM_SKIP)) return;
            timer.Once(_config.ShowDelay, () =>
            {
                if (player == null || !player.IsConnected) return;
                ShowUI(player);
            });
        }

        private void Unload()
        {
            foreach (var p in BasePlayer.activePlayerList)
                CuiHelper.DestroyUi(p, UI_ROOT);
        }

        [ChatCommand("welcome")]
        private void CmdWelcome(BasePlayer p, string c, string[] a) => ShowUI(p);
        [ChatCommand("info")]
        private void CmdInfo(BasePlayer p, string c, string[] a)    => ShowUI(p);
        [ChatCommand("help")]
        private void CmdHelp(BasePlayer p, string c, string[] a)    => ShowUI(p);

        private void CcClose(ConsoleSystem.Arg arg) { var p = arg.Player(); if (p != null) CuiHelper.DestroyUi(p, UI_ROOT); }
        private void CcTab(ConsoleSystem.Arg arg)   { var p = arg.Player(); if (p != null) DrawPanel(p, arg.GetInt(0, 0), arg.GetInt(1, 0)); }

        #endregion

        #region UI

        private void ShowUI(BasePlayer player)
        {
            CuiHelper.DestroyUi(player, UI_ROOT);
            var c = new CuiElementContainer();
            c.Add(new CuiPanel
            {
                Image         = { Color = _config.Colors.Overlay, FadeIn = 0.2f },
                RectTransform = { AnchorMin = "0 0", AnchorMax = "1 1" },
                CursorEnabled = true
            }, "Overlay", UI_ROOT);
            CuiHelper.AddUi(player, c);
            DrawPanel(player, 0, 0);
        }

        // Switching tabs replaces only the panel, so the backdrop and cursor don't flicker.
        private void DrawPanel(BasePlayer player, int tab, int page)
        {
            // Both numbers come from a client console command, so never trust them.
            tab = Mathf.Clamp(tab, 0, TabLabels.Length - 1);
            int count = tab == 0 ? _config.Features.Count : tab == 1 ? _config.Rules.Count : _config.Commands.Count;
            int pages = Mathf.Max(1, (count + PER_PAGE - 1) / PER_PAGE);
            page = Mathf.Clamp(page, 0, pages - 1);

            var c   = new CuiElementContainer();
            var col = _config.Colors;

            c.Add(new CuiPanel
            {
                Image         = { Color = col.Panel },
                RectTransform = { AnchorMin = "0.5 0.5", AnchorMax = "0.5 0.5", OffsetMin = $"{-W / 2} {-H / 2}", OffsetMax = $"{W / 2} {H / 2}" }
            }, UI_ROOT, UI_PANEL, UI_PANEL);

            BuildHeader(c, col);
            BuildTabs(c, col, tab);
            BuildFooter(c, col);

            switch (tab)
            {
                case 0: TabGeneral(c, col, player.displayName, page); break;
                case 1: TabRules(c, col, page);                       break;
                case 2: TabCommands(c, col, page);                    break;
            }

            if (pages > 1) BuildPager(c, col, tab, page, pages);

            CuiHelper.AddUi(player, c);
        }

        private void BuildHeader(CuiElementContainer c, ColorTheme col)
        {
            Box(c, col.TitleBarBg, 0, 0, W, HEADER_H);

            // Unity text has no auto-shrink here, so long names get a smaller size.
            string name   = _config.ServerName.ToUpper();
            int    size   = Mathf.Clamp(960 / Mathf.Max(1, name.Length), 18, 38);
            bool   hasTag = !string.IsNullOrWhiteSpace(_config.Tagline);
            Label(c, name, size, col.TitleText, PAD, hasTag ? 12 : 25, 660, 54, TextAnchor.MiddleLeft, FONT_SIGN);
            if (hasTag) Label(c, _config.Tagline, 14, col.TitleText, PAD, 66, 660, 22);

            Label(c, $"{BasePlayer.activePlayerList.Count} / {_config.MaxPlayers}", 24, col.TitleText, W - PAD - 180, 28, 180, 30, TextAnchor.MiddleRight, FONT_BOLD);
            Label(c, "players online", 13, col.TitleText, W - PAD - 180, 57, 180, 18, TextAnchor.MiddleRight);
        }

        private void BuildTabs(CuiElementContainer c, ColorTheme col, int tab)
        {
            const int tabW = 150;
            Box(c, col.SidebarBg, 0, HEADER_H, W, TABS_H);

            for (int i = 0; i < TabLabels.Length; i++)
            {
                bool active = i == tab;
                int  x      = PAD + i * tabW;
                Button(c, TabLabels[i], 15, active ? col.TextPrimary : col.TextSecondary, col.Panel, $"{CMD_TAB} {i}", x, HEADER_H, tabW, TABS_H, active ? "1 1 1 1" : "0.69 0.69 0.69 1");
                if (active) Box(c, col.Accent, x, HEADER_H, tabW, 3);
            }

            Label(c, "Type <b>/info</b> in chat to reopen this", 13, col.TextSecondary, W - PAD - 300, HEADER_H, 300, TABS_H, TextAnchor.MiddleRight);
        }

        private void BuildFooter(CuiElementContainer c, ColorTheme col)
        {
            const int y = H - FOOTER_H;
            Box(c, col.SidebarBg, 0, y, W, FOOTER_H);

            int x = PAD;
            foreach (var link in new[] { new[] { "Discord", _config.DiscordUrl }, new[] { "Website", _config.WebsiteUrl } })
            {
                if (string.IsNullOrWhiteSpace(link[1])) continue;
                Label(c, $"{link[0]} (select, Ctrl+C to copy)", 12, col.TextSecondary, x, y + 13, 270, 18);

                // A read-only input lets players select and copy the address; a label doesn't.
                c.Add(new CuiElement
                {
                    Name       = CuiHelper.GetGuid(),
                    Parent     = UI_PANEL,
                    Components =
                    {
                        new CuiInputFieldComponent { Text = link[1], FontSize = 16, Font = FONT_BOLD, Align = TextAnchor.MiddleLeft, Color = col.TextPrimary, ReadOnly = true, NeedsKeyboard = true },
                        Rect(x, y + 32, 270, 24)
                    }
                });
                x += 290;
            }

            Button(c, "START PLAYING", 18, col.TitleText, col.PlayBtn, CMD_CLOSE, W - PAD - 210, y + 13, 210, 46);
        }

        private void BuildPager(CuiElementContainer c, ColorTheme col, int tab, int page, int pages)
        {
            const int y = CONTENT_Y + 326, x = W - PAD - 270;
            if (page > 0)         Button(c, "Previous", 13, col.TextPrimary, col.CardBg, $"{CMD_TAB} {tab} {page - 1}", x, y, 90, 26);
            Label(c, $"Page {page + 1} of {pages}", 13, col.TextSecondary, x + 90, y, 90, 26, TextAnchor.MiddleCenter);
            if (page < pages - 1) Button(c, "Next", 13, col.TextPrimary, col.CardBg, $"{CMD_TAB} {tab} {page + 1}", x + 180, y, 90, 26);
        }

        private void TabGeneral(CuiElementContainer c, ColorTheme col, string playerName, int page)
        {
            Label(c, $"Welcome, {playerName.Replace("<", "").Replace(">", "")}", 24, col.TextPrimary, PAD, CONTENT_Y + 16, INNER, 34, TextAnchor.MiddleLeft, FONT_BOLD);

            int cards = Mathf.Min(_config.StatCards.Count, 3);
            if (cards > 0) Box(c, col.CardBg, PAD, CONTENT_Y + 62, INNER, 92);
            for (int i = 0; i < cards; i++)
            {
                var card = _config.StatCards[i];
                int w = INNER / cards, x = PAD + i * w;
                if (i > 0) Box(c, col.SidebarDiv, x, CONTENT_Y + 76, 1, 64);
                Label(c, card.Label, 12, col.TextSecondary, x + 20, CONTENT_Y + 71, w - 30, 18);
                Label(c, card.Value, 22, card.Accent, x + 20, CONTENT_Y + 90, w - 30, 30, TextAnchor.MiddleLeft, FONT_BOLD);
                Label(c, card.Sub, 14, col.TextPrimary, x + 20, CONTENT_Y + 122, w - 30, 20);
            }

            if (_config.Features.Count == 0) return;
            Label(c, "Server features", 16, col.TextPrimary, PAD, CONTENT_Y + 172, INNER, 24, TextAnchor.MiddleLeft, FONT_BOLD);

            var feats = _config.Features.Skip(page * PER_PAGE).Take(PER_PAGE).ToList();
            for (int i = 0; i < feats.Count; i++)
            {
                int x = PAD + i / 4 * (INNER / 2), y = CONTENT_Y + 202 + i % 4 * 30;
                Box(c, col.Accent, x, y + 11, 8, 8);
                Label(c, feats[i], 15, col.TextPrimary, x + 20, y, INNER / 2 - 30, 30);
            }
        }

        private void TabRules(CuiElementContainer c, ColorTheme col, int page)
        {
            int first = page * PER_PAGE;
            for (int i = 0; i < PER_PAGE && first + i < _config.Rules.Count; i++)
            {
                int y = CONTENT_Y + 14 + i * ROW_H;
                if (i > 0) Box(c, col.SidebarDiv, PAD, y, INNER, 1);
                Label(c, $"{first + i + 1}", 17, col.RuleNumColor, PAD, y, 30, ROW_H, TextAnchor.MiddleLeft, FONT_BOLD);
                Label(c, _config.Rules[first + i], 15, col.TextPrimary, PAD + 36, y, INNER - 36, ROW_H);
            }
        }

        private void TabCommands(CuiElementContainer c, ColorTheme col, int page)
        {
            int first = page * PER_PAGE;
            for (int i = 0; i < PER_PAGE && first + i < _config.Commands.Count; i++)
            {
                var entry = _config.Commands[first + i];
                int y     = CONTENT_Y + 14 + i * ROW_H;
                if (i > 0) Box(c, col.SidebarDiv, PAD, y, INNER, 1);
                Label(c, entry.Cmd, 14, col.Gold, PAD, y, 300, ROW_H, TextAnchor.MiddleLeft, FONT_CODE);
                Label(c, entry.Desc, 15, col.TextPrimary, PAD + 310, y, INNER - 310, ROW_H);
            }
        }

        #endregion

        #region UI helpers

        // All positions are pixels from the panel's top-left corner.
        private static CuiRectTransformComponent Rect(int x, int y, int w, int h) => new CuiRectTransformComponent
        {
            AnchorMin = "0 1", AnchorMax = "0 1", OffsetMin = $"{x} {-(y + h)}", OffsetMax = $"{x + w} {-y}"
        };

        private static void Add(CuiElementContainer c, ICuiComponent component, CuiRectTransformComponent rect) =>
            c.Add(new CuiElement { Name = CuiHelper.GetGuid(), Parent = UI_PANEL, Components = { component, rect } });

        private static void Box(CuiElementContainer c, string color, int x, int y, int w, int h) =>
            Add(c, new CuiImageComponent { Color = color }, Rect(x, y, w, h));

        private static void Label(CuiElementContainer c, string text, int size, string color, int x, int y, int w, int h, TextAnchor align = TextAnchor.MiddleLeft, string font = FONT_BODY) =>
            Add(c, new CuiTextComponent { Text = text, FontSize = size, Color = color, Align = align, Font = font }, Rect(x, y, w, h));

        // Unity multiplies the state tints with the button colour. "rest" below 1 makes hover the lighter state.
        private static void Button(CuiElementContainer c, string text, int size, string textColor, string color, string command, int x, int y, int w, int h, string rest = "1 1 1 1")
        {
            // CuiButton makes the text a child of the button. As a sibling on top it would block the click.
            var pos = Rect(x, y, w, h);
            c.Add(new CuiButton
            {
                Button        = { Color = color, Command = command, FadeDuration = 0.1f, NormalColor = rest, SelectedColor = rest, HighlightedColor = rest == "1 1 1 1" ? "0.82 0.82 0.82 1" : "1 1 1 1", PressedColor = "0.65 0.65 0.65 1" },
                RectTransform = { AnchorMin = pos.AnchorMin, AnchorMax = pos.AnchorMax, OffsetMin = pos.OffsetMin, OffsetMax = pos.OffsetMax },
                Text          = { Text = text, FontSize = size, Color = textColor, Align = TextAnchor.MiddleCenter, Font = FONT_BOLD }
            }, UI_PANEL);
        }

        #endregion
    }
}
