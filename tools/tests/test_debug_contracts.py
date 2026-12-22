"""Check optional assembly declarations without claiming a Unity compilation."""
import copy
import json
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[2]


def read_json(relative):
    return json.loads((ROOT / relative).read_text(encoding="utf-8-sig"))


def check_optional_module(assembly, owner, support, references):
    """Keep each independent activation guard and its version source explicit."""
    expected = {
        "name": owner + ".Debug",
        "references": set(references),
        "defineConstraints": {
            "ODIN_INSPECTOR_4_1", support, "UNITY_EDITOR || DEBUG_TOOLS"
        },
    }
    if assembly.get("name") != expected["name"]:
        raise ValueError("Wrong optional module identity")
    for field in ("references", "defineConstraints"):
        values = assembly.get(field)
        if (not isinstance(values, list) or
                len(values) != len(set(values)) or set(values) != expected[field]):
            raise ValueError("Wrong optional module " + field)
    if assembly.get("versionDefines") != [{
        "name": "com.riseon.debug",
        "expression": "[5.0.0,6.0.0)",
        "define": support,
    }]:
        raise ValueError("Wrong supported Debug version gate")
    if assembly.get("includePlatforms") or assembly.get("excludePlatforms"):
        raise ValueError("A platform filter invalidates representative coverage")


class DebugContractTests(unittest.TestCase):
    def modules(self):
        return (
            ("Core", "RiseOn.Achievement", "ACHIEVEMENT_SUPPORT_DEBUG", {
                "RiseOn.Achievement", "RiseOn.Debug", "RiseOn.Debug.Tools",
                "RiseOn.Data", "RiseOn.Core", "UniTask",
            }),
            ("Cloud", "RiseOn.Achievement.Cloud",
             "ACHIEVEMENT_CLOUD_SUPPORT_DEBUG", {
                 "RiseOn.Achievement.Cloud", "RiseOn.Debug", "RiseOn.Debug.Tools",
                 "RiseOn.Core", "UniTask",
             }),
        )

    def test_authored_optional_modules_keep_independent_guards(self):
        for package, owner, support, references in self.modules():
            with self.subTest(package=package):
                assembly = read_json(
                    package + "/Runtime/Debug/" + owner + ".Debug.asmdef")
                check_optional_module(assembly, owner, support, references)

    def test_missing_guards_and_changed_boundaries_are_rejected(self):
        for package, owner, support, references in self.modules():
            original = read_json(
                package + "/Runtime/Debug/" + owner + ".Debug.asmdef")
            mutations = []
            for guard in original["defineConstraints"]:
                changed = copy.deepcopy(original)
                changed["defineConstraints"].remove(guard)
                mutations.append(("missing " + guard, changed))
            for field, value in (
                ("references", original["references"] + ["RiseOn.Auth"]),
                ("includePlatforms", ["Editor"]),
                ("excludePlatforms", ["Android"]),
            ):
                changed = copy.deepcopy(original)
                changed[field] = value
                mutations.append((field, changed))
            for expression in ("[3.0.0,4.0.0)", "[4.0.0,5.0.0)",
                               "[5.0.0,7.0.0)", "(5.0.0,6.0.0)",
                               "[5.0.0,6.0.0]"):
                changed = copy.deepcopy(original)
                changed["versionDefines"][0]["expression"] = expression
                mutations.append(("range " + expression, changed))
            for field, value in (
                ("name", "com.riseon.unrelated"),
                ("expression", "[3.0.0,6.0.0)"),
                ("define", "UNRELATED_SUPPORT_DEBUG"),
            ):
                changed = copy.deepcopy(original)
                changed["versionDefines"][0][field] = value
                mutations.append(("version " + field, changed))
            for label, changed in mutations:
                with self.subTest(package=package, mutation=label):
                    with self.assertRaises(ValueError):
                        check_optional_module(changed, owner, support, references)

    def test_primary_and_editor_assemblies_do_not_reference_optional_debug(self):
        for package, owner, _, _ in self.modules():
            for directory, suffix in (("Runtime", ""), ("Editor", ".Editor")):
                with self.subTest(package=package, directory=directory):
                    assembly = read_json(
                        package + "/" + directory + "/" + owner + suffix + ".asmdef")
                    self.assertFalse(any(
                        name.startswith("RiseOn.Debug") or name.endswith(".Debug")
                        for name in assembly["references"]))

    def test_dependency_closure_keeps_core_absence_and_cloud_auth_distinct(self):
        core = read_json("Core/package.json")["dependencies"]
        cloud = read_json("Cloud/package.json")["dependencies"]
        self.assertNotIn("com.riseon.debug", core)
        self.assertNotIn("com.riseon.auth", core)
        self.assertNotIn("com.riseon.achievement.cloud", core)
        self.assertIn("com.riseon.auth", cloud)
        self.assertIn("com.riseon.achievement", cloud)
        # Cloud tests legitimately use Debug through the real Auth dependency.
        tests = read_json(
            "Cloud/Tests/EditMode/RiseOn.Achievement.Cloud.Tests.asmdef")
        self.assertIn("TestAssemblies", tests["optionalUnityReferences"])
        self.assertIn("RiseOn.Debug", tests["references"])
        self.assertIn("RiseOn.Debug.Editor", tests["references"])


if __name__ == "__main__":
    unittest.main()