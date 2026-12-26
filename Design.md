# OrbitDock 4.0 design notes

The default window is a graphite control desk for choosing an account, game and server. The selected account and game share a mint line. A dot on the avatar reports the window state independently.

1. Spacing — Both lists use 72 px rows, aligned 40 px images and 24 px outside margins at 100% scaling.
2. Color — Graphite replaces the blue surfaces and starfield. Mint, ice blue and amber are available in Settings. The default is mint.
3. Icons — A single-color ringed planet replaces the glossy logo. The search field and private invites have a magnifier and lock.
4. Copy — The header reports manual joining while a player is running. A new profile starts with an account prompt. Safety warnings remain visible near the launch actions.
5. Type — Segoe UI and its Semibold face give game names more emphasis than IDs and account details.
6. Layout — The two lists and launch bar stay in their familiar order. Secondary commands use text buttons. The footer pairs the selected account and game with the launch controls.
7. Details — Shortcut keys have separate keycaps. The list selection stripe, keyboard focus and live window indicator are distinct.
8. Visuals — Original vector landscapes identify games when optional Roblox artwork is off. No image model or prompt was used.
9. Motion — Hover and focus change only the relevant control. Optional snow animates in the header and pauses when minimized or hidden.

The light home screen uses dark green selection marks. The cover browser keeps the artwork and game title together. Favorite profiles have a small star, and linked profiles expose a direct Focus window action.

Preview data is simulated. The tests cover UI state and geometry. Live Roblox behavior has not been verified with this build. It retains the 3.2 manual second-session safeguard.

Design process based on Unslop by Damir Sokolovsky (@heydamir), https://heydamir.design/unslop, CC BY 4.0 https://creativecommons.org/licenses/by/4.0/. Adapted for Windows Forms.

