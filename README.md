# XavWelcomeScreen

A clean, tabbed welcome screen for Rust servers. It opens when a player joins and shows your server info, rules and commands in one place. For Oxide/uMod.

![General tab of the welcome screen](images/general.png)

<details>
<summary>More screenshots</summary>

**Server rules**

![Server rules tab](images/rules.png)

**Commands**

![Commands tab](images/commands.png)

</details>

*Screenshots are preview renders made from the plugin's UI output with sample text. The game may look slightly different.*

## Features

- Three tabs: General, Server rules and Commands
- Info cards for things like wipe schedule, gather rate and team size
- Live player count
- Discord and website links that players can select and copy
- Page buttons when a list has more than 8 entries
- Customizable text and colors
- Fixed-size window that doesn't stretch on ultrawide monitors
- No image downloads or other plugins needed

## Installation

1. Download `XavWelcomeScreen.cs` and put it in your server's `oxide/plugins` folder.
2. Edit `oxide/config/XavWelcomeScreen.json`, which is created the first time the plugin loads.
3. Run `oxide.reload XavWelcomeScreen` in the server console.

## Chat commands

| Command | What it does |
| --- | --- |
| `/info`, `/help`, `/welcome` | Open the welcome screen |

If another plugin also uses `/help`, the two will conflict.

## Permission

| Permission | What it does |
| --- | --- |
| `xavwelcomescreen.bypass` | The screen doesn't open automatically when this player joins. The chat commands still work. |

```
oxide.grant group admin xavwelcomescreen.bypass
```

## Configuration

| Setting | What it does | Default |
| --- | --- | --- |
| `Enabled` | Open the screen when players join | `true` |
| `ShowDelay` | Seconds to wait after a player connects | `2.0` |
| `MaxPlayers` | Player limit shown next to the online count | `100` |
| `ServerName` | Title in the banner. Long names get smaller text. | `SERVER NAME` |
| `Tagline` | Line under the title. Leave empty to hide it. | `Your tagline goes here` |
| `DiscordUrl`, `WebsiteUrl` | Links at the bottom. Leave empty to hide them. | Placeholders |
| `StatCards` | Info cards on the General tab. The first 3 are shown. | 3 examples |
| `Features` | List on the General tab | 8 examples |
| `Rules` | List on the Server rules tab | 6 examples |
| `Commands` | List on the Commands tab | 5 examples |
| `Colors` | Theme colors | Rust-style theme |

Entries look like this:

```json
"StatCards": [
  {
    "Label": "GATHER RATE",
    "Value": "2x",
    "Sub": "Balanced progression",
    "Accent": "0.94 0.71 0.27 1.0"
  }
],
"Rules": [
  "<color=#FF4545>No</color> cheating."
],
"Commands": [
  {
    "Cmd": "/kit",
    "Desc": "Open the kits menu"
  }
]
```

- Colors in `Colors` and `Accent` are red, green, blue and opacity, each from 0 to 1.
- Rules and features can use `<color=#RRGGBB>` and `<b>` tags.
- If the file has a JSON error, the plugin uses its defaults and prints an error in the console. Your file isn't changed.

## Updating from 1.0.x

Back up your config first. Version 1.0.x added the default entries to the config again on every reload. Version 1.1.0 stops that and removes exact duplicates, but check your lists for old default entries that you had removed.

## Author

Made by [Xavlios](https://github.com/xavlios).
