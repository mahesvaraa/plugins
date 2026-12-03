# ExplosionLaunch

## Overview
Launched players into the air when they take damage. 

## Features
- Uses Harmony to patch `DamageTool.playerDamaged` to intercept damage events.
- Evaluates damage source causes (`EDeathCause`) such as `GUN`, `GRENADE`, `MISSILE`, `MELEE`, or `PUNCH`.
- Configurable rules to enable/disable launching for all sources, or specifically for explosions, melee, or bullets.
- Teleports the player incrementally to simulate a knockback or launch force.
- Supports custom force values and vertical boost, preventing the player from being knocked through the ground using collision checks (`Physics.CheckSphere`).
