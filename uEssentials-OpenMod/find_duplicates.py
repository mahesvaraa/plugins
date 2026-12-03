import os

def find_duplicate_keys(file_path):
    if not os.path.exists(file_path):
        print(f"File not found: {file_path}")
        return
    
    keys = {}
    duplicates = []
    with open(file_path, 'r', encoding='utf-8') as f:
        for i, line in enumerate(f, 1):
            line = line.strip()
            if not line or line.startswith('#'):
                continue
            if ':' in line:
                key = line.split(':', 1)[0].strip()
                if key in keys:
                    duplicates.append((key, i, keys[key]))
                keys[key] = i
    
    if duplicates:
        print(f"Duplicates found in {file_path}:")
        for key, line, first_line in duplicates:
            print(f"  Key '{key}' at line {line} (first seen at line {first_line})")
    else:
        print(f"No duplicates found in {file_path}")

find_duplicate_keys('Translations/translations.yaml')
find_duplicate_keys('Translations/translations.ru.yaml')
