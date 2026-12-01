"""Country names, Russian-only labels and real substitutions in political reports."""
from pathlib import Path
import re
import unittest

import collapse


class CountryTextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.rows = collapse.load_edits()

    def test_saletian_region_uses_same_name_on_map_and_in_details(self):
        gui = self.rows['gui_text']
        for primary, repeated, name in (
            (195, 2180, '萨莱蒂安人民民主边疆区'), (196, 2181, '萨莱蒂安边疆区'),
        ):
            self.assertEqual(gui[primary], name)
            self.assertEqual(gui[repeated], name)

    def test_news_keeps_national_actors_and_does_not_invert_outcomes(self):
        event = self.rows['event_text']
        panel = self.rows['gui_text']
        members = ['保加利亚', '拉脱维亚', '立陶宛', '罗马尼亚', '斯洛伐克', '斯洛文尼亚', '爱沙尼亚']
        for country in members:
            with self.subTest(country=country):
                self.assertEqual(event[7139].count(country), 1)
        for row, terms in {
            1320: ('塞尔维亚', '民主派'), 4773: ('朝鲜政府向美国让步', '数亿美元'),
            4948: ('伊拉克库尔德斯坦',), 5584: ('土耳其',), 7093: ('阿富汗',),
            7136: ('美国财政部', '俄罗斯与乌克兰'), 7152: ('北约第五次东扩受挫', '美国'),
            7987: ('捷克斯洛伐克解体',), 8501: ('越南社会主义共和国', '主权国家联盟'),
        }.items():
            for term in terms:
                self.assertIn(term, event[row])
        self.assertIn('没有俄罗斯士兵', panel[1517])
        self.assertNotIn('失踪', panel[1517])
        self.assertEqual(panel[2490], '超级大国')
        self.assertIn('1993年1月1日', event[7990])
        self.assertIn('次年1月1日', event[7984])
        self.assertIn('1995年1月6日', event[4574])

    def test_ministry_seven_effects_substitute_all_three_metrics_after_the_description(self):
        # MinistryController passes this header, budget, work and loyalty in order.
        for row, changes in ((1318, ('−25', '+1.0', '−0.5')), (1325, ('−30', '+0.5', '−1.0'))):
            text = self.rows['gui_text'][row].format('说明\n', '预算', '指标甲', '指标乙')
            self.assertEqual(text, '说明\n预算：{}；指标甲：{}；指标乙：{}。'.format(*changes))

    def test_russian_modifier_labels_have_visible_names_and_preserve_party_colors(self):
        expected = {
            1512: '教会', 1513: '谣言', 1516: '宣传', 1517: '工会', 1518: '大学教研室',
            1519: '环保', 1520: '协议', 1521: '派系', 1522: '明星', 1524: '破坏活动',
            1525: '宣传鼓动', 1526: '阶级冲突', 1527: '发展建筑业', 1528: '发展工业', 1529: '发展物流业',
        }
        for row, label in expected.items():
            value = self.rows['system_text'][row]
            self.assertEqual(re.sub('<[^>]+>', '', value), label)
            self.assertEqual(value.startswith('<color='), row < 1527)

    def test_crisis_speeches_keep_the_chosen_party_or_player_title(self):
        fragments = Path(collapse.__file__).with_name('narrative_fragments.tsv')
        values = {}
        for line in fragments.read_text('utf-8').splitlines():
            row, _, target = line.split('\t')
            values.setdefault(int(row), []).append(target)
        for row in (365, 375, 396, 404, 424, 433, 453, 460):
            for title in ('主席先生', '主席女士'):
                self.assertIn(title, ''.join(values[row]).format(title))
        for row in (*range(438, 441), 485, 511, 535, *range(3449, 3453)):
            self.assertIn('测试党', ''.join(values[row]).format('测试党'))
        self.assertEqual(self.rows['event_text'][3315], '主席女士')
        self.assertIn('主席女士', self.rows['event_text'][2395].format('主席女士'))


if __name__ == '__main__':
    unittest.main()
