import json
from pathlib import Path
import tempfile
import unittest

from PIL import Image

from qualify import ProofError, SIZE, asset_path, batch, measure, require_visual, separate, verify_guard


class QualificationTests(unittest.TestCase):
    def test_accepted_single_tile_and_rejected_outside_or_unchanged(self):
        with tempfile.TemporaryDirectory() as directory:
            before, after = (Path(directory) / f"{stem}.png" for stem in ("before", "after"))
            with Image.new("RGB", SIZE) as image:
                image.save(before)
                project = [4, 7, 76, 55]
                with self.assertRaisesRegex(ProofError, "No changed"):
                    require_visual(measure(before, before, project))
                image.putpixel((75, 54), (1, 2, 3))
                image.save(after)
                measurement = measure(before, after, project)
                self.assertEqual(measurement["changed_pixels"], 1)
                self.assertEqual(measurement["diff_bounds"], (75, 54, 76, 55))
                require_visual(measurement)
                image.putpixel((76, 54), (1, 2, 3))
                image.save(after)
                with self.assertRaisesRegex(ProofError, "outside projected tile"):
                    require_visual(measure(before, after, project))

    def test_guard_requires_expected_reason_and_exact_bytes(self):
        message = "Graphic layer 'Render_0', cell (1,2): baked wall/floor placement cells cannot be edited."
        verify_guard(message, "Render_0", 1, 2, b"before", b"before")
        with self.assertRaisesRegex(ProofError, "wrong reason"):
            verify_guard("unrelated import error", "Render_0", 1, 2, b"before", b"before")
        with self.assertRaisesRegex(ProofError, "wrote"):
            verify_guard(message, "Render_0", 1, 2, b"before", b"edited")

    def test_output_never_overlaps_inputs_and_asset_path_cannot_escape(self):
        root = Path(tempfile.gettempdir()) / "proof"
        source = root / "source"
        separate(root / "other", [source])
        for output in (root, source, source / "captures"):
            with self.assertRaisesRegex(ProofError, "disjoint"):
                separate(output, [source])
        for path in ("../outside", str(root)):
            with self.assertRaisesRegex(ProofError, "relative"):
                asset_path(source, path)

    def test_batch_records_failure_and_continues(self):
        with tempfile.TemporaryDirectory() as directory:
            output = Path(directory)

            def run(scenario, folder, proof):
                if scenario["id"] == 1:
                    raise ProofError("target is protected")
                proof["changed_pixels"] = 42

            self.assertEqual(batch([{"id": 1}, {"id": 2}], output, run), 1)
            statuses = json.loads((output / "summary.json").read_text())
            self.assertEqual(statuses, [
                {"id": 1, "status": "failed", "error": "ProofError: target is protected"},
                {"id": 2, "status": "passed", "changed_pixels": 42},
            ])
            self.assertTrue((output / "1" / "proof.json").is_file())
            self.assertTrue((output / "2" / "proof.json").is_file())


if __name__ == "__main__":
    unittest.main()
