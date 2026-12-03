"""
Category: Text Processing
Tags: encoding, utf-8, cp1251
Fixes encoding issues in text files (e.g. BOM, cp1251 to utf-8).
Useful for fixing garbled text files.
"""

import argparse
import os

def fix_encoding(input_file, output_file=None):
    if not output_file:
        output_file = input_file
        
    try:
        with open(input_file, 'r', encoding='utf-8') as f:
            # Remove BOM if present
            garbled = f.read().lstrip('\ufeff')
            
        # Attempt to fix CP1251 -> UTF-8 issue
        # Often happens when Russian text is saved as ANSI but read as UTF-8
        try:
            original_bytes = garbled.encode('cp1251')
            correct_text = original_bytes.decode('utf-8')
        except UnicodeError:
            print(f"Warning: Could not re-encode {input_file}. Text might be already correct or mixed.")
            correct_text = garbled

        with open(output_file, 'w', encoding='utf-8') as f:
            f.write(correct_text)
            
        print(f"Successfully processed: {input_file} -> {output_file}")
        
    except Exception as e:
        print(f"Error processing {input_file}: {e}")

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Fix text file encoding (cp1251 -> utf-8)")
    parser.add_argument("input_file", help="Input file path")
    parser.add_argument("--output", "-o", help="Output file path (default: overwrite input)")
    
    args = parser.parse_args()
    
    if os.path.exists(args.input_file):
        fix_encoding(args.input_file, args.output)
    else:
        print(f"File not found: {args.input_file}")
