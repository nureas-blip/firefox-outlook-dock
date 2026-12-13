# Firefox Outlook Dock

Use the new Outlook for Windows like a pinned tab in Firefox.

Outlook on the web only lets you use one account per browser session. The new Outlook desktop app handles all your accounts, but it lives in its own window, away from your tabs. Firefox Outlook Dock puts the real desktop app inside your tab workflow: select the pinned **Outlook** tab and the app appears exactly over the page area; switch to any other tab and it gets out of the way.

It isn't a screen capture or a web wrapper. It's the live Outlook app, positioned and kept in sync with your Firefox window by a small background helper.

## Features

- **Fits the tab exactly.** Outlook is sized and placed over the page area, next to Firefox's vertical tab sidebar.
- **Behaves like a tab.** Select the tab to show and focus Outlook. Select any other tab to minimize it.
- **Follows the window.** Moving, resizing, maximizing and moving between monitors (including ones with different scaling) all keep Outlook in place.
- **Window shortcuts move Firefox.** While Outlook is focused on its tab, Win+Arrow shortcuts maximize, restore, snap or move Firefox to another monitor, with Outlook following.
- **Minimizes and closes with Firefox.** Minimizing Firefox minimizes Outlook. Closing the Firefox window closes Outlook and stops the helper.
- **Launches Outlook if needed.** If Outlook isn't running, selecting the tab starts it and docks it once it opens.
- **Optional pinned tab styling.** A `userChrome.css` that makes pinned tabs in the vertical sidebar look like normal tabs, with their title and a small 📌, and removes the resize bar between pinned and normal tabs.

## How it works

```
Pinned tab (outlook-tab.html)
   │  olk:show/<width>/<height>   olk:hide
   ▼
olk: link handler (registry) ──► launch-outlook.vbs ──► focus-outlook.exe
                                                          │
                       first run: stays in the background as the helper
                       later runs: pass their command to the helper and exit
                                                          │
                                                          ▼
                         places, shows, focuses or minimizes the Outlook window,
                         and watches the Firefox window for moves, resizes,
                         tab changes, minimize and close
```

- `firefox/outlook-tab.html` runs in the pinned tab. When the tab becomes visible, it sends its exact size in device pixels through an `olk:` link.
- `helper/launch-outlook.vbs` passes that link to the helper without showing a console window.
- `helper/focus-outlook.cs` is the helper. It's a single-instance Windows Forms app with no visible window. It uses Win32 window events to follow Firefox and the window title to tell when you leave the Outlook tab.

## Requirements

- Windows 10 or 11
- New Outlook for Windows (`olk.exe`)
- Firefox with vertical tabs
- .NET Framework 4.x, which ships with Windows and includes the C# compiler used by `build.bat`

## Install

### 1. Build and register the helper

1. Download or clone this repo and put it somewhere permanent, for example `C:\Tools\firefox-outlook-dock`. The link handler points at this folder, so don't move it after installing.
2. Run `helper\install.bat`. It compiles `focus-outlook.exe` and registers the `olk:` link handler for your user account. No admin rights needed.

### 2. Set up Firefox

1. In `about:config`, set `widget.windows.window_occlusion_tracking.enabled` to `false`, then **fully restart Firefox**.
   Without this, Firefox reports the tab as hidden whenever Outlook covers it, and Outlook keeps popping back up.
2. Open `firefox/outlook-tab.html` in Firefox (for example `file:///C:/Tools/firefox-outlook-dock/firefox/outlook-tab.html`).
3. Click **Open Outlook**. When Firefox asks how to open the link, tick **Always allow** and confirm.
4. Right-click the tab and choose **Pin Tab**.

### 3. (Optional) Style pinned tabs

1. In `about:config`, set `toolkit.legacyUserProfileCustomizations.stylesheets` to `true`.
2. Open `about:support`, then next to **Profile Folder** click **Open Folder**.
3. Create a folder named `chrome` there and copy `firefox/userChrome.css` into it. If you already have a `userChrome.css`, paste the contents at the end of yours.
4. Restart Firefox.

## Usage

- Select the pinned **Outlook** tab to bring up Outlook. Select another tab to minimize it.
- While you're on the Outlook tab, clicking Firefox's title bar or toolbar hands focus back to Outlook after a short delay. Switch tabs first if you need the address bar.
- While Outlook is focused on its tab, use **Ctrl+Win+Arrow** to snap or move Firefox (Up maximizes, Down restores or minimizes, Left/Right snap to half the screen, and repeating Left/Right moves to the next monitor). Add Shift to move Firefox to another monitor without resizing it.
- To rebuild after editing the helper, run `helper\build.bat`. It stops the running helper first.

## Known issues

- On the Outlook tab, plain Win+Arrow snaps Firefox correctly but also opens the Start menu when you release Win. Use Ctrl+Win+Arrow instead.
- The helper's own snapping doesn't include Windows' quarter-screen snaps, Snap Assist or snap groups.
- To handle Win+Arrow, the helper watches the keyboard system-wide. It only acts on Win+Arrow while Outlook is docked and focused, but some antivirus tools may flag this behavior.
- The minimize and restore animation plays when switching tabs. Windows only lets an app turn this off for itself, so the only fix is the system-wide setting: run `SystemPropertiesPerformance` and untick **Animate windows when minimizing and maximizing**.
- Outlook has a minimum width, so in a very narrow Firefox window it can extend past the page area.

## Troubleshooting

| Problem | Fix |
| --- | --- |
| Outlook stays hidden or off-screen | End `focus-outlook.exe` in Task Manager, then open Outlook from the Start menu. |
| Nothing happens when selecting the tab | Re-run `helper\install.bat`, then reload the pinned tab and allow the `olk:` link again. |
| Outlook pops back up when you minimize it | Check the occlusion setting in Firefox setup step 1 is `false`, then fully restart Firefox. |
| `build.bat` shows errors | Make sure `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe` exists. |
| Need to see what the helper is doing | Create an empty `debug.txt` in the `helper` folder and restart the helper. It logs to `%TEMP%\olk-dock.log`. Delete `debug.txt` to turn logging off. |

## Uninstall

Run `helper\uninstall.bat`, unpin the tab, and delete the folder. If you added the styles, remove them from your `userChrome.css`.

## License

[MIT](LICENSE)
