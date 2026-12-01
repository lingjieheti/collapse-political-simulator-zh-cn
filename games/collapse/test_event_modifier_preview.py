import os
from pathlib import Path
import re
import subprocess
import tempfile
import unittest

HERE = Path(__file__).resolve().parent


class EventModifierPreviewTests(unittest.TestCase):
    def test_entire_index_has_valid_slots_and_states(self):
        index = (HERE / 'EventModifierIndex.cs').read_text('utf-8')
        rows = re.findall(r'case (\d+): return "([^"]*)";', index)
        self.assertEqual(len(rows), 116)
        self.assertEqual(len(dict(rows)), len(rows))
        token = re.compile(r'(\d+)(?:=-?\d+|[+-]\d+|\*|\?(?:\d+(?:/\d+)*)?)')
        for event, encoded in rows:
            choices = encoded.split(';')
            self.assertLessEqual(len(choices), 16, event)
            for choice in filter(None, choices):
                ids = []
                for item in choice.split(','):
                    match = token.fullmatch(item)
                    self.assertIsNotNone(match, (event, item))
                    ids.append(int(match[1]))
                self.assertEqual(ids, sorted(set(ids)))
                self.assertLess(max(ids), 225)
        self.assertEqual(dict(rows)['487'], '108=2;108=3;108=4;')
        self.assertEqual(dict(rows)['816'], '4?4/5;4=5')

    @unittest.skipUnless(os.name == 'nt', 'Windows .NET Framework compiler required')
    def test_hover_and_locked_labels_without_unity(self):
        compiler = Path(os.environ['SystemRoot']) / 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
        with tempfile.TemporaryDirectory() as folder:
            program = Path(folder) / 'preview.exe'
            subprocess.run([compiler, '/nologo', '/codepage:65001', '/out:' + str(program),
                            HERE / 'EventModifierPreview.cs', HERE / 'EventModifierIndex.cs',
                            HERE.parents[1] / 'tools/EventModifierPreviewTests.cs'], check=True, timeout=40)
            subprocess.run([program], check=True, timeout=15)
