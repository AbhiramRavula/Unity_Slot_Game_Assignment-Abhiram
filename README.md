# Unity Slot Machine Game

A 3-reel classic slot machine game built in **Unity 6 (`6000.7.0f1`)** for the Unity Developer Intern assignment.

---

## Game Overview

- **3-Reel Classic Gameplay**: Pull the physical lever, click **SPIN**, or press `Space` / `Enter` to spin all three reels.
- **Smooth Reel Animations**: Reels perform an upward anticipation nudge, scroll continuously inside masked windows (`RectMask2D`), stop left-to-right with staggered timing, and settle with a mechanical overshoot curve.
- **Fair Weighted RNG**: Outcomes are rolled using `SlotOutcomeEvaluator` backed by an injectable `IRandomNumberGenerator` (`SystemRandomGenerator` at runtime) and configurable `SymbolDefinition` weights.
- **Paytable & Betting**:
  - **Lucky 7 (`slot-symbol1`)**: `50x` Bet
  - **Triple BAR (`slot-symbol4`)**: `20x` Bet
  - **Golden Bell (`slot-symbol3`)**: `10x` Bet
  - **Cherry (`slot-symbol2`)**: `5x` Bet
- **Credits & Refill Modal**: Adjust bets (`10 / 25 / 50 / 100`) and refill credits via a Yes/No popup if your balance drops below the minimum bet.

---

## Bonus Features

1. **Lucky 77 Free Respin**: Landing two **Lucky 7** symbols on Reels 1 & 2 holds them in place and automatically awards a free suspense respin on Reel 3.
2. **Win Streak Multiplier**: Consecutive wins build a streak multiplier (up to `3x`) applied to your payout.
3. **Quick-Stop**: Clicking **STOP** (or pressing `Space`) while reels are spinning accelerates the staggered stop sequence.
4. **Procedural Retro Audio**: Lightweight WAV sound effects for lever pull, reel ticks, reel stops, respin chime, and win fanfare with a HUD mute toggle.

---

## Thought Process & Architecture

The codebase is organized with clean Object-Oriented separation of concerns:

- **`Assets/Scripts/Config/`** (`ScriptableObject`s): `SymbolDefinition`, `PaytableConfig`, and `SlotMachineConfig` keep game balance, weights, and animation curves designer-editable without code changes.
- **`Assets/Scripts/Core/`** (Pure C# Domain): `IRandomNumberGenerator`, `SlotOutcomeEvaluator`, `WalletManager`, and `SlotGameState` contain zero `MonoBehaviour` dependencies, enabling fast EditMode unit testing (`Assets/Tests/EditMode/SlotGameTests.cs`).
- **`Assets/Scripts/Machine/`** (Presentation & Animation): `SlotMachineController` runs the spin state machine (`Idle -> Spinning -> Stopping -> Respinning -> Celebrating`), coordinating `ReelView` pooling/easing and `LeverController`.
- **`Assets/Scripts/UI/` & `Assets/Scripts/Audio/`**: Decoupled HUD (`SlotHUDView`), modals (`PaytablePopupView`, `ConfirmPopupView`), win celebration (`WinCelebrationView`), and `AudioFeedbackController`.

**Key Design Decision (RNG-First Determinism)**: Rather than relying on physics/frame-rate luck to decide where a reel stops, `SlotOutcomeEvaluator` determines the fair RNG outcome at spin start, and `ReelView` smoothly animates to land on that exact symbol. This guarantees consistent odds regardless of frame rate or browser performance.

---

## Instructions to Run the WebGL Build

Unity WebGL builds require an HTTP server (browsers block `file://` WebAssembly loading).

1. Navigate to the build directory:
   ```bash
   cd Build/WebGL
   ```
2. Start any local static server, for example:
   - **Python 3**:
     ```bash
     python -m http.server 8080
     ```
   - **Node.js**:
     ```bash
     npx serve .
     ```
3. Open your browser and visit `http://localhost:8080`.
