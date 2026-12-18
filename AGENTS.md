# Glint Motion: repository guide for agents

This repo holds **Glint Motion** (`Packages/dev.bruno-fernandes.glint`), the free MIT core of Glint FX, plus the
Unity project used to develop it. The plan, with API sketches, milestones and Asset Store rules:
https://claude.ai/artifact/CuztCxdasDxukzBsn6ngto. The paid package lives in the private `brunocpf/glint-pro` repo,
which embeds this package unchanged.

## Targets
- Unity 6.7 LTS is the reference editor; the package declares `"unity": "6000.7"` (the oldest installed
  editor it is tested on) and must also compile on Unity 7.
- **C# 9 only** (Unity 6.x compiles nothing newer): block namespaces; no `record` types or `init` in public API, no
  `required`, `field`, collection expressions, primary constructors or extension members. .NET Standard 2.1 APIs.
- No dependencies beyond Unity's built-in `com.unity.modules.uielements`. Lite must never depend on Pro.

## Rules (Asset Store guidelines in brackets)
- Everything lives in namespace `BrunoCPF.Glint` (sub-namespaces only for `Tests`, `Editor` and `Samples`) [2.5.a].
- XML docs on every public member; `tools/check_build.sh` fails on CS1591.
- Every mutable static resets with `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`,
  because Domain Reload may be disabled [2.5.h]. `tools/check_package.py` flags statics without a reset.
- No reflection into non-public or Unity internal APIs [2.5.g]. No obsolete-API warnings on the newest Unity [2.5.i].
- Menus only under `Window/Glint/` [2.5.1]. Never add, update or remove the user's packages.
- Motion runs on a Glint clock, never `Time.deltaTime`, so tests and captures can step it exactly.
- Shipped `csc.rsp` files only enable nullable. Strictness (warnings as errors, docs, style) lives in `tooling/dotnet`.

## Art policy
Samples, demos and marketing use only CC0 or public-domain art, Unity's free demo assets, or art generated
procedurally by deterministic scripts. No attribution-required licences. No generative-AI images, icons or fonts.
Fonts need a redistributable licence such as OFL. Every shipped art file would be listed in an
`art-manifest.json` (none today: the package ships no art), as `{"<path>": {"license":
"CC0|public-domain|unity-demo|procedural|OFL", "source": "...", "generator": "<script, for procedural>"}}`, and
third-party ones in `Third-Party Notices.txt`.

## AI disclosure
Code and docs are written with AI assistance; keep `Documentation~/ai-disclosure.md` accurate.

## Checks
```bash
python3 tools/check_package.py      # store rules, art policy, statics, namespaces, required files
python3 tools/test_check_package.py # regression tests for the checker itself
tools/check_build.sh                # strict C# 9 compile against the newest installed 6000.7 (else 7000) editor
```
Unity tests: open the project in Unity 6.7 and run EditMode and PlayMode tests in the Test Runner, or use
`-runTests -testPlatform EditMode` in batchmode.
