import sys
import os
from PySide6.QtWidgets import QApplication

# Ensure we can import from src even if running from a different context
current_dir = os.path.dirname(os.path.abspath(__file__))
if current_dir not in sys.path:
    sys.path.append(current_dir)

from src.gui.main_window import MainWindow

def main():
    app = QApplication(sys.argv)
    
    # Optional: Set global stylesheet for Dark Mode
    app.setStyleSheet("""
        QMainWindow { background-color: #2b2b2b; color: #ffffff; }
        QTreeWidget { background-color: #3c3c3c; color: #ffffff; border: 1px solid #555; }
        QTreeWidget::item:selected { background-color: #505050; }
        QTextEdit { background-color: #1e1e1e; color: #d4d4d4; border: 1px solid #555; }
        QLineEdit { background-color: #3c3c3c; color: #ffffff; border: 1px solid #555; padding: 4px; }
        QLabel { color: #ffffff; }
        QToolBar { background-color: #333333; border-bottom: 1px solid #555; }
        QStatusBar { background-color: #333333; color: #ffffff; }
        QGroupBox { color: #ffffff; border: 1px solid #555; margin-top: 6px; }
        QGroupBox::title { subcontrol-origin: margin; left: 10px; padding: 0 3px; }
    """)

    window = MainWindow()
    window.show()
    sys.exit(app.exec())

if __name__ == "__main__":
    main()
