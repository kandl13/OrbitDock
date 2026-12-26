# Privacy and local data

OrbitDock uses `%LOCALAPPDATA%\FruitCrew` to keep compatibility with earlier releases. Installed and portable copies use the same data for the current Windows user. **Never upload this folder or send it to another player.**

## On this PC

- Each profile opens Edge with a separate browser data directory. Enter credentials only on Roblox. Edge can retain sign-ins, cookies and browsing history after OrbitDock exits or a label is removed.
- Profile names, groups, public IDs, preferences, collections, layout presets, public game links and library titles are stored locally. Saved private invite URLs use Windows data protection for the current user. Titles and other metadata may remain readable. Anyone using the same Windows login may have access.
- The launcher observes local Roblox processes and windows. Associations are estimates and can be corrected. **History** retains up to 500 observations with slot, start time and linked duration. **Clear all history** removes saved observations. A window that remains linked starts a new entry.
- **Library tools → Recent games** stores up to 24 distinct public game URLs requested on this PC. Clear that list separately. The last game selection per profile is stored separately too.
- **Streamer mode** masks profile names, avatars, groups and private server titles on the main screen. Other apps, the clipboard, editors, filenames, game titles and browser windows may reveal information. Check the exact screen or window being recorded.

## Network and files

- Opening Roblox or a server invitation passes the selected destination to Edge. A private link can be visible in the browser, local process arguments or history.
- Artwork is on by default for new users. Public place IDs and supplied avatar IDs go to Roblox thumbnail services. Images load from the Roblox CDN and the launcher keeps them in memory. Turn artwork off in **Settings** to stop new requests.
- Optional GitHub checks contact the public GitHub API for the repository you specify. A user-approved release page opens in a browser. No GitHub token is required. Shared update checks read a selected folder. A cloud sync provider or network drive may transfer files independently.
- **Verify EXE** runs Windows PowerShell to inspect the selected file’s Authenticode signature. Windows can contact certificate services during trust checks. The selected EXE is not launched. A valid signature alone does not establish that a file came from the intended publisher.
- Personal backups can include names, groups, IDs, the theme, public game titles and places. They exclude browser sign-ins and private invite entries. Keep backups private. Game night packs contain public place URLs only. Anyone receiving one learns which games you selected.

## Before sharing or leaving a PC

Review copied diagnostics, logs and screenshots. Never include passwords, session cookies, private server links or personal backups in reports. Sign out in every relevant Edge profile before removing it. Deleting a launcher label, shortcut or EXE does not erase browser data. Use separate Windows accounts for separate users.
