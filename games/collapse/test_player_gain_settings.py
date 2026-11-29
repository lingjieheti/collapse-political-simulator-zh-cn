import os
from pathlib import Path
import subprocess
import tempfile
import unittest


HERE = Path(__file__).resolve().parent


@unittest.skipUnless(os.name == 'nt', 'Windows .NET Framework compiler required')
class PlayerGainSettingsTests(unittest.TestCase):
    def test_strict_multiplier_parsing_and_persistence(self):
        compiler = Path(os.environ['SystemRoot']) / 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
        with tempfile.TemporaryDirectory() as directory:
            program = Path(directory) / 'PlayerGainSettingsTests.exe'
            subprocess.run([str(compiler), '/nologo', '/out:' + str(program),
                            str(HERE / 'PlayerGainSettings.cs'),
                            str(HERE.parents[1] / 'tools/PlayerGainSettingsTests.cs')], check=True, timeout=30)
            subprocess.run([str(program)], check=True, timeout=30)
