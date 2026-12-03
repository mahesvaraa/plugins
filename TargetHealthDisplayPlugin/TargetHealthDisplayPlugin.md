# TargetHealthDisplayPlugin

## Overview
This plugin displays the health of zombies to players upon damaging them via UI effects.

## Features
- Listens to native Unturned damage events (`DamageTool.damageZombieRequested`).
- Uses reflection to read zombie health, max health, and type dynamically.
- Shows dynamic UI effects to attackers (updating health bar/values) via `/effectUI` commands or direct `EffectManager` calls.
- Supports configuration through `config.yaml` for custom `EffectId`, `HideDelay`, and `MaxRayDistance`.
- Cleans up and clears UI effects after a hide delay to not clutter the player's screen.
