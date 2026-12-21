#!/usr/bin/env python3
"""Run the auxiliary logging fixture with the production shared display harness."""
from pathlib import Path
import subprocess
import sys


if __name__ == '__main__':
    directory = Path(__file__).resolve().parent
    runner = directory.parent / 'AuxiliaryOptflowLabel' / 'run-isolated.py'
    subprocess.run([sys.executable, str(runner), '--fixture',
                    str(directory / 'Fixture.cs.txt'), *sys.argv[1:]], check=True)
