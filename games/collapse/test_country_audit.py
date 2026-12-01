"""Regression examples for country references in the English, Russian and Chinese tables."""
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parent))
import audit


class CountryAuditTests(unittest.TestCase):
    def test_second_country_must_survive_translation(self):
        self.assertTrue(audit.missing_entity(
            'Slovakia and Slovenia', 'Словакия и Словения', '斯洛伐克与邻国'))
        self.assertFalse(audit.missing_entity(
            'Slovakia and Slovenia', 'Словакия и Словения', '斯洛 伐克和斯洛文 尼亚'))

    def test_federation_does_not_stand_in_for_a_successor(self):
        self.assertTrue(audit.missing_entity(
            'Czechoslovakia and Slovakia', 'Чехословакия и Словакия', '捷克斯洛伐克'))
        self.assertTrue(audit.missing_entity(
            'Belarus and Russia', 'Беларусь и Россия', '白俄罗斯'))

    def test_both_source_languages_and_localized_country_aliases(self):
        self.assertFalse(audit.missing_entity('Belarus', 'Беларусь', '白俄罗斯共和国'))
        self.assertFalse(audit.missing_entity('Belarus', 'Беларусь', '白罗斯共和国'))
        self.assertFalse(audit.missing_entity('Iraq', 'в соседнем государстве', '邻国'))


if __name__ == '__main__':
    unittest.main()
