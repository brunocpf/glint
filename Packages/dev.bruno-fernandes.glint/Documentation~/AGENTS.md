# Glint Motion: guide for coding agents

Read this before writing code that uses `dev.bruno-fernandes.glint`.

- One namespace: `using BrunoCPF.Glint;`. UXML: `xmlns:glint="BrunoCPF.Glint"`.
- Names follow CSS where CSS has the concept (`Opacity`, `Translate`, `cubic-bezier`, `Fill.Both`).
- Every motion returns a `MotionHandle`: await it, cancel it, or complete it.
- All motion runs on a Glint clock. Tests and captures use `GlintClock.Manual()` and `Advance`.
- Respect reduced motion; opt out per motion only where the design keeps it.

The API is being built in milestone M1; this file grows with it.
