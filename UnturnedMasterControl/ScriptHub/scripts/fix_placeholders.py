"""
Category: Localization
Tags: placeholders, yaml, automation
Replaces named placeholders (e.g. {Amount}) with numbered format ({0}, {1}) in translation files.
Standardizes placeholder formats for Unturned plugins.
"""

import os
import argparse

def fix_placeholders(file_path):
    if not os.path.exists(file_path):
        print(f"File not found: {file_path}")
        return
    
    replacements = {
        'ASCENDED: "': ('{Amount}', '{0}'),
        'DESCENDED: "': ('{Amount}', '{0}'),
        'EXPERIENCE_GIVEN: "': [('{Amount}', '{0}'), ('{TargetPlayerName}', '{1}')],
        'EXPERIENCE_TAKE: "': [('{Amount}', '{0}'), ('{TargetPlayerName}', '{1}')],
        'REPUTATION_GIVEN: "': [('{Amount}', '{0}'), ('{TargetPlayerName}', '{1}')],
        'REPUTATION_TAKE: "': [('{Amount}', '{0}'), ('{TargetPlayerName}', '{1}')],
        'EXPERIENCE_LOST: "': ('{Amount}', '{0}'),
        'EXPERIENCE_RECEIVED: "': ('{Amount}', '{0}'),
        'REPUTATION_LOST: "': ('{Amount}', '{0}'),
        'REPUTATION_RECEIVED: "': ('{Amount}', '{0}'),
        'REPUTATION_GIVEN_EVERYONE: "': ('{Amount}', '{0}'),
        'REPUTATION_TAKE_EVERYONE: "': ('{Amount}', '{0}'),
        'GIVEN_ITEM: "': [('{Amount}', '{0}'), ('{ItemName}', '{1}'), ('{ItemId}', '{2}'), ('{TargetPlayerName}', '{3}')],
        'GIVEN_ITEM_ALL: "': [('{Amount}', '{0}'), ('{ItemName}', '{1}'), ('{ItemId}', '{2}')],
        'GIVEN_VEHICLE: "': [('{VehicleName}', '{0}'), ('{VehicleId}', '{1}'), ('{TargetPlayerName}', '{2}')],
        'GIVEN_VEHICLE_ALL: "': [('{VehicleName}', '{0}'), ('{VehicleId}', '{1}')],
        'ONLINE_PLAYERS: "': [('{OnlinePlayers}', '{0}'), ('{MaxPlayers}', '{1}')],
        'POSITION: "': [('{X}', '{0:0.00}'), ('{Y}', '{1:0.00}'), ('{Z}', '{2:0.00}')],
        'POSITION_OTHER: "': [('{PlayerName}', '{0}'), ('{X}', '{1:0.00}'), ('{Y}', '{2:0.00}'), ('{Z}', '{3:0.00}')],
        'RECEIVED_ITEM: "': [('{Amount}', '{0}'), ('{ItemName}', '{1}'), ('{ItemId}', '{2}')],
        'RECEIVED_VEHICLE: "': [('{VehicleName}', '{0}'), ('{VehicleId}', '{1}')],
        'SPAWNED_ITEM: "': [('{Amount}', '{0}'), ('{ItemName}', '{1}')],
        'SPAWNED_ITEM_AT: "': [('{Amount}', '{0}'), ('{ItemName}', '{1}'), ('{X}', '{2:0.00}'), ('{Y}', '{3:0.00}'), ('{Z}', '{4:0.00}')],
        'SPAWNED_ITEM_OTHER: "': [('{Amount}', '{0}'), ('{ItemName}', '{1}'), ('{TargetPlayerName}', '{2}')],
        'SPAWNED_VEHICLE_AT_PLAYER: "': ('{PlayerName}', '{0}'),
        'SPAWNED_VEHICLE_AT_POSITION: "': [('{X}', '{0:0.00}'), ('{Y}', '{1:0.00}'), ('{Z}', '{2:0.00}')],
        'TELEPORTED: "': ('{PlayerName}', '{0}'),
        'TELEPORTED_TO_PLAYER: "': ('{PlayerName}', '{0}'),
        'TELEPORTED_OTHER_TO_PLAYER: "': [('{PlayerName}', '{0}'), ('{TargetPlayerName}', '{1}')],
        'TELEPORTED_TO_COORDS: "': [('{X}', '{0:0.00}'), ('{Y}', '{1:0.00}'), ('{Z}', '{2:0.00}')],
        'TELEPORTED_OTHER_TO_COORDS: "': [('{PlayerName}', '{0}'), ('{X}', '{1:0.00}'), ('{Y}', '{2:0.00}'), ('{Z}', '{3:0.00}')],
        'TELEPORTED_ALL_COORDS: "': [('{X}', '{0:0.00}'), ('{Y}', '{1:0.00}'), ('{Z}', '{2:0.00}')],
        'TELEPORTED_ALL_PLAYER: "': ('{PlayerName}', '{0}'),
        'WARP_TELEPORTED: "': ('{WarpName}', '{0}'),
        'POLL_STARTED: "': [('{PollName}', '{0}'), ('{Description}', '{1}'), ('{Duration}', '{2}')],
        'POLL_STOPPED: "': ('{PollName}', '{0}'),
        'POLL_VOTED: "': [('{PollName}', '{0}'), ('{Vote}', '{1}')],
        'POLL_VOTE_FAILED: "': ('{PollName}', '{0}'),
        'POLL_ALREADY_EXISTS: "': ('{PollName}', '{0}'),
        'POLL_NOT_FOUND: "': ('{PollName}', '{0}'),
        'POLL_LIST_ITEM: "': [('{PollName}', '{0}'), ('{Description}', '{1}')],
        'POLL_INFO: "': [('{PollName}', '{0}'), ('{Description}', '{1}'), ('{YesVotes}', '{2}'), ('{NoVotes}', '{3}'), ('{Duration}', '{4}')],
        'POLL_RUNNING_MESSAGE: "': [('{PollName}', '{0}'), ('{Description}', '{1}'), ('{YesVotes}', '{2}'), ('{NoVotes}', '{3}')],
        'POLL_UNKNOWN_COMMAND: "': ('{Command}', '{0}'),
    }

    print(f"Fixing placeholders in {file_path}...")
    try:
        with open(file_path, 'r', encoding='utf-8') as f:
            lines = f.readlines()
        
        new_lines = []
        count = 0
        for line in lines:
            original = line
            for key, reps in replacements.items():
                if line.strip().startswith(key):
                    if isinstance(reps, list):
                        for old, new in reps:
                            line = line.replace(old, new)
                    else:
                        line = line.replace(reps[0], reps[1])
                    break
            
            if line != original:
                count += 1
            new_lines.append(line)
        
        with open(file_path, 'w', encoding='utf-8') as f:
            f.writelines(new_lines)
            
        print(f"Fixed {count} lines.")
        
    except Exception as e:
        print(f"Error: {e}")

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Fix placeholders in YAML files")
    parser.add_argument("files", nargs='+', help="YAML files to process")
    args = parser.parse_args()
    
    for f in args.files:
        fix_placeholders(f)
