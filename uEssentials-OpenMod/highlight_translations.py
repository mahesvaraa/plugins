import yaml
import re
import os

def highlight_text(text):
    if not isinstance(text, str):
        return text

    # 1. First, clean up all existing color tags to start fresh
    # This removes all <color=...> </color> tags but keeps the content
    text = re.sub(r'<color=[^>]+>', '', text)
    text = text.replace('</color>', '')
    
    # 2. Highlight placeholders {0}, {1}, etc. with yellow
    text = re.sub(r'\{(\d+)\}', r'<color=yellow>{\1}</color>', text)

    # 3. Highlight commands (starting with /) with cyan
    # Exclude /color, /size etc. which might be part of tags (though we just stripped them)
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

    # Sort terms by length descending to match longest first (e.g. "God mode" before "God")
    sorted_terms = sorted(terms.keys(), key=len, reverse=True)

    for term_pattern in sorted_terms:
        color = terms[term_pattern]
        # Only highlight if not already inside a tag
        def replace_term(m):
            t = m.group(0)
            # Check if we are already inside a <color> tag by looking back
            # This is a simple heuristic: if there's a <color= but no closing > yet
            start = m.start()
            before = text[:start]
            if before.rfind('<color=') > before.rfind('</color>'):
                return t
            return f'<color={color}>{t}</color>'
            
        text = re.sub(term_pattern, replace_term, text)
    
    # 5. Final Cleanup: Remove nested same-color tags if any were created
    # This was causing issues with sequential tags of same color
    # For now we rely on the logic above to not create nested tags
    
    # 6. Fix any common issues
    text = text.replace('<red>', '<color=red>').replace('</red>', '</color>')

    return text

def process_file(file_path):
    if not os.path.exists(file_path):
        print(f"File {file_path} not found.")
        return

    with open(file_path, 'r', encoding='utf-8') as f:
        try:
            data = yaml.safe_load(f)
        except yaml.YAMLError as exc:
            print(f"Error parsing {file_path}: {exc}")
            return

    if not data:
        return

    for key in data:
        data[key] = highlight_text(data[key])

    class NoAliasDumper(yaml.SafeDumper):
        def ignore_aliases(self, data):
            return True

    with open(file_path, 'w', encoding='utf-8') as f:
        yaml.dump(data, f, allow_unicode=True, default_flow_style=False, sort_keys=False, Dumper=NoAliasDumper, width=1000)
    print(f"Processed {file_path}")

process_file('Translations/translations.yaml')
process_file('Translations/translations.ru.yaml')
