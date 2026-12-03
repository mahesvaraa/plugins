# DynamicNPC

## Overview
Allows servers to spawn fake, highly-customized NPC players stationed around the map to decorate or structure maps.

## Features
- Fully configurable via `config.yaml` to specify lists of NPCs, names, IDs, coordinates, and other metadata.
- Intercepts player-spawn and connected events using Harmony `Provider` patches to trick the Unturned client into rendering a fake player character.
- Automatically handles network sync to ensure late-joining players see the custom NPCs natively.
