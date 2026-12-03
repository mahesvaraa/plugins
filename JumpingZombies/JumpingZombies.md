# JumpingZombies

## Overview
An OpenMod plugin that adds jumping mechanics to regular Unturned AI Zombies.

## Features
- On plugin load, dynamically iterate over all zombies in `ZombieManager.regions`.
- Injects a Unity `ZombieJumpComponent` onto every spawned zombie gameObject.
- Hooks into custom zombie spawn events (`ZombieSpawnListener`) to attach the jumping logic to newly spawned zombies, making them capable of leaping toward targets.