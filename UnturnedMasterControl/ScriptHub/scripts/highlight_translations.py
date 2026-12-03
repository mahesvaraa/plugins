"""
Category: Localization
Tags: yaml, color, regex
Highlights specific terms and placeholders in YAML translation files.
Automatically adds color tags to commands, numbers, and keywords like 'success', 'failed'.
"""

import yaml
import re
import os
import argparse
import sys

def highlight_text(text):
    if not isinstance(text, str):
        return text

    # 1. First, clean up all existing color tags to start fresh
    text = re.sub(r'<color=[^>]+>', '', text)
    text = text.replace('</color>', '')
    
    # 2. Highlight placeholders {0}, {1}, etc. with yellow
    text = re.sub(r'\{(\d+)\}', r'<color=yellow>{\1}</color>', text)

    # 3. Highlight commands (starting with /) with cyan
    def highlight_command(m):
        cmd = m.group(0)
        if cmd.lower() in ['/color', '/size', '/b', '/i']:
            return cmd
        return f'<color=cyan>{cmd}</color>'
    
    text = re.sub(r'/[a-zA-Z0-9_]+', highlight_command, text)

    # 4. Highlight specific terms
    terms = {
        r'(?i)God mode': 'green',
        r'(?i)Vanish': 'green',
        r'(?i)Режим бога': 'green',
        r'(?i)Ваниш': 'green',
        r'(?i)Невидимость': 'green',
        r'(?i)enabled': 'green',
        r'(?i)disabled': 'red',
        r'(?i)включен[ао]?': 'green',
        r'(?i)выключен[ао]?': 'red',
        r'(?i)успешно': 'green',
        r'(?i)ошибка': 'red',
        r'(?i)не найдено': 'red',
        r'(?i)failed': 'red',
        r'(?i)success': 'green',
    }

    sorted_terms = sorted(terms.keys(), key=len, reverse=True)

    for term_pattern in sorted_terms:
        color = terms[term_pattern]
        def replace_term(m):
            t = m.group(0)
            start = m.start()
            before = text[:start]
            if before.rfind('<color=') > before.rfind('</color>'):
                return t
            return f'<color={color}>{t}</color>'
            
        text = re.sub(term_pattern, replace_term, text)
    
    # 5. Common fixes
    text = text.replace('<red>', '<color=red>').replace('</red>', '</color>')

    return text

def process_file(file_path):
    if not os.path.exists(file_path):
        print(f"File {file_path} not found.")
        return False

    print(f"Processing {file_path}...")
    with open(file_path, 'r', encoding='utf-8') as f:
        try:
            data = yaml.safe_load(f)
        except yaml.YAMLError as exc:
            print(f"Error parsing {file_path}: {exc}")
            return False

    if not data:
        print("File is empty.")
        return False

    count = 0
    for key in data:
        original = data[key]
        modified = highlight_text(original)
        if original != modified:
            data[key] = modified
            count += 1

    class NoAliasDumper(yaml.SafeDumper):
        def ignore_aliases(self, data):
            return True

    with open(file_path, 'w', encoding='utf-8') as f:
        yaml.dump(data, f, allow_unicode=True, default_flow_style=False, sort_keys=False, Dumper=NoAliasDumper, width=1000)
    
    print(f"Done. Modified {count} entries in {file_path}")
    return True

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Highlight translations in YAML files")
    parser.add_argument("files", nargs='+', help="YAML files to process")
    args = parser.parse_args()
    
    for f in args.files:
        process_file(f)
