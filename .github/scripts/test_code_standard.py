import subprocess
import tempfile
import unittest
from pathlib import Path

from check_code_standard import LICENSE_HEADER, source_files, source_problems


class SourceChecksTest(unittest.TestCase):
    def test_source_discovery_includes_new_files_and_skips_deleted_and_ignored_files(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            subprocess.run(["git", "init", "-q", directory], check=True)
            (root / ".gitignore").write_text("Ignored.cs\n", encoding="utf-8")
            for name in ("Tracked.cs", "Deleted.cs", "New.cs", "Ignored.cs"):
                (root / name).write_text("", encoding="utf-8")
            (root / "External").mkdir()
            (root / "External/Vendor.cs").write_text("", encoding="utf-8")
            subprocess.run(["git", "add", "Tracked.cs", "Deleted.cs", "External"], cwd=root, check=True)
            (root / "Deleted.cs").unlink()
            self.assertEqual(source_files(root), ["New.cs", "Tracked.cs"])

    def test_syntax_rules(self):
        samples = {
            "Base/Container.cs": r'''namespace Zetori.Base {
                class Container {
                    class Nested {}
                    string url = "https://example.com";
                    string script = @"try {} catch {} /* string */";
                    string raw = """//not a comment""";
                    string label = $"Result {string.Join("//", items)}";
                    void Run() { try {} catch (Exception) { throw; } }
                }
            }''',
            "Tests/Zetori.Tests/Base/Config/Time.cs": "namespace UnityEngine { class Time {} }",
            "Tests/Zetori.Tests/Base/Other.cs": "namespace UnityEngine { class Other {} }",
            "Player/File.cs": "namespace Zetori.Player; class File {}",
            "Hud/Views.cs": "namespace Zetori.Hud { class Views {} enum Extra {} }",
            "Shared/Point.cs": "namespace Zetori.Shared { record Position(int X); }",
            "Player/Name.cs": "namespace Zetori.Player { class Name {} } // text",
            "UI/Panel.Window.cs": "namespace Zetori.UI { partial class Panel {} }",
            "UI/Panel.Invalid.cs": "namespace Zetori.UI { class Panel {} }",
            "UI/Panel.Other.cs": "namespace Zetori.UI { partial class Other {} }",
            "UI/Label.cs": "namespace Zetori.UI { /* text */ class Label {} }",
            "Base/Feature.cs": """namespace Zetori.Base {
                class Feature : ObjectComponent {
                    protected override void Awake() => base.Awake();
                    protected override void OnDestroy() { }
                    void Start() { CasterConfig.Scale.SettingChanged += Changed; }
                }
            }""",
            "UI/Controls.cs": """namespace Zetori.UI {
                class Controls {
                    void Draw() {
                        surface.HorizontalArea(cached);
                        surface.HorizontalArea(() => DrawButton());
                    }
                }
            }""",
            "Base/Loader.cs": """namespace Zetori.Base {
                class Loader {
                    void Run() { try {} catch (Exception e) when (Filter(e)) { } }
                }
            }""",
        }
        with tempfile.TemporaryDirectory() as directory:
            for name, content in samples.items():
                path = Path(directory, name)
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_text("\n".join([*LICENSE_HEADER, content, ""]), encoding="utf-8")
            problems = source_problems(samples, cwd=directory)
        self.assertCountEqual(problems, [
            "Tests/Zetori.Tests/Base/Other.cs: expected one block-scoped namespace Zetori.Tests.Base",
            "Player/File.cs: expected one block-scoped namespace Zetori.Player",
            "Hud/Views.cs: expected one top-level type named Views",
            "Shared/Point.cs: expected one top-level type named Point",
            "Player/Name.cs: line 4: comment outside the license header",
            "UI/Panel.Invalid.cs: expected one top-level type named Panel.Invalid",
            "UI/Panel.Other.cs: expected one top-level type named Panel.Other",
            "UI/Label.cs: line 4: comment outside the license header",
            "Base/Feature.cs: line 7: missing base.OnDestroy()",
            "Base/Feature.cs: line 8: use WatchSetting for component settings",
            "UI/Controls.cs: line 8: use a scoped surface row for inline controls",
            "Base/Loader.cs: line 6: empty catch block",
        ])


if __name__ == "__main__":
    unittest.main()
