# KnockbackPlugin

## Overview
Applies a physics-based knockback effect to players and zombies upon receiving damage.

## Features
- Listens to damage events (`damagePlayerRequested` and `damageZombieRequested`).
- Dynamically attaches a `Rigidbody` to the target, applies a massive impulse force `AddForce(knockbackForce, ForceMode.Impulse)`, and deletes the `Rigidbody` after a short delay.
- Can be configured to only apply for RPG damage (`rpg_only` toggle on 400 damage threshold).
- Uses `Physics.Raycast` to detect ground and prevent targets from being pushed through walls/floors (`ApplySurfaceAwareKnockback`).
- Highly configurable via `config.yaml` to adjust force multipliers, ranges, enable/disable mechanics, and ally protection.
