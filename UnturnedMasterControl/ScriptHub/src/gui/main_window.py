import sys
import os
import json
from pathlib import Path
from PySide6.QtWidgets import (
    QApplication, QMainWindow, QWidget, QVBoxLayout, QHBoxLayout,
    QTreeWidget, QTreeWidgetItem, QTextEdit, QSplitter,
    QPushButton, QToolBar, QStatusBar, QFileDialog, QDockWidget,
    QLineEdit, QLabel, QComboBox, QCheckBox, QGroupBox, QTabWidget,
    QMessageBox, QProgressDialog, QMenu
)
from PySide6.QtCore import Qt, QSize, QThread, Signal, Slot
from PySide6.QtGui import QAction, QIcon, QSyntaxHighlighter, QTextCharFormat, QColor, QFont

# Import core modules
from src.core.scanner import ScriptScanner
from src.core.unifier import ScriptUnifier
from src.core.executor import ScriptExecutor, VenvManager

from PySide6.QtCore import Qt, QSize, QThread, Signal, Slot, QSettings, QTimer

class MainWindow(QMainWindow):
    def __init__(self):
        super().__init__()
        self.setWindowTitle("ScriptHub - Python Script Manager")
        self.resize(1200, 800)
        
        self.settings = QSettings("ScriptHub", "Config")
        
        # Initialize Core Logic
        # Try to load path from settings, otherwise default
        saved_path = self.settings.value("scripts_path")
        if saved_path and os.path.exists(saved_path):
            self.root_dir = Path(saved_path)
        else:
            self.root_dir = Path(os.getcwd()) / "scripts" # Default
            
        self.scanner = ScriptScanner(str(self.root_dir))
        self.unifier = ScriptUnifier(str(self.root_dir))
        self.executor = ScriptExecutor()
        self.venv_manager = VenvManager(str(self.root_dir))
        
        self.current_script = None
        
        # Setup UI
        self._setup_ui()
        self._connect_signals()
        
        # Scan on startup (delayed)
        QTimer.singleShot(100, self.scan_scripts)

    def _setup_ui(self):
        # Central Widget
        central_widget = QWidget()
        self.setCentralWidget(central_widget)
        main_layout = QVBoxLayout(central_widget)
        
        # Toolbar
        self.toolbar = QToolBar("Main Toolbar")
        self.addToolBar(self.toolbar)
        
        self.action_scan = QAction("Scan", self)
        self.action_scan.triggered.connect(self.scan_scripts)
        self.toolbar.addAction(self.action_scan)
        
        self.action_run = QAction("Run (Ctrl+R)", self)
        self.action_run.setShortcut("Ctrl+R")
        self.action_run.triggered.connect(self.run_script)
        self.toolbar.addAction(self.action_run)
        
        self.action_stop = QAction("Stop", self)
        self.action_stop.triggered.connect(self.stop_script)
        self.toolbar.addAction(self.action_stop)

        self.toolbar.addSeparator()
        
        self.action_settings = QAction("Settings", self)
        self.action_settings.triggered.connect(self.open_settings)
        self.toolbar.addAction(self.action_settings)

        # Search Bar
        search_layout = QHBoxLayout()
        self.search_input = QLineEdit()
        self.search_input.setPlaceholderText("Search scripts (Ctrl+F)...")
        self.search_input.textChanged.connect(self.filter_scripts)
        search_layout.addWidget(QLabel("Search:"))
        search_layout.addWidget(self.search_input)
        main_layout.addLayout(search_layout)

        # Splitter for 3 zones
        self.splitter = QSplitter(Qt.Horizontal)
        main_layout.addWidget(self.splitter)
        
        # Zone 1: Categories / Script List
        self.tree_widget = QTreeWidget()
        self.tree_widget.setHeaderLabels(["Script", "Description"])
        self.tree_widget.setColumnWidth(0, 250)
        self.tree_widget.itemClicked.connect(self.on_script_selected)
        self.tree_widget.setContextMenuPolicy(Qt.CustomContextMenu)
        self.tree_widget.customContextMenuRequested.connect(self.open_context_menu)
        self.splitter.addWidget(self.tree_widget)
        
        # Zone 2: Code Preview / Docs
        self.preview_tabs = QTabWidget()
        self.code_editor = QTextEdit()
        self.code_editor.setReadOnly(True)
        self.code_editor.setFont(QFont("Consolas", 10))
        self.preview_tabs.addTab(self.code_editor, "Code Preview")
        
        self.docs_view = QTextEdit()
        self.docs_view.setReadOnly(True)
        self.preview_tabs.addTab(self.docs_view, "Documentation")
        
        self.splitter.addWidget(self.preview_tabs)
        
        # Zone 3: Execution & Output (Bottom or Right)
        # Using a vertical layout inside a widget for the right pane
        right_pane = QWidget()
        right_layout = QVBoxLayout(right_pane)
        
        # Arguments
        args_group = QGroupBox("Execution Parameters")
        args_layout = QVBoxLayout()
        self.args_input = QLineEdit()
        self.args_input.setPlaceholderText("--arg1 value --arg2")
        args_layout.addWidget(QLabel("Arguments:"))
        args_layout.addWidget(self.args_input)
        
        self.env_input = QLineEdit()
        self.env_input.setPlaceholderText("KEY=VALUE;KEY2=VAL2")
        args_layout.addWidget(QLabel("Environment Variables:"))
        args_layout.addWidget(self.env_input)
        
        self.unify_chk = QCheckBox("Use Unified Version")
        self.unify_chk.setChecked(True)
        args_layout.addWidget(self.unify_chk)
        
        args_group.setLayout(args_layout)
        right_layout.addWidget(args_group)
        
        # Output Console
        self.console_output = QTextEdit()
        self.console_output.setReadOnly(True)
        self.console_output.setStyleSheet("background-color: #1e1e1e; color: #d4d4d4; font-family: Consolas;")
        right_layout.addWidget(QLabel("Console Output:"))
        right_layout.addWidget(self.console_output)
        
        self.splitter.addWidget(right_pane)
        
        # Set initial sizes
        self.splitter.setSizes([250, 500, 350])

        # Status Bar
        self.status_bar = QStatusBar()
        self.setStatusBar(self.status_bar)

    def _connect_signals(self):
        self.executor.output_signal.connect(self.append_output)
        self.executor.error_signal.connect(self.append_error)
        self.executor.finished_signal.connect(self.script_finished)
        
        # Shortcut Ctrl+F
        search_action = QAction("Search", self)
        search_action.setShortcut("Ctrl+F")
        search_action.triggered.connect(self.search_input.setFocus)
        self.addAction(search_action)

        # Shortcut Ctrl+Q
        quit_action = QAction("Quit", self)
        quit_action.setShortcut("Ctrl+Q")
        quit_action.triggered.connect(self.close)
        self.addAction(quit_action)

    def open_context_menu(self, position):
        item = self.tree_widget.itemAt(position)
        if not item:
            return
            
        script_data = item.data(0, Qt.UserRole)
        if not script_data:
            return

        menu = QMenu()
        run_action = menu.addAction("Run")
        fav_action = menu.addAction("Add to Favorites")
        
        action = menu.exec(self.tree_widget.viewport().mapToGlobal(position))
        
        if action == run_action:
            self.on_script_selected(item, 0)
            self.run_script()
        elif action == fav_action:
            self.add_to_favorites(script_data)

    def add_to_favorites(self, script_data):
        # Implementation for favorites (simplified)
        # Ideally, save to a json file
        QMessageBox.information(self, "Favorites", f"Added {script_data['name']} to favorites!")

    def scan_scripts(self):
        self.status_bar.showMessage("Scanning scripts...")
        scripts = self.scanner.scan()
        self.populate_tree(scripts)
        self.status_bar.showMessage(f"Found {len(scripts)} scripts.", 3000)

    def populate_tree(self, scripts):
        self.tree_widget.clear()
        categories = {}
        
        for script in scripts:
            cat = script.get("category", "Uncategorized")
            if cat not in categories:
                cat_item = QTreeWidgetItem([cat, ""])
                cat_item.setExpanded(True)
                self.tree_widget.addTopLevelItem(cat_item)
                categories[cat] = cat_item
            
            item = QTreeWidgetItem([script["name"], script["description"]])
            item.setData(0, Qt.UserRole, script) # Store full script data
            categories[cat].addChild(item)

    def filter_scripts(self, text):
        # Simple filter implementation
        search_term = text.lower()
        root = self.tree_widget.invisibleRootItem()
        for i in range(root.childCount()):
            category = root.child(i)
            cat_hidden = True
            for j in range(category.childCount()):
                item = category.child(j)
                script = item.data(0, Qt.UserRole)
                name = script["name"].lower()
                desc = script["description"].lower()
                tags = [t.lower() for t in script.get("tags", [])]
                
                if search_term in name or search_term in desc or any(search_term in t for t in tags):
                    item.setHidden(False)
                    cat_hidden = False
                else:
                    item.setHidden(True)
            category.setHidden(cat_hidden)

    def on_script_selected(self, item, column):
        script_data = item.data(0, Qt.UserRole)
        if script_data:
            self.current_script = script_data
            path = script_data["path"]
            
            try:
                with open(path, "r", encoding="utf-8") as f:
                    code = f.read()
                self.code_editor.setPlainText(code)
                self.docs_view.setPlainText(script_data.get("description", "No description"))
                self.status_bar.showMessage(f"Selected: {script_data['name']}")
            except Exception as e:
                self.code_editor.setPlainText(f"Error reading file: {e}")

    def run_script(self):
        if not self.current_script:
            QMessageBox.warning(self, "Warning", "Please select a script first.")
            return

        # Prepare arguments
        args = self.args_input.text().split()
        
        # Prepare environment variables
        env_vars = os.environ.copy()
        if self.env_input.text():
            for pair in self.env_input.text().split(";"):
                if "=" in pair:
                    k, v = pair.split("=", 1)
                    env_vars[k.strip()] = v.strip()

        # Determine which file to run
        original_path = self.current_script["path"]
        script_to_run = original_path

        if self.unify_chk.isChecked():
            try:
                # Unify on the fly (or check if exists)
                unified_path = self.unifier.unify_script(original_path)
                script_to_run = unified_path
                self.append_output(f"Running unified version: {unified_path}\n")
            except Exception as e:
                self.append_error(f"Unification failed: {e}\nFalling back to original.\n")

        # Project Directory
        project_dir = Path(original_path).parent
        
        # Check for venv (simple check)
        venv_path = project_dir / "venv"
        if not venv_path.exists() and (project_dir / "requirements.txt").exists():
            reply = QMessageBox.question(self, "Virtual Environment", 
                                         "No virtual environment found for this project, but requirements.txt exists.\nCreate one now?",
                                         QMessageBox.Yes | QMessageBox.No)
            if reply == QMessageBox.Yes:
                self.create_venv(str(project_dir), script_to_run, args, env_vars)
                return

        # Execute immediately if venv exists or user skipped
        self._execute_final(script_to_run, args, env_vars)

    def create_venv(self, project_dir, script_path, args, env_vars):
        self.progress = QProgressDialog("Setting up virtual environment...", "Cancel", 0, 0, self)
        self.progress.setWindowModality(Qt.WindowModal)
        self.progress.show()
        
        self.venv_thread = QThread()
        self.venv_worker = VenvManager(project_dir)
        self.venv_worker.moveToThread(self.venv_thread)
        
        self.venv_thread.started.connect(lambda: self.venv_worker.ensure_venv(os.path.join(project_dir, "requirements.txt")))
        self.venv_worker.log_signal.connect(self.append_output)
        self.venv_worker.finished_signal.connect(lambda success, msg: self.on_venv_finished(success, msg, script_path, args, env_vars))
        self.venv_worker.finished_signal.connect(self.venv_thread.quit)
        self.venv_worker.finished_signal.connect(self.venv_worker.deleteLater)
        self.venv_thread.finished.connect(self.venv_thread.deleteLater)
        
        self.venv_thread.start()

    def on_venv_finished(self, success, msg, script_path, args, env_vars):
        self.progress.close()
        if success:
            self.append_output(f"Venv setup complete: {msg}\n")
            self._execute_final(script_path, args, env_vars)
        else:
            self.append_error(f"Venv setup failed: {msg}\n")
            QMessageBox.critical(self, "Error", f"Failed to setup venv: {msg}")

    def _execute_final(self, script_path, args, env_vars):
        # Determine Python Executable
        python_exe = sys.executable 
        project_dir = Path(script_path).parent
        
        # Check if project has its own venv (we might have just created it, or it existed)
        # Note: if running unified script, it's in scripts_unified, so parent is that.
        # But venv should be in the ORIGINAL project dir.
        # We need to find the "root" of the project.
        # Heuristic: if script is in scripts_unified, look at parent's parent?
        # Or just look where the original script was.
        
        # Simplification: Look for venv in the current script's dir or parent
        possible_venv = project_dir / "venv"
        if not possible_venv.exists():
             possible_venv = project_dir.parent / "venv"

        if possible_venv.exists():
             if os.name == 'nt':
                 python_exe = str(possible_venv / "Scripts" / "python.exe")
             else:
                 python_exe = str(possible_venv / "bin" / "python")
        
        self.console_output.clear()
        self.executor.run_script(
            python_path=python_exe,
            script_path=script_path,
            args=args,
            cwd=str(project_dir),
            env_vars=env_vars
        )

    def stop_script(self):
        self.executor.stop()
        self.append_output("\nProcess stopped by user.\n")

    def append_output(self, text):
        self.console_output.setTextColor(QColor("#d4d4d4"))
        self.console_output.insertPlainText(text)
        self.console_output.ensureCursorVisible()

    def append_error(self, text):
        self.console_output.setTextColor(QColor("#ff6b6b"))
        self.console_output.insertPlainText(text)
        self.console_output.ensureCursorVisible()

    def script_finished(self, exit_code):
        color = "#4ec9b0" if exit_code == 0 else "#ff6b6b"
        self.console_output.setTextColor(QColor(color))
        self.console_output.append(f"\nProcess finished with exit code {exit_code}")

    def open_settings(self):
        # Simple settings dialog to change root dir
        dir_path = QFileDialog.getExistingDirectory(self, "Select Scripts Directory", str(self.root_dir))
        if dir_path:
            self.root_dir = Path(dir_path)
            self.settings.setValue("scripts_path", str(self.root_dir))
            
            self.scanner = ScriptScanner(str(self.root_dir))
            self.unifier = ScriptUnifier(str(self.root_dir))
            self.venv_manager = VenvManager(str(self.root_dir))
            self.scan_scripts()

from PySide6.QtCore import QTimer

if __name__ == "__main__":
    app = QApplication(sys.argv)
    
    # Dark Theme
    app.setStyle("Fusion")
    
    window = MainWindow()
    window.show()
    sys.exit(app.exec())
