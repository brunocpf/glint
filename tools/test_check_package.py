#!/usr/bin/env python3
"""Regression tests for tools/check_package.py. Run: python3 tools/test_check_package.py"""
from __future__ import annotations

import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import check_package  # noqa: E402

STATIC_STATE = """namespace BrunoCPF.Glint.Tests
{
    public sealed class ProbeTests
    {
        private static readonly object Shared = new object();
    }
}
"""

MARKED = """namespace BrunoCPF.Glint.Tests
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class ProbeTests
    {
        private static readonly object Shared = new object();
    }
}
"""


def statics_problems(source: str, folder: str) -> list[str]:
    with tempfile.TemporaryDirectory(dir=check_package.ROOT) as temp:  # rel() needs paths under the repo
        package = Path(temp) / "dev.bruno-fernandes.glint"
        (package / folder).mkdir(parents=True)
        (package / "package.json").write_text('{"name": "dev.bruno-fernandes.glint"}', encoding="utf-8")
        (package / folder / "ProbeTests.cs").write_text(source, encoding="utf-8")
        return [p for p in check_package.check_package(package) if "UAL0010" in p]


class StaticsAttributeTests(unittest.TestCase):
    def test_test_code_with_static_state_needs_the_attribute(self) -> None:
        # Unity 6.7 compiles a testable package's tests in the user's project and warns UAL0010 there (ScrubTests.Fade).
        self.assertEqual(len(statics_problems(STATIC_STATE, "Tests/Editor")), 1)

    def test_runtime_code_with_static_state_needs_the_attribute(self) -> None:
        self.assertEqual(len(statics_problems(STATIC_STATE, "Runtime")), 1)

    def test_marked_test_code_passes(self) -> None:
        self.assertEqual(statics_problems(MARKED, "Tests/Editor"), [])


class HiddenMetaTests(unittest.TestCase):
    def test_files_in_tilde_folders_need_a_meta_and_get_one(self) -> None:
        # The Asset Store exporter dropped Documentation~ from the first upload: Unity never writes metas there.
        with tempfile.TemporaryDirectory(dir=check_package.ROOT) as temp:
            package = Path(temp) / "dev.bruno-fernandes.glint"
            (package / "Documentation~" / "recipes").mkdir(parents=True)
            (package / "Documentation~" / "recipes" / "toast.md").write_text("# Toast", encoding="utf-8")
            (package / "Documentation~" / ".DS_Store").write_text("", encoding="utf-8")
            self.assertEqual([p.name for p in check_package.hidden_entries_missing_meta(package)], ["toast.md"])
            check_package.write_hidden_metas(package)
            meta = (package / "Documentation~" / "recipes" / "toast.md.meta").read_text(encoding="utf-8")
            self.assertIn("TextScriptImporter:", meta)
            self.assertEqual(check_package.hidden_entries_missing_meta(package), [])


if __name__ == "__main__":
    unittest.main()
