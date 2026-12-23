# Unity Slot Machine Game

A 3-reel classic slot machine game built in **Unity 6 (`6000.7.0f1`)** with URP and uGUI for the Unity Developer Intern assignment.

- **Play Online (Unity Play)**: https://play.unity.com/en/games/03d73e8f-8a97-426b-b9f7-4c3cab05cb31/slot-machine
- **WebGL Build ZIP**: [`Build/WebGL.zip`](https://github.com/AbhiramRavula/Unity_Slot_Game_Assignment-Abhiram/blob/main/Build/WebGL.zip)

---

## Game Overview

- **3-Reel Classic Gameplay**: Pull the physical lever on the right of the cabinet, click **SPIN**, or press `Space` / `Enter` to spin.
- **Smooth Reel Animations**: Reels perform an upward anticipation nudge, scroll continuously inside `RectMask2D` windows, stop left-to-right with staggered timing, and settle with a mechanical overshoot `AnimationCurve`.
- **Fair Weighted RNG**: Outcomes are rolled using `SlotOutcomeEvaluator` backed by `IRandomNumberGenerator` (`SystemRandomGenerator` at runtime) and configurable `SymbolDefinition` weights.
- **Paytable & Betting**:
  | Symbol | Weight | 3-of-a-Kind Payout |
  | --- | --- | --- |
  | **Lucky 7** (`slot-symbol1`) | 10 | **50x Bet** |
  | **Triple BAR** (`slot-symbol4`) | 20 | **20x Bet** |
  | **Golden Bell** (`slot-symbol3`) | 30 | **10x Bet** |
  | **Cherry** (`slot-symbol2`) | 40 | **5x Bet** |
- **Credits & Refill Modal**: Adjust bets (`10 / 25 / 50 / 100`) with `-` / `+` buttons. If your balance drops below the minimum bet, a Yes/No modal lets you refill credits.

---

## Bonus Features & Game Feel

1. **Lucky 77 Free Respin**: Landing two **Lucky 7** symbols on Reels 1 & 2 holds them in place and automatically awards a free suspense respin on Reel 3.
2. **Win Streak Multiplier**: Consecutive wins build a streak multiplier (up to `3x`) applied to payouts.
3. **Near-Miss Reel 3 Suspense**: When Reels 1 & 2 land on a matching pair, Reel 3 pauses briefly (`0.55s`) with a `"MATCHING PAIR! HOLD ON..."` prompt before stopping.
4. **Quick-Stop**: Clicking **STOP** (or pressing `Space`/`Enter`) mid-spin accelerates the staggered stop sequence.
5. **uGUI Win Celebration**: Pop-in celebration banner, pulsing winning symbols, and a 2-wave uGUI golden sparkle burst.
6. **Rolling Credit Counter & Persistence**: Credits smoothly animate up/down on changes and persist across sessions via `PlayerPrefs` (`SlotGame_Credits`, `SlotGame_BestWin`).
7. **Procedural Retro Audio**: Synthesized `.wav` SFX (`lever_pull`, `reel_tick`, `reel_stop`, `respin_chime`, `win_fanfare`) with a HUD mute toggle.

---

## Project Structure

```text
Assets/
├── Animations/          # Animation clips & controllers
├── Docs/                # Assignment specification
├── Prefabs/             # SlotMachineRig.prefab
├── Scenes/              # SampleScene.unity
├── Scripts/
│   ├── Audio/           # AudioFeedbackController
│   ├── Config/          # SymbolDefinition, PaytableConfig, SlotMachineConfig (ScriptableObjects)
│   ├── Core/            # IRandomNumberGenerator, SlotOutcomeEvaluator, WalletManager, SlotGameState
│   ├── Editor/          # SlotSpriteSetup, ProceduralSfxGenerator, SlotSceneBuilder
│   ├── Machine/         # SlotMachineController, ReelView, LeverController
│   └── UI/              # SlotHUDView, PaytablePopupView, ConfirmPopupView, WinCelebrationView
├── Sounds/              # Generated retro .wav SFX clips
├── Sprites/             # Provided slot machine & UI sprites
├── Tests/EditMode/      # SlotGameTests (NUnit unit tests)
└── UI/                  # Symbol_*.asset, PaytableConfig.asset, SlotMachineConfig.asset
Build/
└── WebGL/               # Playable WebGL build
```

---

## Automated Tests

EditMode unit tests in `Assets/Tests/EditMode/SlotGameTests.cs` verify:
- 3-of-a-kind payout math (`Evaluate_ThreeOfAKind_AwardsExpectedBasePayout`)
- Streak multiplier scaling & cap (`Evaluate_StreakMultiplier_CapsAtMaxStreak`)
- Lucky 77 Free Respin trigger & non-recursion (`Evaluate_TwoJackpots_TriggersFreeRespinOnlyWhenAllowed`)
- Weighted RNG statistical distribution over 10,000 spins (`RollSpinOutcome_RespectsWeightedDistributionOverManySpins`)
- Wallet bet bounds & insufficient-funds protection (`WalletManager_EnforcesBetBoundsAndInsufficientFunds`)

Run via **Window > General > Test Runner > EditMode > Run All**.

---

## Instructions to Run the WebGL Build

Unity WebGL builds require an HTTP server (browsers block `file://` WebAssembly loading).

1. Open a terminal in the WebGL build folder:
   ```bash
   cd Build/WebGL
   ```
2. Start a local static server:
   - **Python 3**:
     ```bash
     python -m http.server 8080
     ```
   - **Node.js**:
     ```bash
     npx serve .
     ```
3. Open `http://localhost:8080` in your browser.

---

## Thought Process & Approach

- **RNG-First Determinism**: Rather than letting frame-rate-dependent physics decide reel stops, `SlotOutcomeEvaluator` rolls the fair weighted outcome at spin start, and `ReelView` smoothly animates to land on that exact symbol. This guarantees consistent odds across desktop and WebGL.
- **OOP & Testability**: Pure C# domain logic (`Core/`) has zero `MonoBehaviour` dependencies, allowing fast EditMode NUnit tests without entering Play Mode.
- **Data-Driven Tuning**: All symbol weights, payout multipliers, bet steps, and spin curves live in `ScriptableObject` assets under `Assets/UI/` for quick iteration without code edits.
