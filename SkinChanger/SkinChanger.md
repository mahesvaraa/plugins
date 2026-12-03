# SkinChanger

## Overview
Allows modifying and assigning custom item skins to specific players dynamically.

## Features
- Stores custom skin assignments per `SteamPlayer` mapped by their `CSteamID`.
- Uses Harmony patches, specifically for `Provider.accept` and `SteamPlayer`, to inject customized skins.
- Supports clothing types: shirts, pants, hats, backpacks, vests, masks, and glasses.
- Modifies skin lists for weapons and other items using the `itemSkins` property.
- Provides methods for retrieving (`TryGetPlayerSkin`) or setting (`SetPlayerSkin`) an item cosmetically applied to the player on the fly.
