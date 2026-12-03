import os
import sys
import subprocess
from pathlib import Path
from PySide6.QtCore import QObject, Signal, QProcess

class VenvManager(QObject):
    """
    Управляет виртуальными окружениями.
    Создает venv, устанавливает зависимости.
    """
    log_signal = Signal(str)
    finished_signal = Signal(bool, str)

    def __init__(self, base_dir: str):
        super().__init__()
        self.base_dir = Path(base_dir)
        self.venv_dir = self.base_dir / "venv"
        
    def ensure_venv(self, requirements_path: str = None):
        """
        Проверяет наличие venv. Если нет - создает.
        Если есть requirements.txt, устанавливает зависимости.
        """
        if not self.venv_dir.exists():
            self.log_signal.emit(f"Creating venv at {self.venv_dir}...")
            try:
                subprocess.check_call([sys.executable, "-m", "venv", str(self.venv_dir)])
                self.log_signal.emit("Venv created successfully.")
            except subprocess.CalledProcessError as e:
                self.log_signal.emit(f"Error creating venv: {e}")
                self.finished_signal.emit(False, str(e))
                return

        python_executable = self.get_python_executable()
        
        # Обновляем pip
        subprocess.call([python_executable, "-m", "pip", "install", "--upgrade", "pip"])

        if requirements_path and os.path.exists(requirements_path):
            self.log_signal.emit(f"Installing requirements from {requirements_path}...")
            try:
                subprocess.check_call([python_executable, "-m", "pip", "install", "-r", requirements_path])
                self.log_signal.emit("Requirements installed.")
            except subprocess.CalledProcessError as e:
                self.log_signal.emit(f"Error installing requirements: {e}")
                self.finished_signal.emit(False, str(e))
                return
                
        self.finished_signal.emit(True, python_executable)

    def get_python_executable(self) -> str:
        if os.name == 'nt':
            return str(self.venv_dir / "Scripts" / "python.exe")
        else:
            return str(self.venv_dir / "bin" / "python")

class ScriptExecutor(QObject):
    """
    Запускает скрипты в отдельном процессе.
    """
    output_signal = Signal(str)
    error_signal = Signal(str)
    finished_signal = Signal(int)
    
    def __init__(self):
        super().__init__()
        self.process = QProcess()
        self.process.readyReadStandardOutput.connect(self._handle_stdout)
        self.process.readyReadStandardError.connect(self._handle_stderr)
        self.process.finished.connect(self._handle_finished)

    def run_script(self, python_path: str, script_path: str, args: list = None, cwd: str = None, env_vars: dict = None):
        if self.process.state() != QProcess.NotRunning:
            self.output_signal.emit("Process is already running. Stopping previous process...")
            self.process.kill()
            self.process.waitForFinished()
        
        program = python_path
        arguments = [script_path] + (args if args else [])
        
        self.process.setProgram(program)
        self.process.setArguments(arguments)
        
        if cwd:
            self.process.setWorkingDirectory(cwd)
            
        if env_vars:
            env = self.process.processEnvironment()
            for k, v in env_vars.items():
                env.insert(k, v)
            self.process.setProcessEnvironment(env)
            
        self.output_signal.emit(f"Starting: {script_path} with args {args} in {cwd}\n")
        self.process.start()

    def stop(self):
        if self.process.state() != QProcess.NotRunning:
            self.process.kill()

    def _handle_stdout(self):
        data = self.process.readAllStandardOutput()
        text = data.data().decode('utf-8', errors='replace') # Replace invalid characters
        self.output_signal.emit(text)

    def _handle_stderr(self):
        data = self.process.readAllStandardError()
        text = data.data().decode('utf-8', errors='replace')
        self.error_signal.emit(text)

    def _handle_finished(self, exit_code, exit_status):
        self.finished_signal.emit(exit_code)
