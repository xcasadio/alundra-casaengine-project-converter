import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

import catalog
from qualify import ProofError


class CatalogueTests(unittest.TestCase):
    def test_resume_keeps_an_interrupted_attempt_and_verifies_the_checkpoint(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            run = root / "run.json"
            catalog.write(run, {"ids": [2, 41]})
            config = catalog.q.sha(run)
            map_dir = root / "41"
            partial = catalog.new_attempt(map_dir)
            catalog.write(partial / "trace.json", {"interrupted": True})
            self.assertEqual(catalog.completed(root, [2, 41]), {})

            attempt = catalog.new_attempt(map_dir)
            self.assertNotEqual(attempt, partial)
            reason = attempt / "selection-error.json"
            catalog.write(reason, {"error": "No usable cell"})
            result = {"id": 41, "run": config, "status": "failed", "attempt": attempt.name,
                      "files": catalog.digest_files(attempt), "error": "No usable cell"}
            catalog.write(map_dir / "checkpoint.json", result)
            self.assertTrue((partial / "trace.json").exists())
            self.assertEqual(catalog.completed(root, [2, 41]), {41: result})

            reason.write_text(json.dumps({"error": "Other"}), encoding="utf-8")
            with self.assertRaisesRegex(ProofError, "digest mismatch"):
                catalog.completed(root, [2, 41])

    def test_selector_uses_the_observed_camera_and_excludes_an_invisible_attempt(self):
        selector = catalog.Selector.__new__(catalog.Selector)
        selector.id, selector.fill = 41, True
        selector.layers = [{"name": f"Render_{n}"} for n in range(3)]
        selector.cells_by_edit = [(1, 3, 42, 5), (2, 3, 42, 5), (2, 3, 20, 5)]
        with patch.object(selector, "replacement", return_value=8):
            reference = selector.predict()
            self.assertEqual(reference, selector.predict())
            self.assertEqual((reference["layer"], reference["cell"], reference["old"]),
                             ("Render_2", [3, 42], 0))
            retried = selector.retry({"scenario": reference, "changed_pixels": 0,
                                      "frame": {"Camera": [160, -712]}})
            self.assertEqual((retried["layer"], retried["cell"]), ("Render_1", [3, 42]))
            with self.assertRaisesRegex(ProofError, "absent visual delta"):
                selector.retry({"scenario": reference, "changed_pixels": 1,
                                "frame": {"Camera": [160, -712]}})
