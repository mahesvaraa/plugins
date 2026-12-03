# TreasureHunter

## Overview
An OpenMod plugin allowing players to dig for hidden buried treasures.

## Features
- Provides digging mechanics using a paddle.
- Stores treasure map locations and metadata using `TreasureStorage`.
- Patches the game via Harmony (`com.trae.treasurehunter`) to intercept hitting the ground with shovels/paddles.
- Features commands like `/treasurelist` and `/treasuretp`.