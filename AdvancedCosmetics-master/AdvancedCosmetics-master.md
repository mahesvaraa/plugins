# AdvancedCosmetics

## Overview
An OpenMod plugin providing cosmetic features for players in Unturned.

## Features
- Generates and reads an `econinfo.json` mapping using Unity/Unturned internal reflection to obtain economy/item metadata.
- Employs services like `IPlayerCosmeticsStore` to keep persistent states/loadouts of player cosmetics.
- Exposes commands (`CustomCosmetic`, `RemoveCosmetics`) to modify player visuals.