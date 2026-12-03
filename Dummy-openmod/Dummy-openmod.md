# Dummy

## Overview
An OpenMod tool named "Dummy" by EvolutionPlugins that serves as a custom API provider intercepting Unturned provider features.

## Features
- Provides an `IDummyProvider`.
- Applies Harmony patches against `SDG.Unturned.ServerMessageHandler_ReadyToConnect` via transpiler to hook into the game network connect pipeline.
- Overrides provider behaviors with dummy functionality.