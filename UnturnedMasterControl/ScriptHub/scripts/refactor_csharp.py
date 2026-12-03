"""
Category: Development
Tags: csharp, refactoring, regex
Refactors C# code: replaces PrintMessageAsync with PrintHintAsync and ensures proper using directives.
"""

import os
import argparse

def process_file(file_path):
    try:
        with open(file_path, 'r', encoding='utf-8') as f:
            content = f.read()
    except Exception as e:
        print(f"Error reading {file_path}: {e}")
        return False

    if 'PrintMessageAsync' not in content:
        return False

    print(f"Refactoring {file_path}...")

    # Replace PrintMessageAsync with PrintHintAsync
    new_content = content.replace('PrintMessageAsync', 'PrintHintAsync')
    
    # Add using if not present
    if 'using UEssentialsOpenMod.Extensions;' not in new_content:
        if 'using ' in new_content:
            new_content = new_content.replace('using ', 'using UEssentialsOpenMod.Extensions;\nusing ', 1)
        elif 'namespace ' in new_content:
            new_content = new_content.replace('namespace ', 'using UEssentialsOpenMod.Extensions;\n\nnamespace ', 1)

    with open(file_path, 'w', encoding='utf-8') as f:
        f.write(new_content)
    
    return True

def walk_and_process(directory):
    count = 0
    for root, dirs, files in os.walk(directory):
        for file in files:
            if file.endswith('.cs'):
                if process_file(os.path.join(root, file)):
                    count += 1
    print(f"Refactoring complete. Modified {count} files.")

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Refactor C# files")
    parser.add_argument("directory", help="Directory to scan for .cs files")
    args = parser.parse_args()
    
    if os.path.exists(args.directory):
        walk_and_process(args.directory)
    else:
        print(f"Directory not found: {args.directory}")
