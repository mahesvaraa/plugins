@echo off
echo Building ScriptHub...
pip install pyinstaller
pyinstaller --noconfirm --onefile --windowed --name "ScriptHub" --hidden-import "PySide6" --add-data "src;src" main.py
echo Build complete. Executable is in dist/ScriptHub.exe
pause
