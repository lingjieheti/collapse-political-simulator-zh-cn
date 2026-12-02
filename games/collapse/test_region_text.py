import unittest

import collapse


class RegionTextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.rows = collapse.load_edits()

    def test_each_project_has_the_same_name_on_the_card_and_in_the_menu(self):
        gui = self.rows['gui_text']
        for project in range(7):
            card = gui[200 + project].format('')
            with self.subTest(card=card):
                name, price, tail = gui[207 + project].format('\n').split('\n')
                self.assertEqual(name, card)
                self.assertEqual((price, tail), ('预算：500', ''))
        self.assertIn('行政资源：5.0', gui[214])

    def test_saletian_party_and_stats_are_named_consistently(self):
        gui = self.rows['gui_text']
        self.assertIn('效忠党', self.rows['other_text'][61])
        self.assertIn('效忠党', gui[246].format('\n', 40, 55))
        self.assertIn('效忠党', self.rows['event_text'][4771])
        self.assertEqual(gui[2734], '当地对我国的依赖度')
        self.assertEqual(gui[2740], '当地生活水平')
        self.assertEqual(gui[2741], '少数民族人口占比')

    def test_map_description_refers_to_the_statistic_used_for_colouring(self):
        modes = self.rows['system_text']
        self.assertIn('激进', modes[24])
        self.assertIn('激进', modes[1694])
        self.assertIn('州长', modes[498])
        self.assertIn('州长', modes[1695])
