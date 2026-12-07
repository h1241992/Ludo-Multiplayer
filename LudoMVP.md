# Ludo MVP — Multiplayer Architecture, WebSocket Protocol & Implementation Guide

A production-structured **2D Multiplayer Ludo** implementation built with an **authoritative ASP.NET Core (.NET 10) WebSocket server** and a **procedural Unity 2D client** (`Unity 6` / `6000.3.26f1`).

The server owns all match state, matchmaking queues, dice RNG, move validation, turn timers, and capture resolution in memory over a **1D-indexed board model**, while the Unity client acts purely as an intent sender and visual renderer with zero external art dependencies.

---

## Table of Contents

- [Quick Start (Run Locally)](#quick-start-run-locally)
- [1. Scope & Core Gameplay Rules](#1-scope--core-gameplay-rules)
- [2. Board Representation (Relative vs. Global Indexing)](#2-board-representation-relative-vs-global-indexing)
- [3. System Architecture](#3-system-architecture)
- [4. WebSocket Message Protocol Overview](#4-websocket-message-protocol-overview)
- [5. JSON Envelope & Shared DTO Schemas](#5-json-envelope--shared-dto-schemas)
- [6. Client-to-Server (C2S) Event Schemas](#6-client-to-server-c2s-event-schemas)
- [7. Server-to-Client (S2C) Event Schemas](#7-server-to-client-s2c-event-schemas)
- [8. Serialization Rules (.NET & Unity)](#8-serialization-rules-net--unity)
- [9. Server Concurrency, Timers & Disconnect Policy](#9-server-concurrency-timers--disconnect-policy)
- [10. Unity 2D Gameplay & Canvas UI Architecture](#10-unity-2d-gameplay--canvas-ui-architecture)
- [11. Repository & Script Structure](#11-repository--script-structure)
- [12. Rule Engine Edge-Case Matrix & Test Suite](#12-rule-engine-edge-case-matrix--test-suite)

---

## Quick Start (Run Locally)

### Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download) (Server & Test Suite)
- [Unity 6 (`6000.3.26f1`)](https://unity.com/releases/editor/archive) (2D Client; packages `com.unity.nuget.newtonsoft-json`, `com.unity.ugui` / TextMeshPro, and `com.unity.multiplayer.playmode` are declared in `Ludo_Client_Unity/Packages/manifest.json`)

### 1. Start the Authoritative Server

From the repository root:

```bash
dotnet run --project Ludo_Server
```

The server listens on `http://localhost:5000` (configured in `Ludo_Server/Properties/launchSettings.json`) and accepts WebSocket upgrades at `ws://localhost:5000/ws`.

### 2. Run the Automated Test Suite

```bash
dotnet test
```

Runs the xUnit suite in `Ludo_Server.Tests` covering serialization, rule engine edge cases, room concurrency, message routing, and end-to-end WebSocket matches (**37 tests**).

### 3. Launch the Unity Client

1. Open `Ludo_Client_Unity/` in Unity Hub (`6000.3.26f1`).
2. Open `Assets/_LudoMVP/Scenes/LudoMain.unity` (or regenerate the procedural board and UI canvas at any time via the menu bar: **Ludo → Setup LudoMain Scene**).
3. Press **Play**, enter a display name, choose **2 Players** or **4 Players**, and click **Play Now**.

### 4. Test Multiplayer Immediately (CLI Bots or Multi-Instance)

**Option A — Play vs. Built-in CLI Bot(s):**
`Ludo_Server` includes an autonomous WebSocket bot runner (`--bot <Name> <PlayerCount> [WsUrl]`):

```bash
# Join a 2-player match against the Unity client
dotnet run --project Ludo_Server --no-build -- --bot YellowBot 2

# Or launch 3 bots to test a full 4-player match with 1 Unity client
dotnet run --project Ludo_Server --no-build -- --bot BotGreen 4
dotnet run --project Ludo_Server --no-build -- --bot BotYellow 4
dotnet run --project Ludo_Server --no-build -- --bot BotBlue 4
```

**Option B — Multiple Unity Clients:**
Use Unity's **Multiplayer Play Mode** window (`com.unity.multiplayer.playmode` is pre-installed) to run two or more Unity editors side by side against `ws://localhost:5000/ws`.

---

## 1. Scope & Core Gameplay Rules

### Implemented (MVP)

- **Matchmaking:** Quick Play queues for **2-player** and **4-player** rooms that auto-start once filled.
- **Networking:** Native `System.Net.WebSockets` on both .NET 10 and Unity, exchanging UTF-8 JSON envelopes over `/ws`.
- **Storage:** Purely in-memory room state (`ConcurrentDictionary`) — zero database setup required.
- **Core Ludo Rules:**
  - Roll a `6` to move a token out of the starting yard (`-1` → `0`).
  - Clockwise movement along the 52-tile outer ring (`0–50`) into the player's isolated home column (`51–55`) and final home triangle (`56`).
  - Multiple tokens (friendly or mixed on safe tiles) coexist on the same tile without forming blockades.
  - Landing on an opponent on a non-safe tile captures one opponent token (returning it to `-1`) and grants a bonus roll.
  - **8 safe tiles** (4 colored spawn tiles + 4 star tiles) immune to capture.
  - **Bonus rolls** awarded on rolling `6`, capturing an opponent, or landing a token on `56` (provided the match has not ended).
  - **Three consecutive `6`s** immediately forfeit the turn.
  - **Exact roll required** to enter the finished home triangle (`56`); overshoots are illegal.
  - **Auto-execution:** When only `1` valid token move exists, the server waits `1000ms` (allowing the dice animation to finish) and executes the move automatically.
  - **AFK Turn Timer & Fast-Forward:** `15s` turn timer auto-rolls or auto-moves without kicking players; disconnected players fast-forward in `1000ms` so remaining players never stall.

### Intentionally Out of Scope (Post-MVP)

- Persistent accounts, authentication, friend invite codes, in-game chat/emotes, persistent leaderboards, and mid-game reconnection token recovery.

---

## 2. Board Representation (Relative vs. Global Indexing)

Rather than storing 2D grid coordinates on the server, Ludo is modeled as a **1D linear track**. Tracking two integers per token makes move validation and capture checks completely deterministic:

| Coordinate Type | Range | Purpose on Server & Client |
| :--- | :--- | :--- |
| **Yard State** | `-1` | Token is locked in its base; requires a roll of `6` to enter Relative Step `0`. |
| **Relative Step** | `0` to `56` | Distance traveled from the player's own spawn tile. `0–50` = main outer ring, `51–55` = colored home column, `56` = finished center triangle. |
| **Global Track Index** | `0` to `51` | Used **only** when `RelativeStep` is `0–50` to check captures and safe zones. Returns `-1` for Yard (`-1`) and Home Stretch (`51–56`). |

- **Global Index Formula:**

  ```csharp
  GlobalIndex = (RelativeStep + SeatOffset[SeatIndex]) % 52
  ```

- **Safe Tile Indices (Global):** `{ 0, 8, 13, 21, 26, 34, 39, 47 }` (the 4 colored spawn tiles + 4 star tiles).
- **Unity Mapping:** `WaypointResolver` stores `52` main-track `Transform`s, `4 × 4` yard `Transform`s, and `4 × 6` home-stretch `Transform`s.

### 2.1 Seat Offsets & 2-Player vs. 4-Player Assignment

| Seat Index | Color | Seat Offset | Spawn Global Index | Active in 2-Player? | Active in 4-Player? |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `0` | Red | `0` | `0` | Yes | Yes |
| `1` | Green | `13` | `13` | No | Yes |
| `2` | Yellow | `26` | `26` | Yes | Yes |
| `3` | Blue | `39` | `39` | No | Yes |

- **2-Player Diagonal Seating:** Players are strictly placed in opposite diagonal corners — **Seat 0 (Red, offset `0`)** and **Seat 2 (Yellow, offset `26`)** — keeping starting positions equidistant (`26` tiles apart).
- **4-Player Seating:** All four seats (`0, 1, 2, 3` with offsets `0, 13, 26, 39`) are populated.

### 2.2 Token Coexistence & Capture Resolution

- **No Blockades:** Any token may pass over or land on a tile regardless of how many friendly or opposing tokens are already present.
- **Capture on Non-Safe Tiles:** Landing on a non-safe global index (`0–51`) occupied by one or more opponent tokens captures **one** opponent token (sending it to `-1` Yard) and sets `earnedBonusRoll = true`.
- **Visual Stacking:** When multiple tokens share a waypoint in Unity, `TileStackingOrganizer` scales them down (`0.72x`, `0.62x`, `0.52x`) and applies micro-offsets so every token stays visible and clickable.

---

## 3. System Architecture

```mermaid
sequenceDiagram
    participant C1 as Unity Client (Seat 0)
    participant S as .NET WebSocket Server (LudoRoom)
    participant C2 as Opponent / CLI Bot (Seat 2)

    C1->>S: JoinMatch { displayName, preferredPlayers: 2 }
    C2->>S: JoinMatch { displayName, preferredPlayers: 2 }
    S-->>C1: MatchStarted (localSeatIndex: 0)
    S-->>C2: MatchStarted (localSeatIndex: 2)
    S-->>C1: TurnStarted (activeSeatIndex: 0)
    S-->>C2: TurnStarted (activeSeatIndex: 0)

    C1->>S: RollDice {}
    S-->>C1: DiceRolled { diceValue, validTokenIds, isAutoMove }
    S-->>C2: DiceRolled { diceValue, validTokenIds, isAutoMove }

    alt validTokenIds.Length == 1 (isAutoMove: true)
        Note over S: Wait 1000ms for dice animation
        S-->>C1: BoardUpdated (auto-executed)
        S-->>C2: BoardUpdated (auto-executed)
    else validTokenIds.Length >= 2 (isAutoMove: false)
        C1->>S: SelectToken { tokenId }
        S-->>C1: BoardUpdated { fromStep, toStep, capturedToken, earnedBonusRoll }
        S-->>C2: BoardUpdated { fromStep, toStep, capturedToken, earnedBonusRoll }
    end
```

### 3.1 .NET Server (3 Core Layers)

1. **WebSocket Middleware & Connection Manager (`Networking/`):**
   - Accepts HTTP WebSocket upgrades on `/ws`.
   - Assigns an ephemeral `playerId` (`Guid`), maintains the socket receive loop in `WebSocketMiddleware`, and protects outbound frames with a per-connection `SemaphoreSlim(1, 1)` send lock in `PlayerConnection`.
2. **Room & Matchmaking Service (`Matchmaking/RoomManager.cs`):**
   - Maintains active rooms in a `ConcurrentDictionary<string, LudoRoom>` alongside separate `2P` and `4P` queues.
   - Spins up a `LudoRoom` once a queue fills, assigns seats (`[0, 2]` or `[0, 1, 2, 3]`), and disposes finished/empty rooms.
3. **Authoritative Rule Engine & Room State Machine (`Engine/`):**
   - Transitions cleanly across `WaitingForPlayers` → `WaitingForRoll` → `WaitingForMove` → `GameOver`.
   - Generates server-side dice rolls (`Random.Shared.Next(1, 7)`) and calculates `validTokenIds[]` via stateless `LudoBoardEngine`.

#### Single Valid Move Auto-Execution Rules

| `validTokenIds.Length` | `isAutoMove` | Server Behavior | Unity Client Behavior |
| :--- | :--- | :--- | :--- |
| **`0` (No moves)** | `false` | Broadcasts `DiceRolled`, waits `1000ms`, then advances turn and broadcasts `TurnStarted`. | Plays dice roll animation; shows no token highlights. |
| **`1` (Single move)** | `true` | Broadcasts `DiceRolled`, waits `1000ms`, then auto-executes `validTokenIds[0]` and broadcasts `BoardUpdated`. | Plays dice roll animation; skips click prompt and animates the `BoardUpdated` move. |
| **`2–4` (Choice required)** | `false` | Enters `WaitingForMove`, broadcasts `DiceRolled`, and starts the `15s` move timer waiting for `SelectToken`. | Plays dice roll animation, enables `CircleCollider2D`, and pulses rings/arrows on `validTokenIds[]`. |

#### 15-Second Turn Timer & Non-Kick AFK Auto-Play

- Every `WaitingForRoll` and `WaitingForMove` (`validTokenIds.Length > 1`) phase starts a `15s` timer managed by `TurnTimerService`.
- **Manual input in time:** Cancels the active `CancellationTokenSource`, increments `TurnStepId`, and processes the action.
- **Timeout in `WaitingForRoll`:** Automatically rolls the dice for `ActiveSeatIndex`.
- **Timeout in `WaitingForMove`:** Automatically selects `validTokenIds[0]` and broadcasts `BoardUpdated`.
- **No AFK Kick Policy:** Players are never kicked for timeouts; they can resume manual control on any subsequent turn.

### 3.2 Unity 2D Client (3 Core Layers)

1. **WebSocket Client & Main-Thread Dispatcher (`Networking/`):**
   - Uses `System.Net.WebSockets.ClientWebSocket`.
   - Background socket reads enqueue raw JSON strings into `MainThreadDispatcher` (`ConcurrentQueue<Action>` drained in `Update()`), ensuring all Unity UI and `Coroutine` work runs strictly on the main thread.
2. **Game Session Presenter (`Core/GameSessionController.cs`):**
   - Subscribes to `ClientMessageRouter` events and orchestrates board + UI updates.
   - Waits for dice roll animations to complete before triggering token movement animations and enabling/disabling turn interactivity.
3. **Procedural 2D Board & Waypoint Animator (`Board2D/`):**
   - `BoardOrientationController` rotates `BoardRoot` around Z so the local player's home yard always sits at the bottom-left while keeping pawn sprites upright.
   - `TokenMovementAnimator` hops tokens tile-by-tile along `WaypointResolver` transforms and slides captured opponent pieces back to `-1`.

---

## 4. WebSocket Message Protocol Overview

| Direction | `eventType` | Payload Contents | Action |
| :--- | :--- | :--- | :--- |
| **C2S** | `JoinMatch` | `displayName`, `preferredPlayers` (`2` or `4`) | Joins `2P`/`4P` queue or starts a full room. |
| **S2C** | `MatchStarted` | `roomId`, `localSeatIndex`, `activeSeatIndex`, `players[]` | Client rotates board, populates HUD cards, and resets 16 tokens to yards. |
| **S2C** | `TurnStarted` | `activeSeatIndex`, `consecutiveSixes`, `turnDurationSeconds` | Client updates HUD highlight/banner and enables Roll button only for active seat. |
| **C2S** | `RollDice` | `{}` (empty object) | Server verifies active seat and `WaitingForRoll` state, then rolls `1–6`. |
| **S2C** | `DiceRolled` | `seatIndex`, `diceValue`, `validTokenIds[]`, `isAutoMove`, `threeSixesPenalty`, `moveTimeoutSeconds` | All clients animate dice; if `isAutoMove == false`, local player highlights valid tokens. |
| **C2S** | `SelectToken` | `tokenId` (`0–3`) | Server validates `tokenId` in `validTokenIds[]`, updates state, resolves captures. |
| **S2C** | `BoardUpdated` | `seatIndex`, `tokenId`, `fromStep`, `toStep`, `toGlobalIndex`, `capturedToken?`, `earnedBonusRoll` | All clients hop token step-by-step and return any captured token to its yard. |
| **S2C** | `PlayerConnectionChanged` | `seatIndex`, `isConnected` | Clients toggle the `"Auto-Play / Offline"` indicator on the player's HUD card. |
| **S2C** | `MatchEnded` | `winnerSeatIndex`, `reason` | Displays victory popup (`AllTokensHome` or `OpponentsDisconnected`) and closes room. |
| **S2C (Unicast)** | `Error` | `errorCode`, `message` | Logs/surfaces rejected invalid client action. |

---

## 5. JSON Envelope & Shared DTO Schemas

Every frame uses a root `WsEnvelopeDto` wrapping a concrete event payload so receivers can inspect `eventType` before deserializing `data`. Client-to-server payloads carry **intent only** (never `playerId`, `seatIndex`, dice values, or coordinates).

### 5.1 Root Message Envelope (`WsEnvelopeDto`)

| Field Name | Type | Required | Description |
| :--- | :--- | :--- | :--- |
| `eventType` | `string` | Yes | Discriminator identifying the message (e.g., `"RollDice"`, `"BoardUpdated"`). |
| `timestamp` | `long` | Yes | UTC Unix timestamp in milliseconds. |
| `data` | `object` | Yes | Event-specific JSON object payload. |

```json
{
  "eventType": "SelectToken",
  "timestamp": 1793074680000,
  "data": {
    "tokenId": 2
  }
}
```

### 5.2 Shared Sub-DTOs

#### `PlayerStateDto`

Represents one seat (`0 = Red`, `1 = Green`, `2 = Yellow`, `3 = Blue`).

| Field Name | Type | Description |
| :--- | :--- | :--- |
| `playerId` | `string` | Ephemeral session ID assigned on connect. |
| `seatIndex` | `int` | `0–3` (determines spawn offset: `0, 13, 26, 39`). |
| `displayName` | `string` | Player name rendered on HUD cards and banners. |
| `isConnected` | `bool` | `true` while socket is open; `false` when disconnected (fast-forward auto-play). |
| `tokenSteps` | `int[4]` | Relative step per token (`-1` = Yard, `0–50` = Main Ring, `51–55` = Home Column, `56` = Finished). |

#### `CapturedTokenDto`

Populated inside `BoardUpdatedDto` when a move sends an opponent token back to its yard.

| Field Name | Type | Description |
| :--- | :--- | :--- |
| `seatIndex` | `int` | Seat (`0–3`) of the captured token's owner. |
| `tokenId` | `int` | Captured token index (`0–3`). |
| `fromGlobalIndex` | `int` | Global track tile (`0–51`) where capture occurred. |
| `toStep` | `int` | Always `-1` (returned to yard). |

---

## 6. Client-to-Server (C2S) Event Schemas

The server resolves the sender solely from the `PlayerConnection` associated with the WebSocket, preventing seat or identity spoofing.

### 6.1 `JoinMatchRequestDto` (`eventType: "JoinMatch"`)

Sent right after the WebSocket handshake succeeds.

| Field Name | Type | Constraints | Description |
| :--- | :--- | :--- | :--- |
| `displayName` | `string` | `1–16` chars (defaults to `Player_<id>` if blank) | Name shown on HUD cards. |
| `preferredPlayers` | `int` | `2` or `4` | Target room size (`2` uses Seats `0 & 2`; anything else queues for `4`). |

```json
{
  "eventType": "JoinMatch",
  "timestamp": 1793074681000,
  "data": {
    "displayName": "Hari",
    "preferredPlayers": 4
  }
}
```

### 6.2 `RollDiceRequestDto` (`eventType: "RollDice"`)

Sent when the active player taps the dice button. Contains **no fields**.

```json
{
  "eventType": "RollDice",
  "timestamp": 1793074685000,
  "data": {}
}
```

### 6.3 `SelectTokenRequestDto` (`eventType: "SelectToken"`)

Sent when the active player taps one of their highlighted tokens (`validTokenIds.Length > 1`).

| Field Name | Type | Constraints | Description |
| :--- | :--- | :--- | :--- |
| `tokenId` | `int` | `0–3` | Must be present in the server's `validTokenIds` for the current roll. |

```json
{
  "eventType": "SelectToken",
  "timestamp": 1793074688000,
  "data": {
    "tokenId": 0
  }
}
```

---

## 7. Server-to-Client (S2C) Event Schemas

### 7.1 `MatchStartedDto` (`eventType: "MatchStarted"`)

Sent individually to each room participant (customized with their `localSeatIndex`).

| Field Name | Type | Description |
| :--- | :--- | :--- |
| `roomId` | `string` | Unique match room identifier. |
| `localSeatIndex` | `int` | Receiving client's assigned seat (`0–3`), used to rotate the board locally. |
| `activeSeatIndex` | `int` | Seat taking the opening turn. |
| `players` | `PlayerStateDto[]` | Initial states for all active players in the room. |

```json
{
  "eventType": "MatchStarted",
  "timestamp": 1793074682000,
  "data": {
    "roomId": "room_8f92a",
    "localSeatIndex": 0,
    "activeSeatIndex": 0,
    "players": [
      {
        "playerId": "p_101",
        "seatIndex": 0,
        "displayName": "Hari",
        "isConnected": true,
        "tokenSteps": [-1, -1, -1, -1]
      },
      {
        "playerId": "p_102",
        "seatIndex": 2,
        "displayName": "YellowBot",
        "isConnected": true,
        "tokenSteps": [-1, -1, -1, -1]
      }
    ]
  }
}
```

### 7.2 `TurnStartedDto` (`eventType: "TurnStarted"`)

Broadcast at the start of every turn (including bonus turns).

| Field Name | Type | Description |
| :--- | :--- | :--- |
| `activeSeatIndex` | `int` | Seat (`0–3`) currently allowed to roll. |
| `consecutiveSixes` | `int` | `0`, `1`, or `2` (for streak indicator pips). |
| `turnDurationSeconds` | `int` | Countdown before server auto-rolls (`15` for connected players). |

```json
{
  "eventType": "TurnStarted",
  "timestamp": 1793074683000,
  "data": {
    "activeSeatIndex": 0,
    "consecutiveSixes": 0,
    "turnDurationSeconds": 15
  }
}
```

### 7.3 `DiceRolledDto` (`eventType: "DiceRolled"`)

Broadcast immediately after a roll (manual, timeout auto-roll, or fast-forward).

| Field Name | Type | Description |
| :--- | :--- | :--- |
| `seatIndex` | `int` | Seat that rolled. |
| `diceValue` | `int` | Server RNG output (`1–6`). |
| `validTokenIds` | `int[]` | Legal token IDs (`0–3`), or `[]` if blocked / third consecutive `6`. |
| `isAutoMove` | `bool` | `true` when `validTokenIds.Length == 1`; server will emit `BoardUpdated` after `1000ms`. |
| `threeSixesPenalty` | `bool` | `true` if this was a third consecutive `6` (turn forfeited). |
| `moveTimeoutSeconds` | `int` | `15` when `validTokenIds.Length > 1`; `0` otherwise. |

```json
{
  "eventType": "DiceRolled",
  "timestamp": 1793074686000,
  "data": {
    "seatIndex": 0,
    "diceValue": 6,
    "validTokenIds": [0, 1, 2, 3],
    "isAutoMove": false,
    "threeSixesPenalty": false,
    "moveTimeoutSeconds": 15
  }
}
```

### 7.4 `BoardUpdatedDto` (`eventType: "BoardUpdated"`)

Broadcast after `SelectToken`, single-move auto-execution, or move timeout.

| Field Name | Type | Description |
| :--- | :--- | :--- |
| `seatIndex` | `int` | Moving player's seat (`0–3`). |
| `tokenId` | `int` | Moving token (`0–3`). |
| `fromStep` | `int` | Previous relative step (`-1` to `55`). |
| `toStep` | `int` | New relative step (`0` to `56`). |
| `toGlobalIndex` | `int` | Global index (`0–51`) on outer ring, or `-1` in home stretch (`51–56`). |
| `capturedToken` | `CapturedTokenDto?` | `null` unless an opponent was captured on a non-safe tile. |
| `earnedBonusRoll` | `bool` | `true` on rolling `6`, capturing an opponent, or reaching step `56`. |

```json
{
  "eventType": "BoardUpdated",
  "timestamp": 1793074689000,
  "data": {
    "seatIndex": 0,
    "tokenId": 0,
    "fromStep": 13,
    "toStep": 17,
    "toGlobalIndex": 17,
    "capturedToken": {
      "seatIndex": 1,
      "tokenId": 2,
      "fromGlobalIndex": 17,
      "toStep": -1
    },
    "earnedBonusRoll": true
  }
}
```

### 7.5 `PlayerConnectionChangedDto` (`eventType: "PlayerConnectionChanged"`)

Broadcast when a participant disconnects mid-match so Unity displays `"AUTO-PLAY"` on their HUD card.

| Field Name | Type | Description |
| :--- | :--- | :--- |
| `seatIndex` | `int` | Seat (`0–3`) whose connection state changed. |
| `isConnected` | `bool` | `false` when socket closes (seat switches to `1000ms` fast-forward auto-play). |

```json
{
  "eventType": "PlayerConnectionChanged",
  "timestamp": 1793074900000,
  "data": {
    "seatIndex": 1,
    "isConnected": false
  }
}
```

### 7.6 `MatchEndedDto` (`eventType: "MatchEnded"`)

Broadcast when all 4 tokens of a seat reach `56` or when only 1 connected human remains.

| Field Name | Type | Description |
| :--- | :--- | :--- |
| `winnerSeatIndex` | `int` | Winning seat (`0–3`). |
| `reason` | `string` | `"AllTokensHome"` or `"OpponentsDisconnected"`. |

```json
{
  "eventType": "MatchEnded",
  "timestamp": 1793075200000,
  "data": {
    "winnerSeatIndex": 0,
    "reason": "AllTokensHome"
  }
}
```

### 7.7 `ErrorDto` (`eventType: "Error"`)

Sent **unicast** only to the client that submitted an illegal or out-of-turn request.

| Field Name | Type | Error Codes (`ErrorCodes`) |
| :--- | :--- | :--- |
| `errorCode` | `string` | `"NotYourTurn"`, `"InvalidTokenSelection"`, `"InvalidState"`, `"RoomFull"`, `"Disconnected"`. |
| `message` | `string` | Human-readable diagnostic explanation. |

```json
{
  "eventType": "Error",
  "timestamp": 1793074690000,
  "data": {
    "errorCode": "InvalidTokenSelection",
    "message": "Token 3 cannot move with a roll of 4 from the yard."
  }
}
```

---

## 8. Serialization Rules (.NET & Unity)

1. **`Newtonsoft.Json` in Unity:** Unity's `JsonUtility` cannot handle polymorphic `data` payloads or nullable nested objects cleanly. The client uses `com.unity.nuget.newtonsoft-json` to parse `WsEnvelopeDto` via `JObject` first, switch on `eventType`, and call `data.ToObject<T>()`.
2. **Standardized `camelCase`:** Both `System.Text.Json` (`JsonNamingPolicy.CamelCase`) on the server and `Newtonsoft.Json` on Unity serialize/deserialize identical `camelCase` payloads.
3. **Integer-Only Wire State:** All positions, seat IDs, token IDs, dice faces, and durations are integers or booleans — eliminating floating-point drift across server and clients.

---

## 9. Server Concurrency, Timers & Disconnect Policy

### 9.1 Per-Room Serialization (`SemaphoreSlim` + `TurnStepId`)

Three asynchronous sources can touch the same `LudoRoom` concurrently:
1. **Inbound WebSocket Packets** (`RollDice`, `SelectToken`)
2. **Timer Callbacks** (`WaitingForRoll`, `WaitingForMove`, `AutoMoveDelayMs`)
3. **Socket Disconnects** (`WebSocketMiddleware` receive loop termination)

Every mutation acquires the room's `SemaphoreSlim(1, 1)` gatekeeper lock and checks a monotonically increasing `TurnStepId` (incremented on every state change):

| Race Scenario | Protection (`SemaphoreSlim` + `TurnStepId`) |
| :--- | :--- |
| Player sends `RollDice` at `14.999s` as 15s timer expires | Whichever enters the lock first increments `TurnStepId`; the waiting callback sees `capturedStepId != TurnStepId` and aborts cleanly. |
| Player double-taps `SelectToken` | First request transitions state out of `WaitingForMove` and increments `TurnStepId`; second is rejected with `InvalidState`. |
| Player disconnects while turn timer fires | Both execute serially inside `_roomLock`, preventing null-socket or double-transition crashes. |

### 9.2 Timer Lifecycle & Durations

| Room State / Condition | Duration | Cancellable by Client? | Timeout Action |
| :--- | :--- | :--- | :--- |
| `WaitingForRoll` (Connected) | `15,000 ms` | Yes (`RollDice`) | Server auto-rolls dice for `ActiveSeatIndex`. |
| `WaitingForRoll` (Disconnected) | `1,000 ms` | No | Fast-forward auto-roll so opponents never wait 15s. |
| `WaitingForMove` (`> 1` choices, Connected) | `15,000 ms` | Yes (`SelectToken`) | Auto-selects `validTokenIds[0]`. |
| `WaitingForMove` (`> 1` choices, Disconnected) | `1,000 ms` | No | Fast-forward auto-selects `validTokenIds[0]`. |
| Auto-Transition (`0` or `1` valid move) | `1,000 ms` | No | Lets clients play the dice roll animation before moving / passing turn. |

### 9.3 Outbound Send Isolation

Because `WebSocket.SendAsync` permits at most one concurrent write per socket, `PlayerConnection` wraps each socket with its own `SemaphoreSlim(1, 1)` send lock and a **3-second write timeout**, preventing a stalled TCP client from blocking healthy players in the room.

### 9.4 Context-Aware Disconnect Policy

| Scenario | Remaining Humans | Server Action |
| :--- | :--- | :--- |
| Disconnect in Matchmaking Queue | `1–3` waiting | Immediately removes player from queue so the slot opens up. |
| Disconnect Mid-Match (`4P`, `2–3` remain) | `2` or `3` playing | Marks `isConnected = false`, broadcasts `PlayerConnectionChanged`, switches seat timers to `1000ms` fast-forward auto-play. |
| Active Player Drops Mid-Turn | `2` or `3` playing | Marks `isConnected = false`, cancels `15s` timer immediately, and schedules `1000ms` auto-roll / auto-move. |
| Only 1 Human Remains | `1` playing | Broadcasts `MatchEnded` (`reason = "OpponentsDisconnected"`) and disposes room. |
| All Players Disconnect | `0` playing | Cancels all timers, disposes room locks, and removes room from `RoomManager`. |

---

## 10. Unity 2D Gameplay & Canvas UI Architecture

The Unity client separates **2D World-Space Gameplay** (`SpriteRenderer` + `Orthographic` camera at `size = 7.35`) from **Screen-Space HUD & Menus** (`Canvas` + `TextMeshPro`). All board geometry, pawns, dice faces, avatars, and glassmorphism panels are **procedurally generated** via `BoardSpriteGenerator` and `UiSpriteGenerator` — requiring zero external PNG/prefab assets.

### 10.1 Scene Hierarchy & Sorting Orders

- **Main Camera:** `Orthographic` (`(0, 0, -10)`), attached `Physics2DRaycaster` so `EventSystem` (`InputSystemUIInputModule`) dispatches clicks directly to 2D `CircleCollider2D` tokens via `IPointerClickHandler`.
- **`BoardRoot` (`ProceduralBoardBuilder`):**
  - `MainTrackWaypoints` (`52` transforms, `Waypoint_00..51`)
  - `YardWaypoints` (`4` seats × `4` yard spots)
  - `HomeStretchWaypoints` (`4` seats × `6` home steps, `RelativeStep 51..56`)
  - `TokensContainer` (`16` tokens parented under `BoardRoot` so board rotation rotates everything together)

| Visual Element | Sorting Order | Purpose |
| :--- | :--- | :--- |
| Board Frame & Tiles | `0–5` | Rounded track tiles, directional spawn arrows, star tiles, center finish triangles. |
| `HighlightRing` / Arrow | `10` / `28` | Pulsing golden ring and floating indicator on clickable tokens during `WaitingForMove`. |
| Stationary Tokens | `20–23` | Stacked pawns sorted cleanly within shared tiles. |
| Moving Token | `30` | Active hopping or captured returning pawn always renders above stationary pieces. |

### 10.2 Step-to-Transform Lookup (`WaypointResolver`)

| Server `relativeStep` | Unity Waypoint Array | Lookup Formula |
| :--- | :--- | :--- |
| `-1` (Yard) | `YardWaypoints` | `YardWaypoints[seatIndex][tokenId]` |
| `0–50` (Outer Ring) | `MainTrackWaypoints` | `MainTrackWaypoints[(relativeStep + SeatOffset[seatIndex]) % 52]` |
| `51–56` (Home Stretch) | `HomeStretchWaypoints` | `HomeStretchWaypoints[seatIndex][relativeStep - 51]` |

### 10.3 Local Board Orientation (Z-Rotation)

On `MatchStarted`, `BoardOrientationController` rotates `BoardRoot` around Z so the local player's color always sits in the **bottom-left** corner, then counter-rotates all 16 tokens to `Quaternion.identity` so pawns stay upright:

| `localSeatIndex` | Local Color | `BoardRoot` Z-Rotation | Bottom-Left Seat | Top-Right (Diagonal) Seat |
| :--- | :--- | :--- | :--- | :--- |
| `0` | Red | `0°` | Seat 0 (Red) | Seat 2 (Yellow) |
| `1` | Green | `90°` | Seat 1 (Green) | Seat 3 (Blue) |
| `2` | Yellow | `180°` | Seat 2 (Yellow) | Seat 0 (Red) |
| `3` | Blue | `270°` | Seat 3 (Blue) | Seat 1 (Green) |

### 10.4 Token Input & Coexistence Stacking (`TileStackingOrganizer`)

- `TokenController2D` enables its `CircleCollider2D`, pulsing highlight ring, and arrow indicator **only** when the local player is in `WaitingForMove`, `isAutoMove == false`, and its `tokenId` is in `validTokenIds[]`. On tap, all local colliders disable immediately to prevent double-sends.
- When multiple tokens share a waypoint (`TileSize = 0.65f`, `BasePawnScale = 0.72 * TileSize`), `TileStackingOrganizer` scales and offsets them cleanly:

| Tokens on Waypoint | Scale Multiplier | Tile-Relative Offsets |
| :--- | :--- | :--- |
| `1` | `1.00x` | `(0, 0)` |
| `2` | `0.72x` | `(-0.12, 0)`, `(+0.12, 0)` |
| `3` | `0.62x` | `(-0.12, -0.10)`, `(+0.12, -0.10)`, `(0, +0.12)` |
| `4+` | `0.52x` | `(-0.12, -0.12)`, `(+0.12, -0.12)`, `(-0.12, +0.12)`, `(+0.12, +0.12)` |

### 10.5 Screen-Space Canvas UI (`LudoUiBuilder`)

Built on `LudoCanvas` (`Screen Space - Overlay`, `ScaleWithScreenSize`, `1920 × 1080`, `matchWidthOrHeight = 0.5`):

| View / Script | Components (`TextMeshPro` + `UnityEngine.UI`) | Behavior |
| :--- | :--- | :--- |
| `MatchmakingView` | `TMP_InputField`, `2P`/`4P` mode buttons, `QuickPlayBtn`, status label | Sends `JoinMatch`; hides automatically when `MatchStarted` arrives. |
| `HudManagerView` & `PlayerHudCardView` | `4` corner cards (`BottomLeft`, `TopLeft`, `TopRight`, `BottomRight`) with avatar plate, crown icon, consecutive-6s streak jewels, and offline badge | Mapped via `uiCornerIndex = (seatIndex - localSeatIndex + 4) % 4`. Unused corners (`1` & `3`) hide in `2P` matches. |
| `TurnAnnouncementBannerView` | Top-center dynamic glassmorphism banner with bounce feedback | Announces turn ownership, dice results, captures, three-sixes penalties, and clear next-action prompts. |
| `DiceRollerView` & `TurnTimerRingView` | Bottom-center pedestal with `RollDiceButton`, `Radial360` timer ring, and floating guidance pill | Roll button activates only on local turns; disables immediately on tap; animates roll before revealing `diceValue`. |
| `GameOverPopupView` | Victory banner, win-reason label, and return-to-lobby button | Activated on `MatchEnded`; resets scene state and reconnects cleanly for the next match. |

---

## 11. Repository & Script Structure

```text
Ludo/
├── LudoMVP.md                                 # Architecture, protocol & setup documentation
├── Ludo_Server/                               # ASP.NET Core (.NET 10) authoritative server & CLI bot
│   ├── Program.cs                             # Kestrel/WebSocket bootstrap + `--bot` CLI runner
│   ├── Ludo_Server.csproj
│   ├── Bot/
│   │   └── LudoBotClient.cs                   # Autonomous WebSocket bot for testing & CLI play
│   ├── Contracts/
│   │   ├── Enums.cs                           # RoomState, SeatColor, EventTypes, ErrorCodes, WinReasons
│   │   ├── WsEnvelopeDto.cs
│   │   ├── Requests/                          # JoinMatchRequestDto, RollDiceRequestDto, SelectTokenRequestDto
│   │   ├── Broadcasts/                        # MatchStartedDto, TurnStartedDto, DiceRolledDto, BoardUpdatedDto, ...
│   │   └── Shared/                            # PlayerStateDto, CapturedTokenDto
│   ├── Engine/
│   │   ├── LudoBoardEngine.cs                 # Pure, stateless C# rule & collision calculator
│   │   ├── LudoRoom.cs                        # Per-room lock, TurnStepId, state machine & broadcasts
│   │   └── TurnTimerService.cs                # 15s turn / 1s fast-forward / 1s auto-move timers
│   ├── Matchmaking/
│   │   └── RoomManager.cs                     # 2P & 4P matchmaking queues + ConcurrentDictionary rooms
│   └── Networking/
│       ├── MessageRouter.cs                   # Envelope parsing & C2S dispatch
│       ├── PlayerConnection.cs                # Socket wrapper + outbound SemaphoreSlim(1,1)
│       └── WebSocketMiddleware.cs             # /ws upgrade & async receive loop
├── Ludo_Server.Tests/                         # xUnit automated test suite (37 tests)
│   ├── LudoBoardEngineTests.cs
│   ├── DtoSerializationTests.cs
│   ├── MessageRouterTests.cs
│   ├── RoomConcurrencyAndFlowTests.cs
│   ├── EndToEndMatchTests.cs
│   └── TestHelpers/TestWebSocket.cs
└── Ludo_Client_Unity/                         # Unity 6 (6000.3.26f1) 2D Client
    ├── Packages/manifest.json
    ├── ProjectSettings/
    └── Assets/
        ├── Editor/
        │   ├── LudoSceneSetup.cs              # Menu item: Ludo/Setup LudoMain Scene
        │   └── PlaymodeVerificationHelper.cs  # Automated playmode verification helpers
        └── _LudoMVP/
            ├── Scenes/LudoMain.unity
            └── Scripts/
                ├── Board2D/                   # ProceduralBoardBuilder, BoardSpriteGenerator, WaypointResolver,
                │                              # BoardOrientationController, TokenController2D, TokenMovementAnimator, TileStackingOrganizer
                ├── Contracts/                 # Identical DTOs & Enums (Newtonsoft.Json compatible)
                ├── Core/                      # GameSessionController, LocalGameState
                ├── Networking/                # LudoWebSocketClient, MainThreadDispatcher, ClientMessageRouter
                └── UI/                        # LudoUiBuilder, UiSpriteGenerator, MatchmakingView, HudManagerView,
                                               # PlayerHudCardView, TurnAnnouncementBannerView, DiceRollerView, TurnTimerRingView, GameOverPopupView
```

---

## 12. Rule Engine Edge-Case Matrix & Test Suite

### 12.1 Legal Move Calculation (`LudoBoardEngine.GetValidTokenIds`)

For each token (`0–3`) at `currentStep = tokenSteps[tokenId]` given `diceValue` (`1–6`):

| Current `relativeStep` | `diceValue` | Target `relativeStep` | Legal? | Rule |
| :--- | :--- | :--- | :--- | :--- |
| `-1` (Yard) | `1–5` | — | **No** | Tokens in yard can only exit on `6`. |
| `-1` (Yard) | `6` | `0` | **Yes** | Spawns token onto `SeatOffset[seatIndex]`. |
| `0–49` (Main Ring) | `1–6` | `currentStep + diceValue` (`1–55`) | **Yes** | Advances clockwise along ring or into colored home column. |
| `50` (Home Entry) | `1–6` | `51–56` | **Yes** | `1–5` enters home column; `6` finishes directly on `56`. |
| `51–55` (Home Column) | `diceValue == 56 - currentStep` | `56` | **Yes** | Exact roll finishes the token. |
| `51–55` (Home Column) | `diceValue < 56 - currentStep` | `currentStep + diceValue` (`52–55`) | **Yes** | Advances inside isolated home column. |
| `51–55` (Home Column) | `diceValue > 56 - currentStep` | Overshoot | **No** | Exact roll required; tokens cannot bounce or exceed `56`. |
| `56` (Finished) | `1–6` | — | **No** | Token is permanently finished. |

### 12.2 Consecutive Sixes & Bonus Roll Chaining

| Outcome | `consecutiveSixes` Before | `consecutiveSixes` After | `threeSixesPenalty` | `earnedBonusRoll` | Server Action |
| :--- | :--- | :--- | :--- | :--- | :--- |
| Roll `6` (1st) | `0` | `1` | `false` | `true` (if a valid move exists) | Bonus turn (`consecutiveSixes = 1`) if movable; otherwise advances turn. |
| Roll `6` (2nd) | `1` | `2` | `false` | `true` (if a valid move exists) | Bonus turn (`consecutiveSixes = 2`) if movable; otherwise advances turn. |
| Roll `6` (3rd) | `2` | `0` | **`true`** | `false` | Forfeits turn (`validTokenIds = []`), waits `1000ms`, passes turn. |
| Roll `1–5` + Capture | `0, 1, or 2` | `0` | `false` | **`true`** | Streak resets to `0`, capture grants a fresh bonus roll. |
| Roll `1–5` + Reach `56` | `0, 1, or 2` | `0` | `false` | **`true`** (if game continues) | Checks win condition (`all 4 == 56`) first; otherwise grants bonus roll. |
| Roll `1–5` + Normal | `0, 1, or 2` | `0` | `false` | `false` | Advances turn clockwise. |

### 12.3 Multi-Token Coexistence & Capture Evaluation Order

1. **Home Stretch Isolation (`51–56`):** `toGlobalIndex = -1`; no capture check.
2. **Safe Tile Immunity:** If `toGlobalIndex ∈ { 0, 8, 13, 21, 26, 34, 39, 47 }`, tokens coexist peacefully (`capturedToken = null`).
3. **Opponent Scan (`0–50`):** Scans clockwise from `activeSeatIndex` (lowest `tokenId` first) for any opponent token at the same `GlobalIndex`:
   - `0` found → no capture.
   - `1+` found → captures the **first** matching opponent token (`toStep = -1`) and sets `earnedBonusRoll = true`.

### 12.4 Turn Order Progression

- **4-Player (`[0, 1, 2, 3]`):** `(activeSeatIndex + 1) % 4` (`0 → 1 → 2 → 3 → 0`)
- **2-Player (`[0, 2]`):** `(activeSeatIndex == 0) ? 2 : 0` (`0 → 2 → 0`)

### 12.5 Core Automated Test Scenarios (`Ludo_Server.Tests`)

1. **Yard Exit:** Roll `1–5` returns empty `validTokenIds`; roll `6` unlocks `[0, 1, 2, 3]` to `RelativeStep = 0`.
2. **Global Index Wrap-Around:** Seat 3 (`Blue`, offset `39`) moving from step `12` (`GlobalIndex 51`) by `1` lands on step `13` (`GlobalIndex 0`).
3. **Home Column Entry:** Moving past `RelativeStep = 50` enters `51` (`toGlobalIndex = -1`), bypassing own spawn tile.
4. **Exact Roll to `56`:** Step `53` allows `3` (`56`), rejects `4, 5, 6`.
5. **Three Consecutive Sixes:** Third consecutive `6` sets `threeSixesPenalty = true`, clears `validTokenIds`, and passes turn.
6. **Safe Tile Immunity:** Landing on an opponent sitting on any safe tile (`0, 8, 13, 21, 26, 34, 39, 47`) yields `capturedToken == null`.
7. **Non-Safe Capture & Bonus Turn:** Landing on an opponent on a non-safe tile resets their token to `-1`, sets `earnedBonusRoll = true`, and keeps `ActiveSeatIndex`.
8. **`6` + Capture Streak Reset:** Rolling `6` (`consecutiveSixes = 1`) then `4` with capture resets `consecutiveSixes` to `0` while still awarding a bonus roll.
9. **`6` With No Legal Moves:** If remaining tokens would overshoot `56`, `validTokenIds` is empty and turn advances despite rolling `6`.
10. **Win Condition:** Getting all 4 tokens to `56` transitions room state to `GameOver` and emits `MatchEndedDto` (`reason = "AllTokensHome"`).
11. **Concurrency, Routing & End-to-End Integration:** Validated via `MessageRouterTests`, `RoomConcurrencyAndFlowTests`, `DtoSerializationTests`, and `EndToEndMatchTests` (`dotnet test`).
