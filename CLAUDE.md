# Roulette: Chase the Zero ("0 roulette experience")

A Unity idle/roguelike game. Core loop: land 0 on a European roulette wheel **10 times in a row** to win. Every spin also resolves whatever bets are currently placed on the board(s). Winnings buy upgrades; there is no penalty for missing zero besides the streak resetting to 0 — this is an idle game, not a punishing one.

Displayed title (top bar, both scenes, `ProjectSettings.productName`) is **"0 roulette experience"** (lowercase), not the repo/folder name above.

## Tech stack

- Unity **6000.3.8f1**, URP 2D template, new Input System only (`activeInputHandler: 1` — legacy `Input` class is disabled). Use `UnityEngine.InputSystem.Keyboard.current`, never the old `Input` class.
- UI is built with **UGUI + TextMeshPro** (`TextMeshProUGUI`), not UI Toolkit. TMP's Essential Resources must be imported once per machine: **Window → TextMeshPro → Import TMP Essential Resources**.
- Git repo exists, remote `origin` → `https://github.com/Invisibleglass/0-roulette-experience.git`, default branch `main`. First real push after the initial commit was tagged `beta`.

## Two scenes, both code-generated, neither hand-authored

- `Assets/Editor/RouletteSceneBuilder.cs` builds the gameplay scene (`Assets/Scenes/RouletteMain.unity`) via **Roulette → Build Main Scene**.
- `Assets/Editor/MainMenuSceneBuilder.cs` builds the title screen (`Assets/Scenes/MainMenu.unity`) via **Roulette → Build Main Menu Scene**. It's registered first in Build Settings (`insertFirst: true`) so it's the actual boot scene. It duplicates a handful of low-level UI helpers from the other builder rather than sharing them (see that file's own header comment) — the two generated-sprite helpers (`CreateCircleSprite`, `CreateRoundedRectSprite`) write to the *same* `Assets/GeneratedSprites/*.png` paths either builder uses, so whichever runs first creates them.
- Neither scene has `GameManager` marked `DontDestroyOnLoad` — each scene builds its own fresh `GameManager` GameObject, which loads the same on-disk save file in `Awake()`. This is intentional/consistent, not a bug: going Main Menu → Play → (pause) → Main Menu just reloads state each time.

**Important workflow rule established with the user**: once a scene exists, positioning/sizing polish happens by hand in the Unity Editor (Scene/Game view, Rect Transform tool). A builder script is only re-run for *structural* changes (new UI element, rewiring references, new controller field) — re-running it wipes any manual repositioning, so don't suggest a rebuild for pure layout tweaks the user could do by hand, and don't rebuild unprompted. When you *do* change something in a builder script, tell the user to re-run the corresponding menu command — the change won't appear otherwise.

If asked to change layout/sizing: edit the relevant constants inside the builder script (search for the panel/row/board in question — coordinates are hand-computed pixel offsets, not a generic layout system).

## Procedurally-generated sprites must be persisted to disk

Both builders generate a few sprites in code (circle, rounded-rect, hollow frame) rather than using Unity's low-res built-in `Knob.psd`. **`Sprite.Create()` alone is not enough** — an in-memory-only Sprite/Texture2D has no asset GUID, so the reference goes null the next time the scene is saved and reloaded. The established pattern (used by every generator function, e.g. `CreateCircleSprite`, `CreateRoundedRectSprite`, `CreateFrameSprite`): `File.WriteAllBytes` a PNG to `Assets/GeneratedSprites/`, `AssetDatabase.ImportAsset`, configure the `TextureImporter` (sprite mode, border, alpha), then `AssetDatabase.LoadAssetAtPath<Sprite>()`. Reuse this pattern for any future generated sprite.

**This folder must never live under a path containing a folder literally named `Editor`** — Unity strips *everything* inside an `Editor`-named folder from player builds, non-script assets included, not just editor scripts. It originally lived at `Assets/Editor/Generated/` and every rounded-rect/circle/frame sprite in the game (buttons, chips, panels, the wheel dome, sliders, the win-highlight frame) would have silently come back null in an actual build. Moved to `Assets/GeneratedSprites/` for this reason - if you ever relocate it again, keep it outside any `Editor/` path.

## Screen layout (reference resolution 1920×1080, `CanvasScaler` ScaleWithScreenSize, match 0.5)

**RouletteMain**, three columns inside `MainArea` (below a 90px top bar):
- **LeftPanel** (540px): wheel, spin button, result text, last-10-spins history strip (sized/centered to span the same 420px width as the wheel above it).
- **BoardPanel** (1020px): the **Standard Table** stacked directly above the **High Risk Table** (each its own ~430px-tall block via `PinTopStretch`, with a small `BoardStackTopNudge` shifting the pair up so nothing touches the panel's bottom edge). They no longer overlap behind tabs — both are permanently visible and both always resolve bets on every spin.
- **ShopPanel** (280px): scrolling upgrades list (`ScrollRect` + `VerticalLayoutGroup` + `ContentSizeFitter`).

**MainMenu**: just a centered title/subtitle/Play/Settings/How to Play/Quit stack over a felt background, plus the Settings and Tutorial overlays.

Column widths and the board-stack constants were tuned interactively against the user's actual display; check the builder's panel offsets before assuming these numbers if the user has since resized things by hand.

## Script map

**Core** (`Assets/Scripts/Core/`)
- `GameManager.cs` — singleton (not `DontDestroyOnLoad`, see above), owns all persistent state: currency, streak, upgrade levels, per-chip token levels, recent-results history, lifetime earnings, High Risk unlock, tutorial-seen flag. All upgrade cost/value curves and balance numbers (including `highRiskPayoutMultiplier`) are public fields/arrays on this component (tunable in the Inspector without touching code). Fires `OnStateChanged` / `OnGameWon`. Exposes `TrySpendCurrency`/`AddCurrency` for systems (the High Risk chip) that move money outside the normal upgrade-purchase flow.
- `SaveSystem.cs` — JSON save/load to `Application.persistentDataPath/roulette_save.json`. `SaveData` is the serialized shape; keep it in sync with `GameManager` fields.

**Roulette** (`Assets/Scripts/Roulette/`)
- `RouletteData.cs` — European wheel order (37 pockets), color/dozen/column lookups.
- `BetTypes.cs` — `BetType` enum + `BetSelection` struct (payout multipliers, win check).
- `RouletteEngine.cs` — weighted spin RNG (zero-odds upgrade biases it) + winnings calculation (`ComputeWinnings` returns pure profit, not a total-return — see chip resolution below).
- `WheelSpinner.cs` — rotates the wheel dial to land on a given number, always spinning the same direction.
- `BetCell.cs` — a single board cell (number/color/dozen/etc). Data + background `Image` + `highlightOverlay` (a hidden gold frame-sprite `Image`, toggled on/off for winners instead of recoloring the cell).
- `BettingBoard.cs` — registry of cells and chips *for one board*; there are two `BettingBoard` instances now (standard + high risk), each with its own cells/chips/reset button. Highlights winning cells via the overlay, not recoloring.
- `BetChip.cs` — a **draggable** chip (`IBeginDragHandler`/`IDragHandler`/`IEndDragHandler`), refactored to be subclassable: `rt`/`canvasGroup` are `protected`, `IsPlaced`/`PlacedSelection` have `protected set`, and `RefreshColor`/`SetDisplayValue`/`SetDisplayText`/`ReturnToTray`/`OnBeginDrag`/`OnDrag`/`OnEndDrag`/`SnapHome` are `virtual`. Two new polymorphic hooks drive everything downstream: `GetStakeValue()` (what this chip is worth right now) and `ResolveBet(result, multiplier)` (what a spin pays this chip — base implementation returns pure profit and leaves the chip placed for the next spin, since standard tokens are free to place).
- `HighRiskChip.cs` — `BetChip` subclass for the High Risk Table's single chip. Stake amount comes from a `TMP_InputField` (`amountInput`), not a fixed tier. Actually deducts the stake from `GameManager.Currency` via `TrySpendCurrency` the instant it's dropped on a cell; refunds via `AddCurrency` if picked back up or returned to tray before spinning; on `OnDisable` (scene unload/quit) also refunds so money is never silently lost. `ResolveBet` pays `stake + winnings*highRiskPayoutMultiplier` on a win (nothing on a loss, since the stake's already spent) and always clears the bet back to the tray — real-money bets don't silently carry over to the next spin the way free tokens do.
- `ChipUnlockController.cs` — shows/hides standard-table chips 2–6 in the tray as the Extra Chips upgrade is bought.
- `SpinController.cs` — drives a spin: resolves **both** boards (`bettingBoard` + `highRiskBoard`) via each chip's own `ResolveBet`, sums winnings, highlights both boards' winners, updates result text.

**UI** (`Assets/Scripts/UI/`)
- `HUDController.cs` — top bar (balance, streak, best streak, zero odds).
- `UpgradeShop.cs` — one row each for Zero Odds / Win Multiplier / Extra Chips / Ball Speed / **High Risk Table unlock**, plus one row per chip slot for that chip's token value. The High Risk row isn't a leveled upgrade like the others — its own `RefreshHighRiskRow` shows Locked/Ready!/Unlocked and gates the Buy button on `GameManager.HighRiskUnlockAvailable` (lifetime earnings ≥ threshold) separately from affordability.
- `HistoryController.cs` — last-10-spins strip, colored per pocket.
- `EndingScreenController.cs` — full-screen win panel, shown once on `OnGameWon`.
- `PauseMenuController.cs` — Escape opens/closes a pause overlay: Resume / Settings / **How to Play** / Main Menu / Save & Quit. Escape while Settings is open backs out to pause instead of closing everything.
- `MainMenuController.cs` — Play / Settings / **How to Play** / Quit on the title screen.
- `AudioSettingsController.cs` — backs the Master/Music/SFX sliders shown in *both* scenes' Settings panels (each scene wires its own instance to its own sliders). Persists to `PlayerPrefs` (`MasterVolume`/`MusicVolume`/`SfxVolume`). Master already does something real (drives `AudioListener.volume`); Music/SFX just persist for whenever actual audio gets added — there's no audio content yet.
- `HighRiskLockController.cs` — dims (45% alpha) and disables raycasts on the High Risk board's `CanvasGroup` until `GameManager.HighRiskUnlocked`, and relabels its title text to show "(Locked - unlock in Upgrades)".
- `TutorialController.cs` — multi-page "How to Play" modal (Back/Next/X, page counter). Page content is a hardcoded array inside this file — edit it there, not in the builder scripts. `autoShowOnStart` is only `true` on the Main Menu's instance (pops itself open once, the first time `GameManager.HasSeenTutorial` is false); the pause menu's instance is manual-open only. Closing (any button, including X) calls `GameManager.MarkTutorialSeen()`, which is **not** cleared by Reset Save — seeing the tutorial isn't "progress" worth making a returning player redo.

## Key design decisions (so you don't re-litigate them)

- **Chips are per-instance, not shared.** Standard table: a base free chip (index 0) plus up to 5 purchasable extra chips (`GameManager.MaxChipSlots = 6`, keep in sync with `chipCountUpgradeCosts.Length + 1` and the tray-slot loop). Each levels up its own value independently. The High Risk Table has exactly one chip with a player-typed value instead of a tier.
- **No loss on a miss** (standard table). Landing on non-zero just resets the streak counter to 0; no currency or chip penalty — deliberate idle-game feel. **The High Risk Table is the one place real money is actually at risk** — that's its entire point, don't accidentally make it free too.
- **True ending.** Hitting a streak of 10 shows a win screen and locks further spins — not a "keep playing" loop (user was explicit about this).
- **Standard-table betting tokens are free to place**; High Risk Table bets actually cost currency at placement time and pay `2×` (tunable via `highRiskPayoutMultiplier`) the standard payout formula on a win, on top of the stake being returned.
- **High Risk Table unlock** costs `highRiskUnlockCost` (default $500) but the Buy button only becomes enabled once lifetime earnings (`GameManager.TotalCurrencyEarned`, which only ever grows — spending on upgrades doesn't undo qualifying for the unlock) reach `highRiskUnlockEarningsThreshold` (default $1000).
- Upgrade cost curves are deliberately cheap for the Extra Chips track (`{10, 30, 75, 150, 300}`) so multi-chip play is easy to test.
- Win-highlighting is a hidden gold frame-sprite overlay toggled on/off per cell, never a full recolor of the cell — keeps the cell's own red/black/green readable while it's highlighted.

## Current state

First real push (beyond the initial commit) is tagged **`beta`** on `origin/main`. Since the initial commit this added: the Main Menu scene, pause menu + Settings (volume sliders, not yet wired to actual audio), a full visual redesign of the wheel/board/chips, chip-stack totals + Reset Bets, the High Risk Table, and the "How to Play" tutorial. The `desktop images/` folder (app-icon PNGs, generated outside the Unity asset pipeline via a standalone PowerShell/GDI+ script) is intentionally **not** committed — it's not a project asset.
