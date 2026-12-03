# WoundedState

## Overview
An OpenMod plugin simulating a "downed" or wounded state for players when taking lethal damage.

## Features
- Listens to player injury events using `PlayerEventListener`.
- When triggered, applies a `WoundedPlayerComponent` avoiding instant death and keeping the player down.