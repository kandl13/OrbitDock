# OrbitDock 4.0

Pick a Roblox profile, find a game and switch between your open windows on Windows. OrbitDock is an unofficial launcher independent of Roblox.

[Download for Windows](https://github.com/kandl13/OrbitDock/releases/latest) · [All releases](https://github.com/kandl13/OrbitDock/releases) · [MIT license](LICENSE)

**Update notifications** — Open **More → GitHub updates**, enter `kandl13/OrbitDock` and enable startup checks. You choose when to download and install. The 4.0 Windows builds are unsigned.

![OrbitDock home screen with sample profiles](preview.png)

**Multiple windows are experimental.** A second launch may disconnect the first game. OrbitDock can associate a window with a profile, but cannot verify which Roblox account is signed in or whether it is playing. Check the username on Roblox before pressing Play.

## Install

Use Windows 10 or 11 with .NET Framework 4.8, Microsoft Edge and Roblox Player. Choose one distribution from a publisher you trust. A source ZIP contains code, not an installed app.

- **Setup** installs for the current Windows user in `%LOCALAPPDATA%\Programs\OrbitDock`. It adds a Start menu shortcut and offers a desktop shortcut.
- **Portable** runs from a folder of your choice. Extract the Windows ZIP first. Both versions keep profile data on the PC.

Review the release notes and signing status before opening files. A build made with the included build scripts is unsigned by default. If Windows warns about an unknown publisher, check the source before proceeding.

## First game

1. Open OrbitDock before Roblox. Choose **Add account**, give the profile a local name and choose **Save and sign in**.
2. Sign in on the Roblox website in the separate Edge window. Use a different login for each profile. The optional profile link or user ID changes the avatar only.
3. Select a game or choose **Add game** and enter a Roblox game link or place ID. Choose **Join random server**. Use **Save invite** for a private server you have permission to join.
4. Wait until the window links. Double-click its profile to return to it. Correct a mismatch with **Unlink**, then **Link**, and select the right window.
5. To open another profile, review the launch warning. **Switcher** returns to your windows. **Continue in Edge** opens a browser page where you can check the login before playing.

Closing the main window keeps OrbitDock in the system tray. Right-click the tray icon and choose **Exit OrbitDock** to quit. Existing Roblox windows stay open.

## Find your way around

| Goal | Where to go |
| --- | --- |
| Keep a profile at the top | Right-click it and choose **Add favorite**. Drag rows to reorder within each section. |
| Find a running window | Open **Switcher** and search by profile or group. |
| Reuse a window arrangement | In **Arrange**, select a monitor and layout, enter a name and choose **Save as**. Preview before applying. |
| Browse game art | Choose **Cover view**. Set artwork preferences in **Settings**. |
| Make a game night pack | In **Library tools**, open collections, check public games and choose **Export pack**. Friends can preview the pack and add selected places. |
| Open a game page from the desktop | Create a shortcut in **Library tools**. It uses the default browser outside OrbitDock. |
| Look back at sessions | **History** shows linked window time, including idle time and the lobby. **Recent games** lists requests, even if a launch failed. |
| Change the look | In the top **More** menu, choose a light home screen or a custom accent. Secondary dialogs can stay dark. Toggle snow on the home screen. |
| Change language or key bindings | **More → Language and shortcuts**. English and Spanish cover the main interface. Some dialogs and messages remain in English. |
| Hide names for a recording | **More → Streamer mode** masks selected home-screen details. Check your capture before sharing. |
| Diagnose a blocked launch | **More → Troubleshoot**. Review diagnostics before sharing them. |

### Default shortcuts

| Shortcut | Action |
| --- | --- |
| Ctrl + F | Find a game |
| Ctrl + J | Open the window switcher |
| Ctrl + N | Add a game |
| Ctrl + P | Pin or unpin the selected game |
| Ctrl + L | Select the profile’s last requested game |
| Ctrl + D | Toggle a favorite while the account list has focus |
| Ctrl + Up or Down | Move a profile within its section |
| F1 | Quick guide |

## Updates and removal

**More → GitHub updates** accepts a trusted public repository in `owner/repo` format. Choose **Check now** or enable startup checks. A newer stable release can open in your browser. You decide what to download and install. **Verify EXE** checks a local Windows signature. An optional SHA-256 certificate fingerprint can confirm the expected signer. Obtain it independently from the publisher. A file checksum is a different value.

**Settings → Shared updates** can check a trusted synced folder for newer OrbitDock EXEs at startup and every 15 minutes while active. It reads version information only. Keep recipient access read-only and share only release binaries. ZIP contents are not scanned.

Finish playing and exit OrbitDock from the tray before running updated setup or replacing a portable copy. To remove the app, exit, then remove the launcher executable and its shortcuts. The installer does not register an uninstaller. **Sign out in each Edge profile before removing profiles on a shared PC.** Removing the application or a profile label leaves local browser data behind.

## Build and test

Use an interactive Windows desktop with the .NET Framework compiler. From the extracted source directory run these commands in PowerShell.

```powershell
.\build.cmd
.\test.cmd
.\installer\build-installer.cmd
```

The scripts produce `OrbitDock.exe`, a separate `Check.exe` test runner and `installer\OrbitDock-Setup.exe`. Tests use synthetic data under `work` and render previews. Run tests through `test.cmd`. The release EXE launches the app. Test live sign-in, real Roblox windows, artwork, updates and installation separately.

[Privacy and local data](PRIVACY.md) · [Changes](CHANGELOG.md) · [Release checklist](ROADMAP.md) · [Design credits](Design.md)

