# UnturnedMasterControl - Documentation

## Commands and Parameters

### Core Commands
All commands follow the format: `/[category] [parameter] [value] [map]`
- `[category]`: The category of parameters to control (e.g., zombie, player).
- `[parameter]`: The specific setting to change (or `*` for all).
- `[value]`: The new value (usually a multiplier).
- `[map]` (Optional): If provided as `map`, the change only applies to the current level.

---

### 1. Zombie Control (`/zombie`)
Controls behavior and stats of all zombies.
- `health`: Multiplier for zombie maximum health.
- `damage`: Multiplier for damage dealt by zombies.
- `speed`: Multiplier for zombie movement speed.
- `respawn_day`: Time in seconds for zombies to respawn during the day.
- `respawn_night`: Time in seconds for zombies to respawn during the night.
- `*`: Update all zombie parameters at once.

### 2. Player Control (`/player`)
Controls player-specific attributes.
- `health`: Multiplier for player maximum health.
- `food`: Multiplier for player maximum food/hunger.
- `water`: Multiplier for player maximum water/thirst.
- `stamina`: Multiplier for player maximum stamina.
- `xp`: Multiplier for experience gained by players.
- `*`: Update all player parameters at once.

### 3. Item Control (`/item`)
Controls stats for items and weapons.
- `damage`: Multiplier for item/weapon damage.
- `range`: Multiplier for item/weapon range.
- `*`: Update all item parameters at once.

### 4. Vehicle Control (`/vehicle`)
Controls vehicle performance and durability.
- `fuel`: Multiplier for vehicle fuel capacity/consumption.
- `speed`: Multiplier for vehicle movement speed.
- `health`: Multiplier for vehicle maximum health.
- `*`: Update all vehicle parameters at once.

### 5. Building Control (`/building`)
Controls durability of player-built structures.
- `structure_health`: Multiplier for structure maximum health.
- `barricade_health`: Multiplier for barricade maximum health.
- `*`: Update all building parameters at once.

### 6. Environment Control (`/environment`)
Controls world-wide environmental settings.
- `cycle`: Duration of the full day/night cycle in seconds.
- `weather`: Multiplier for weather event intensity/frequency.
- `*`: Update all environment parameters at once.

### 7. Animal Control (`/animal`)
Controls behavior and stats of animals.
- `health`: Multiplier for animal maximum health.
- `damage`: Multiplier for damage dealt by animals.
- `speed`: Multiplier for animal movement speed.
- `*`: Update all animal parameters at once.

### 8. Resource Control (`/resource`)
Controls gathering of world resources (trees, ores).
- `drop_multiplier`: Multiplier for the amount of items dropped from resources.
- `harvest_speed`: Multiplier for resource harvesting speed.
- `*`: Update all resource parameters at once.

---

### Utility Commands
- `/reloadconfig`: Reloads all configurations from JSON files and the LiteDB database.
- `/undo`: Reverts the last parameter change made by the current admin.

---

### UI Interaction
The plugin includes an interactive UI for visual editing.
- Use the main menu to select a category.
- Use the category submenus to increment/decrement parameters using buttons.
- All changes made through the UI are persistent and saved to the database.

## Permissions
Access is controlled via OpenMod permissions:
- `UnturnedMasterControl:commands.zombie`
- `UnturnedMasterControl:commands.player`
- `UnturnedMasterControl:commands.item`
- `UnturnedMasterControl:commands.vehicle`
- `UnturnedMasterControl:commands.building`
- `UnturnedMasterControl:commands.environment`
- `UnturnedMasterControl:commands.animal`
- `UnturnedMasterControl:commands.resource`
- `UnturnedMasterControl:commands.reloadconfig`
- `UnturnedMasterControl:commands.undo`
