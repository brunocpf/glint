#!/usr/bin/env python3
"""Asset Store and project-rule checks for Glint packages. No Unity needed.

Usage: python3 tools/check_package.py [--write-metas] [package_dir ...]
Defaults to every Packages/dev.bruno-fernandes.glint* folder under the repository root.
Exit code 1 lists every violation.
"""
from __future__ import annotations

import hashlib
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
REQUIRED_FIELDS = ("name", "displayName", "version", "unity", "unityRelease", "author", "description")
ALLOWED_DEPENDENCY = re.compile(r"^(com\.unity\.|dev\.bruno-fernandes\.glint)")
ART_EXTENSIONS = {".png", ".jpg", ".jpeg", ".tga", ".psd", ".exr", ".tif", ".tiff", ".gif", ".webp",
                  ".ttf", ".otf", ".woff", ".woff2", ".svg", ".fbx", ".obj", ".glb", ".blend",
                  ".wav", ".ogg", ".mp3", ".aif", ".aiff", ".mp4", ".webm", ".mov"}
VIDEO_EXTENSIONS = {".mp4", ".webm", ".mov"}
ALLOWED_ART_LICENSES = {"CC0", "public-domain", "unity-demo", "procedural", "OFL"}
FILE_NAMESPACE = re.compile(r"^\s*namespace\s+[\w.]+\s*;", re.M)
NAMESPACE = re.compile(r"^\s*namespace\s+([\w.]+)", re.M)
# A type declaration; with block namespaces, one at column 0 sits outside every namespace (the global namespace).
TYPE_DECLARATION = re.compile(
    r"^(?P<indent>[ \t]*)(?:\[[^\]\n]*\]\s*)*"
    r"(?:(?:public|internal|private|protected|static|sealed|abstract|partial|readonly|unsafe|ref|file|new)\s+)*"
    r"(?:class|struct|interface|enum|record|delegate)\s+[A-Za-z_]", re.M)


def global_types(text: str) -> list[str]:
    """Type declarations in the global namespace (store rule 2.5.a): any in a file with no namespace, or at column 0
    beside block namespaces. Files with a file-scoped namespace are reported separately."""
    if FILE_NAMESPACE.search(text):
        return []
    has_namespace = NAMESPACE.search(text) is not None
    return [text[match.start():].split("\n", 1)[0].strip() for match in TYPE_DECLARATION.finditer(text)
            if not has_namespace or match.group("indent") == ""]
MUTABLE_STATIC = re.compile(r"\bstatic\s+(?!readonly\b|class\b|extern\b|partial\b|void\b|async\b|implicit\b|explicit\b|operator\b)(?:event\s+)?[\w.]+(?:<[^;(){}]*>)?\??(?:\[\])?\s+(?!operator\b)[A-Za-z_]\w*\s*(?:=(?![=>])[^;{}]*;|;|\{\s*get;\s*(?:private\s+|internal\s+)?set;)")
# [AutoStaticsCleanup] alone did not reset statics on Unity 6.7 (M0 spike 7b), so it is not accepted as a reset.
# [NoAutoStaticsCleanup] stays as an explicit opt-out marker.
STATIC_RESET = ("SubsystemRegistration", "InitializeOnEnterPlayMode")
# Unity 6.7 warns (UAL0010/UAL0013) on any type with static fields, auto-properties or events that lacks one of these.
ANY_STATIC = re.compile(MUTABLE_STATIC.pattern.replace(r"(?!readonly\b|", r"(?:readonly\s+)?(?!", 1).replace(r"\{\s*get;\s*(?:private\s+|internal\s+)?set;)", r"\{\s*get;)"))
STATICS_ATTRIBUTE = ("NoAutoStaticsCleanup", "AutoStaticsCleanup")
IMMUTABLE_READONLY = re.compile(r"\bstatic\s+readonly\s+(?:int|uint|long|float|double|bool|byte|char|string|decimal|short)\b")


def needs_statics_attribute(text: str) -> bool:
    """Static fields, auto-properties or events, except readonly primitives and strings (Unity doesn't flag those)."""
    return any(not IMMUTABLE_READONLY.match(match.group(0)) for match in ANY_STATIC.finditer(text))
LITE_PACKAGE = "dev.bruno-fernandes.glint"
# Files outside Git LFS stay small. Lite never uses LFS (UPM git URLs and OpenUPM don't fetch LFS objects);
# Pro may, for the binary types its .gitattributes routes through LFS.
NON_LFS_SIZE_BUDGET = 1024 * 1024
LFS_RULE = re.compile(r"^\*\.(\w+)\s.*\bfilter=lfs\b", re.M)


def git_root(path: Path) -> Path:
    for candidate in (path, *path.parents):
        if (candidate / ".git").exists():
            return candidate
    return ROOT


def lfs_extensions(repo: Path) -> set[str]:
    attributes = repo / ".gitattributes"
    text = attributes.read_text(encoding="utf-8") if attributes.is_file() else ""
    return {"." + extension.lower() for extension in LFS_RULE.findall(text)}


INTERNAL_REFLECTION = re.compile(r"BindingFlags\.NonPublic|UnityEditorInternal|UnityEngine\.Internal|InternalsVisibleTo\(\"Unity")


TEXT_IMPORTER_SUFFIXES = {".md", ".txt", ".json", ".html", ".htm", ".xml", ".yaml", ".csv", ".bytes"}


def hidden_entries_missing_meta(package: Path) -> list[Path]:
    """Files under a ~ folder (Documentation~, Samples~, Web~) that have no .meta. Unity never imports these folders, so
    it never writes their metas, and the Asset Store exporter silently leaves out any file without one. (Folders
    without one are fine: the importer creates them.)"""
    missing = []
    for path in sorted(package.rglob("*")):
        parts = path.relative_to(package).parts
        if not any(part.endswith("~") for part in parts[:-1]):
            continue
        if path.is_dir() or path.name.endswith(".meta") or path.name.startswith("."):
            continue
        if not path.with_name(path.name + ".meta").exists():
            missing.append(path)
    return missing


def write_hidden_metas(package: Path) -> list[Path]:
    """Writes the metas hidden_entries_missing_meta reports, with GUIDs derived from the package-relative path."""
    written = []
    for path in hidden_entries_missing_meta(package):
        relative = f"{package.name}/{path.relative_to(package).as_posix()}"
        guid = hashlib.md5(relative.encode("utf-8")).hexdigest()
        if path.suffix.lower() in TEXT_IMPORTER_SUFFIXES:
            body = "TextScriptImporter:\n"
        else:
            body = "DefaultImporter:\n"
        meta = (f"fileFormatVersion: 2\nguid: {guid}\n{body}  externalObjects: {{}}\n  userData: \n"
                "  assetBundleName: \n  assetBundleVariant: \n")
        path.with_name(path.name + ".meta").write_text(meta, encoding="utf-8", newline="\n")
        written.append(path)
    return written


def check_package(package: Path) -> list[str]:
    problems: list[str] = []
    rel = lambda p: p.relative_to(ROOT).as_posix()

    manifest_path = package / "package.json"
    if not manifest_path.is_file():
        return [f"{rel(package)}: missing package.json"]
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    for field in REQUIRED_FIELDS:
        if not manifest.get(field):
            problems.append(f"{rel(manifest_path)}: missing '{field}' (Asset Store 5.2.e)")
    for dependency in manifest.get("dependencies", {}):
        if not ALLOWED_DEPENDENCY.match(dependency):
            problems.append(f"{rel(manifest_path)}: dependency {dependency} is not a Unity or Glint package (5.2.c)")
    repo = git_root(package)
    lfs = lfs_extensions(repo)
    if manifest.get("name") == LITE_PACKAGE and lfs:
        problems.append(f"{rel(repo / '.gitattributes')}: Glint Motion must not use Git LFS (UPM git installs can't fetch it)")
    for path in package.rglob("*"):
        if path.is_file() and path.suffix.lower() not in lfs and path.stat().st_size > NON_LFS_SIZE_BUDGET:
            problems.append(f"{rel(path)}: over the 1 MB budget for files outside Git LFS")
    if "unity" in manifest.get("name", "").split(".")[2:]:
        problems.append(f"{rel(manifest_path)}: package name must not contain the Unity trademark (2.5.a)")

    for required in ("README.md", "CHANGELOG.md", "LICENSE.md", "Third-Party Notices.txt", "llms.txt",
                     "Documentation~/index.md", "Documentation~/AGENTS.md", "Documentation~/ai-disclosure.md"):
        if not (package / required).is_file():
            problems.append(f"{rel(package)}: missing {required}")

    for path in hidden_entries_missing_meta(package):
        problems.append(f"{rel(path)}: no .meta, so the Asset Store exporter leaves it out (run with --write-metas)")

    art_manifest_path = package / "art-manifest.json"
    art_manifest = {}
    if art_manifest_path.is_file():
        art_manifest = json.loads(art_manifest_path.read_text(encoding="utf-8"))

    for path in sorted(package.rglob("*")):
        relative = path.relative_to(package).as_posix()
        installed = f"Packages/{package.name}/{relative}"
        if len(installed) >= 150:
            problems.append(f"{installed}: path is {len(installed)} characters; the limit is 150 (2.1)")
        if path.is_dir() and path.name == "AssetStoreTools":
            problems.append(f"{rel(path)}: folders named AssetStoreTools are not allowed (2.1)")
        if not path.is_file():
            continue
        suffix = path.suffix.lower()
        if suffix in VIDEO_EXTENSIONS:
            problems.append(f"{rel(path)}: no videos inside the package (2.3)")
        if suffix in ART_EXTENSIONS:
            entry = art_manifest.get(relative)
            if not entry:
                problems.append(f"{rel(path)}: not listed in art-manifest.json (art policy)")
            elif entry.get("license") not in ALLOWED_ART_LICENSES:
                problems.append(f"{rel(path)}: licence '{entry.get('license')}' is outside the art policy")
            elif entry.get("license") == "OFL" and suffix not in {".ttf", ".otf", ".woff", ".woff2"}:
                problems.append(f"{rel(path)}: OFL is accepted for fonts only")
            elif entry.get("license") == "procedural" and not entry.get("generator"):
                problems.append(f"{rel(path)}: procedural art must name its generator script")
        if suffix == ".cs":
            text = path.read_text(encoding="utf-8")
            if FILE_NAMESPACE.search(text):
                problems.append(f"{rel(path)}: file-scoped namespace; Unity 6.7 compiles C# 9 (use a block namespace)")
            for declaration in global_types(text):
                problems.append(f"{rel(path)}: '{declaration}' is in the global namespace; put it in BrunoCPF.Glint (2.5.a)")
            for namespace in NAMESPACE.findall(text):
                if not namespace.startswith("BrunoCPF.Glint"):
                    problems.append(f"{rel(path)}: namespace {namespace} is outside BrunoCPF.Glint (2.5.a)")
                if "Unity" in namespace.split("."):
                    problems.append(f"{rel(path)}: namespace {namespace} uses the Unity trademark (2.5.a)")
            if INTERNAL_REFLECTION.search(text):
                problems.append(f"{rel(path)}: reflection into non-public or Unity internal APIs (2.5.g)")
            # Tests too: Unity compiles them in the user's project when they're testable, and the warning shows there.
            if needs_statics_attribute(text) and not any(k in text for k in STATICS_ATTRIBUTE):
                problems.append(f"{rel(path)}: type with static state lacks [NoAutoStaticsCleanup] (Unity 6.7 warning UAL0010)")
            if "/Tests/" not in f"/{relative}" and MUTABLE_STATIC.search(text) and not any(k in text for k in STATIC_RESET):
                problems.append(f"{rel(path)}: mutable static state with no reset; Domain Reload may be off (2.5.h)")
        if path.name.endswith(".asmdef"):
            if not (path.parent / "csc.rsp").is_file():
                problems.append(f"{rel(path)}: no csc.rsp beside the asmdef")
            if not json.loads(path.read_text(encoding="utf-8"))["name"].startswith("BrunoCPF.Glint"):
                problems.append(f"{rel(path)}: assembly name must start with BrunoCPF.Glint")
    return problems


def main(argv: list[str]) -> int:
    write_metas = "--write-metas" in argv
    argv = [arg for arg in argv if arg != "--write-metas"]
    packages = [Path(arg).resolve() for arg in argv] or sorted((ROOT / "Packages").glob("dev.bruno-fernandes.glint*"))
    if write_metas:
        for package in packages:
            for path in write_hidden_metas(package):
                print(f"wrote {path.relative_to(ROOT).as_posix()}.meta")
    problems = [problem for package in packages for problem in check_package(package)]
    for problem in problems:
        print(problem)
    print(f"{len(packages)} package(s) checked, {len(problems)} problem(s).")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
