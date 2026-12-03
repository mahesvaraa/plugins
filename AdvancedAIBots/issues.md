# AdvancedAIBots Architectural & AI Issues

After a careful analysis of the codebase (particularly `AIBotManager`, `AIBotComponent`, and `States/`), several critical architectural flaws, bugs, network/sync problems, and AI mismatches with Unturned's native features have been identified.

## 1. Compilation Errors (Outdated / Incorrect Unturned Native Features)
The project currently fails to build (`dotnet build` fails with multiple errors). Several newly added States reference nonexistent API features or are misspelled:
* **Missing `IsCrouching`**: `CoverState.cs` references `bot.IsCrouching`, which does not exist in `AIBotComponent.cs`.
* **Missing Personality Type**: `CombatState.cs` references `BotPersonality.Aggressor`, but `AIBotConfiguration.cs` only defines `Normal`, `Rusher`, `Sniper`, `Coward`, and `Bodyguard`.
* **Incorrect Types in `LootState.cs`**: There are bad references to Unturned's item definitions. E.g., `InteractableItem.item` doesn't have an `instanceID` and taking items via `ItemManager.askTakeItem()` expects specific X/Y coordinate arguments (`ItemRegion` properties `x` and `y` are missing).
* **Missing Layer Mask**: `Player.PLAYER_REGIONS_LAYER` does not exist in `CoverState.cs`.

## 2. Network / Sync Problems (Input Simulation)
The bot fakes a player connection and fabricates client input packets.
* **Hardcoded Crouch Flag**: In `AIBotComponent.SimulateInput()`, the packet crouch flag is forced every single tick frame (`packet.keys |= 2;`). This restricts the bot to permanently outputting crouch keys, misinterpreting input or messing with speed/physics.
* **Direct Packet Injection**: By directly pushing the `WalkingPlayerInputPacket` into `m_Player.input.serversidePackets` within `FixedUpdate`, you're bypassing Unturned's standard networking/RPC pipeline (which usually comes from RPC endpoints). Unturned native inputs typically consume on `PlayerInput.FixedUpdate`. If the server doesn't consume these exactly in alignment, the queue backs up (which you try to "fix" by clearing the queue forcefully with `while (m_Player.input.serversidePackets.Count > 1)`). This pattern generates micro-desyncs.

## 3. Native Item Manipulation Conflict
* **Looting items**: `LootState.PickupItem` manually adds the item to the bot's inventory via `Player.inventory.tryAddItem()`, and then attempts to delete the ground model via `askTakeItem`. 
* You shouldn't manually manage this. Unturned's native `Player.inventory` processes ground picks via `askTakeItem` locally. Server-side, taking items is usually handled by `ItemManager.dropItem` or `ItemManager.takeItem` using standard Region arguments. Forcing `tryAddItem` and then spoofing a removal causes server-client desyncs.

## 4. State Machine Inconsistency
The `IAIBotState` architecture is completely bypassed by hardcoded overrides.
* In `AIBotComponent.FixedUpdate()`, after calling `m_CurrentState.Update(this)`, the code proceeds to manually apply its own `HandleCombat()`, generic target visibility scans, reload logic (`StartReload()`), and healing logic.
* A well-structured FSM has the state dictate the transitions and logic. Currently, `AIBotComponent` retains massive monolithic segments of logic that conflict with what the injected `States` try to do (or duplicates them entirely).

## 5. Navigation & Pathfinding Frequency
* `NavigateTo` (Astar `ABPath.Construct()`) is being hammered way too frequently in update blocks. While there's a `m_Profile.PathUpdateInterval` present elsewhere, the states continuously re-feed `NavigateTo(target)` within `FixedUpdate` (e.g., in `CoverState.cs` and `LootState.cs`). This will cause high main-thread CPU overhead for paths.
