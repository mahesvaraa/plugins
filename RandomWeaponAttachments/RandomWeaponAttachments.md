# RandomWeaponAttachments

## Overview
An OpenMod plugin that randomizes the attachments and durability of weapons when they are dropped/spawned on the server.

## Features
- Hooks into `ItemManager.onServerSpawningItemDrop`.
- Randomizes sights, tacticals, grips, barrels, and magazines of dropped weapons based on a provided configuration.
- Supports randomization chances and custom attachment pools.
- Modifies weapon durability, setting it between 20% and 100% randomly upon drop.