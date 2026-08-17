from __future__ import annotations

import tempfile
import unittest
from pathlib import Path

from dataset_inspector import inspect_dataset, parse_chart


VALID_CHART = """osu file format v14

[General]
AudioFilename: audio.mp3
Mode: 3

[Metadata]
Title:Test Song
Artist:Test Artist
Creator:Test Mapper
Version:Normal

[Difficulty]
CircleSize:4

[HitObjects]
64,192,1000,1,0,0:0:0:0:
320,192,2000,128,0,3000:0:0:0:0:
"""


class DatasetInspectorTests(unittest.TestCase):
    def test_parse_valid_4k_chart(self) -> None:
        with tempfile.TemporaryDirectory() as temporary_directory:
            chart_path = Path(temporary_directory) / "test.osu"
            audio_path = chart_path.with_name("audio.mp3")
            chart_path.write_text(VALID_CHART, encoding="utf-8")
            audio_path.write_bytes(b"audio")

            chart = parse_chart(chart_path, Path(temporary_directory))

            self.assertTrue(chart.eligible_4k)
            self.assertEqual(chart.note_count, 2)
            self.assertEqual(chart.hold_count, 1)
            self.assertEqual(chart.duration_ms, 2_000)
            self.assertEqual(chart.issues, ())

    def test_invalid_mode_key_and_missing_audio_are_reported(self) -> None:
        text = VALID_CHART.replace("Mode: 3", "Mode: 0").replace(
            "CircleSize:4", "CircleSize:7"
        )
        with tempfile.TemporaryDirectory() as temporary_directory:
            chart_path = Path(temporary_directory) / "invalid.osu"
            chart_path.write_text(text, encoding="utf-8")

            chart = parse_chart(chart_path, Path(temporary_directory))

            self.assertFalse(chart.eligible_4k)
            self.assertIn("not_mania", chart.issues)
            self.assertIn("not_4k", chart.issues)
            self.assertIn("missing_audio", chart.issues)

    def test_duplicate_chart_and_audio_groups_are_detected(self) -> None:
        with tempfile.TemporaryDirectory() as temporary_directory:
            root = Path(temporary_directory)
            for folder_name in ("one", "two"):
                folder = root / folder_name
                folder.mkdir()
                (folder / "map.osu").write_text(VALID_CHART, encoding="utf-8")
                (folder / "audio.mp3").write_bytes(b"same-audio")

            report = inspect_dataset(root)

            self.assertEqual(report.chart_count, 2)
            self.assertEqual(report.eligible_4k_count, 2)
            self.assertEqual(len(report.duplicate_chart_groups), 1)
            self.assertEqual(len(report.duplicate_audio_groups), 1)


if __name__ == "__main__":
    unittest.main()
