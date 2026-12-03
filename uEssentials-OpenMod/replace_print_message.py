import os
import sys

def process_file(file_path):
    with open(file_path, 'r', encoding='utf-8') as f:
        content = f.read()

    if 'PrintMessageAsync' not in content:
        return

    # Replace PrintMessageAsync with PrintHintAsync
    new_content = content.replace('PrintMessageAsync', 'PrintHintAsync')
    
    # Add using if not present
    if 'using UEssentialsOpenMod.Extensions;' not in new_content:
        # Find first using or namespace
        if 'using ' in new_content:
            new_content = new_content.replace('using ', 'using UEssentialsOpenMod.Extensions;\nusing ', 1)
        elif 'namespace ' in new_content:
            new_content = new_content.replace('namespace ', 'using UEssentialsOpenMod.Extensions;\n\nnamespace ', 1)

    with open(file_path, 'w', encoding='utf-8') as f:
        f.write(new_content)

def walk_and_process(directory):
    for root, dirs, files in os.walk(directory):
        for file in files:
            if file.endswith('.cs'):
                process_file(os.path.join(root, file))

if __name__ == "__main__":
    walk_and_process('.')
