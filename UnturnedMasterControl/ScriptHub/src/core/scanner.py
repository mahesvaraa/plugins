import os
import ast
import json
from pathlib import Path
from typing import List, Dict, Optional
import datetime

class ScriptScanner:
    """
    Сканирует директорию на наличие Python скриптов.
    Извлекает метаданные (docstrings) для категоризации.
    """
    
    def __init__(self, root_dir: str):
        self.root_dir = Path(root_dir)
        self.index_file = self.root_dir / "scripts_index.json"
        
    def scan(self) -> List[Dict]:
        """
        Сканирует директорию, обновляет индекс.
        Возвращает список найденных скриптов с метаданными.
        """
        scripts = []
        
        # Проходим по всем файлам
        for root, dirs, files in os.walk(self.root_dir):
            # Исключаем venv, .git, __pycache__, и унифицированные скрипты (чтобы не дублировать)
            dirs[:] = [d for d in dirs if d not in ['.git', '__pycache__', 'venv', 'env', 'scripts_unified', 'archive']]
            
            for file in files:
                if file.endswith(".py"):
                    full_path = Path(root) / file
                    script_info = self._analyze_script(full_path)
                    if script_info:
                        scripts.append(script_info)
                        
        self._save_index(scripts)
        return scripts
    
    def _analyze_script(self, file_path: Path) -> Optional[Dict]:
        """
        Анализирует один файл: извлекает docstring, определяет категорию.
        """
        try:
            with open(file_path, "r", encoding="utf-8") as f:
                content = f.read()
                
            tree = ast.parse(content)
            docstring = ast.get_docstring(tree)
            
            description = "No description available."
            category = "Uncategorized"
            tags = []
            
            if docstring:
                lines = docstring.strip().split('\n')
                description = lines[0] # Первое предложение
                
                # Попытка найти теги или категории в докстринге
                # Например: Category: System
                # Tags: network, fast
                for line in lines:
                    if "Category:" in line:
                        category = line.split("Category:")[1].strip()
                    if "Tags:" in line:
                        tags = [t.strip() for t in line.split("Tags:")[1].split(",")]
            
            # Если категория не найдена в докстринге, пробуем по имени папки
            if category == "Uncategorized":
                parent_dir = file_path.parent.name
                if parent_dir != self.root_dir.name:
                    category = parent_dir.capitalize()

            # Статистика использования (пока заглушка, можно хранить в отдельном JSON)
            usage_count = 0 
            last_run = None

            return {
                "name": file_path.name,
                "path": str(file_path),
                "description": description,
                "category": category,
                "tags": tags,
                "modified": datetime.datetime.fromtimestamp(file_path.stat().st_mtime).isoformat(),
                "usage_count": usage_count,
                "last_run": last_run
            }
            
        except Exception as e:
            # Если файл битый или не парсится
            return {
                "name": file_path.name,
                "path": str(file_path),
                "description": f"Error parsing file: {e}",
                "category": "Error",
                "tags": [],
                "modified": datetime.datetime.fromtimestamp(file_path.stat().st_mtime).isoformat(),
                "usage_count": 0,
                "last_run": None
            }

    def _save_index(self, scripts: List[Dict]):
        try:
            with open(self.index_file, "w", encoding="utf-8") as f:
                json.dump(scripts, f, indent=4, ensure_ascii=False)
        except Exception as e:
            print(f"Failed to save index: {e}")

