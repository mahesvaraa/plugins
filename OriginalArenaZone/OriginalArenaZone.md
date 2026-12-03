# OriginalArenaZone

## Overview
An OpenMod plugin that adds custom features, potentially modifying or recreating typical Unturned Arena boundary zones.

## Features
- Initializes a custom `ZoneController` Unity component dynamically protected with `DontDestroyOnLoad`.
- Heavily uses Harmony patches (affecting `LevelManagerPatches` and `InitializationPatches`) to influence the behavior of Arena zones and level rendering.
- Features zone control commands `/zone`.