import os
from pathlib import Path
import subprocess
import tempfile
import unittest


HERE = Path(__file__).resolve().parent


@unittest.skipUnless(os.name == 'nt', 'Windows .NET Framework compiler required')
class MinistryFundingTests(unittest.TestCase):
    def test_transfers_and_receipts(self):
        compiler = Path(os.environ['SystemRoot']) / 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
        with tempfile.TemporaryDirectory() as directory:
            program = Path(directory) / 'MinistryFundingTests.exe'
            subprocess.run([str(compiler), '/nologo', '/codepage:65001', '/out:' + str(program),
                            str(HERE / 'MinistryFunding.cs'),
                            str(HERE.parents[1] / 'tools/MinistryFundingTests.cs')], check=True, timeout=30)
            subprocess.run([str(program)], check=True, timeout=30)
