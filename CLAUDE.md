# Roulette: Chase the Zero

A Unity idle/roguelike game. Core loop: land 0 on a European roulette wheel **10 times in a row** to win. Every spin also resolves whatever bets are currently placed on the board. Winnings buy upgrades; there is no penalty for missing zero besides the streak resetting to 0 — this is an idle game, not a punishing one.

## Tech stack

- Unity **6000.3.8f1**, URP 2D template, new Input System only (`activeInputHandler: 1` — legacy `Input` class is disabled).
- UI is built with **UGUI + TextMeshPro** (`TextMeshProUGUI`), not UI Toolkit. TMP's Essential Resources must be imported once per machine: **Window → TextMeshPro → Import TMP Essential Resources**.
- No git repo as of this writing — see the note at the bottom.

## The scene is code-generated, not hand-authored

`Assets/Editor/RouletteSceneBuilder.cs` builds the entire play scene (`Assets/Scenes/RouletteMain.unity`) from scratch via the Unity menu **Roulette → Build Main Scene**. It creates the canvas, camera, EventSystem, every panel/button/row, and wires all component references — nothing in the scene is meant to be dragged together by hand from an empty scene.

**Important workflow rule established with the user**: once the scene exists, positioning/sizing polish happens by hand in the Unity Editor (Scene/Game view, Rect Transform tool). The builder script is only re-run for *structural* changes (new upgrade type, new UI element, rewiring references) — re-running it wipes any manual repositioning, so don't suggest a rebuild for pure layout tweaks the user could do by hand, and don't rebuild unprompted.

If asked to change layout/sizing: edit the relevant constants inside `RouletteSceneBuilder.cs` (search for the panel/row in question — coordinates are hand-computed pixel offsets, not a generic layout system) and tell the user to re-run the menu command.

## Screen layout (reference resolution 1920×1080, `CanvasScaler` ScaleWithScreenSize)

Three columns inside `MainArea` (below a 90px top bar):
- **LeftPanel** (540px): wheel, spin button, result text, last-10-spins history strip.
- **BoardPanel** (1020px): the European betting board (zero + 36 numbers + red/black/odd/even/low-high/dozens/columns) and the chip tray.
- **ShopPanel** (280px): scrolling upgrades list (`ScrollRect` + `VerticalLayoutGroup` + `ContentSizeFitter`).

Column widths were tuned interactively against the user's actual display; check `BuildScene()`'s panel offsets before assuming these numbers if the user has since resized things by hand.

## Script map

**Core** (`Assets/Scripts/Core/`)
- `GameManager.cs` — singleton, owns all persistent state: currency, streak, upgrade levels, per-chip token levels, recent-results history. All upgrade cost/value curves are public arrays on this component (tunable in the Inspector without touching code). Fires `OnStateChanged` / `OnGameWon`.
- `SaveSystem.cs` — JSON save/load to `Application.persistentDataPath/roulette_save.json`. `SaveData` is the serialized shape; keep it in sync with `GameManager` fields.

**Roulette** (`Assets/Scripts/Roulette/`)
- `RouletteData.cs` — European wheel order (37 pockets), color/dozen/column lookups.
- `BetTypes.cs` — `BetType` enum + `BetSelection` struct (payout multipliers, win check).
- `RouletteEngine.cs` — weighted spin RNG (zero-odds upgrade biases it) + winnings calculation.
- `WheelSpinner.cs` — rotates the wheel dial to land on a given number, always spinning the same direction.
- `BetCell.cs` — a single board cell (number/color/dozen/etc). Just data + a background `Image`; no click handling.
- `BettingBoard.cs` — registry of all cells and all chips; highlights winning cells after a spin.
- `BetChip.cs` — a **draggable** chip (`IBeginDragHandler`/`IDragHandler`/`IEndDragHandler`). Each chip has its own `chipIndex` and its own independently-upgradable value (see below). Drag onto a cell to bet there; drag off to clear the bet.
- `ChipUnlockController.cs` — shows/hides chips 2–6 in the tray as the Extra Chips upgrade is bought.
- `SpinController.cs` — drives a spin: resolves the wheel, sums winnings across every currently-placed chip, updates the board highlight and result text.

**UI** (`Assets/Scripts/UI/`)
- `HUDController.cs` — top bar (balance, streak, best streak, zero odds).
- `UpgradeShop.cs` — one row for Zero Odds / Win Multiplier / Extra Chips, plus **one row per chip slot** for that chip's token value (rows for chip 2–6 stay hidden — `rowObject.SetActive(false)` — until that chip is unlocked).
- `HistoryController.cs` — last-10-spins strip, colored per pocket.
- `EndingScreenController.cs` — full-screen win panel, shown once on `OnGameWon`.

## Key design decisions (so you don't re-litigate them)

- **Chips are per-instance, not shared.** There's a base free chip (index 0) plus up to 5 purchasable extra chips (`GameManager.MaxChipSlots = 6`, keep this in sync with `chipCountUpgradeCosts.Length + 1` and the editor script's tray-slot loop). Each chip levels up its own value independently via its own shop row — upgrading chip 1 does not affect chip 2.
- **No loss on a miss.** Landing on non-zero just resets the streak counter to 0; no currency or chip penalty. This is deliberate (idle-game feel).
- **True ending.** Hitting a streak of 10 shows a win screen and locks further spins — not a "keep playing" loop (the user was explicit about this; revisit only if asked).
- **Betting tokens are free to place** — dragging a chip onto a cell doesn't cost currency; only upgrades cost currency (won from bets).
- Upgrade cost curves are deliberately cheap for the Extra Chips track (`{10, 30, 75, 150, 300}`) so multi-chip play is easy to test.

## No git repo yet

This project has never been put under version control (no `.git`, and the `git` CLI isn't even on PATH in this environment as of this writing). If asked to commit/push, that needs sorting out first — see whether git is installed, whether the user wants this repo initialized locally, and whether there's a remote (GitHub, etc.) to push to before attempting anything.
