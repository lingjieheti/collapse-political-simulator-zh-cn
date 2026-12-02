import os
from pathlib import Path
import re
import subprocess
import tempfile
import unittest

HERE = Path(__file__).resolve().parent


class EventModifierPreviewTests(unittest.TestCase):
    def test_industry_policy_effect_target_and_sign_at_all_tiers(self):
        entries = {}
        for line in (HERE / 'revisions.tsv').read_text('utf-8-sig').splitlines():
            table, row, label = line.split('\t', 2)
            if table == 'system_text':
                entries[int(row)] = label
        # Native monthly settlement for buildings, industry and logistics.
        rates = ((30, 20, 10, 0, -3, -4), (25, 15, 7, 0, -2, -3),
                 (20, 10, 5, 0, -1, -2), (3, 2, 1, 0, -5, -10),
                 (4, 3, 2, 0, -7, -13), (5, 4, 3, 0, -10, -15))
        for band, row in enumerate(rates):
            for tier, rate in enumerate(row):
                text = entries[1595 + 6 * band + tier]
                with self.subTest(policy=band, tier=tier):
                    if rate == 0:
                        self.assertIn('无直接调整', text)
                        continue
                    budget = (band < 3 and tier < 3) or (band >= 3 and tier >= 4)
                    self.assertIn('国库余额' if budget else '本行业发展值', text)
                    self.assertIn(('加算' if rate > 0 else '扣减') + str(abs(rate)) + '%', text)
                    if budget:
                        self.assertIn('赤字会' + ('扩大' if rate > 0 else '缩小'), text)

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
