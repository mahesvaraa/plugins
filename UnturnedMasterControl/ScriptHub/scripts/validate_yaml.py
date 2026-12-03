"""
Category: Validation
Tags: yaml, debug
Scans YAML files for duplicate keys, which can cause data loss or parsing errors.
"""

import os
import argparse

def find_duplicate_keys(file_path):
    if not os.path.exists(file_path):
        print(f"File not found: {file_path}")
        return
    
    print(f"Scanning {file_path}...")
    keys = {}
    duplicates = []
    
    try:
        with open(file_path, 'r', encoding='utf-8') as f:
            for i, line in enumerate(f, 1):
                line = line.strip()
                if not line or line.startswith('#'):
                    continue
                if ':' in line:
                    key = line.split(':', 1)[0].strip()
                    # Only consider top-level keys or simple indentation checks could be added
                    # For now, simple string matching
                    if key in keys:
                        duplicates.append((key, i, keys[key]))
                    keys[key] = i
        
        if duplicates:
            print(f"Found {len(duplicates)} duplicate(s):")
            for key, line, first_line in duplicates:
                print(f"  - Key '{key}' at line {line} (first seen at line {first_line})")
        else:
            print("No duplicates found.")
            
    except Exception as e:
        print(f"Error reading file: {e}")

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Find duplicate keys in YAML files")
    parser.add_argument("files", nargs='+', help="YAML files to scan")
    args = parser.parse_args()
    
    for f in args.files:
        find_duplicate_keys(f)
