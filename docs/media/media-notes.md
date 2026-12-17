# Glint Motion README media

Looping GIFs for the README, one per recipe plus the Gallery sample. They live here, outside the package
(`tools/check_package.py` checks only `Packages/dev.bruno-fernandes.glint`). This repo has no Git LFS, so each GIF
stays small: at most 5 s and 3 MB (the script fails over 3 MB).

## How they're made

```bash
tools/readme_gifs.sh            # the toast draft; or a comma list of shots, or "all"
```

`Assets/StoreMedia/Editor` (dev project only, not in the package) builds each scene in an offscreen panel, runs the
recipe's own code from `Documentation~/recipes` on a manual Glint clock stepped exactly 1/60 s per frame, and writes
PNG frames at 2× (1280 × 720) to `Recordings/ReadmeGifs`. ffmpeg halves them to 640 × 360 at 30 fps with a palette
built per GIF, and loops them. Scenes use the Gallery sample's palette in plain inline styles: no art files, the
default Unity theme font. Close any Editor that has this project open first.

## Drafts

| File | Size | What |
| --- | --- | --- |
| `toast.gif` | 47 KB, 3.6 s, 640 × 360, 30 fps | Toast: enter, wait, exit, over a quiet game screen |

## Capture setup for the rest

Each one is already a shot in `Assets/StoreMedia/Editor/LiteShots.cs`; render with
`tools/readme_gifs.sh hp-bar-trail,staggered-list,number-counter` once the toast's look is approved.

| Shot | Loop | Recipe code | Beats |
| --- | --- | --- | --- |
| `hp-bar-trail` | 4.4 s | `HpBar` from hp-bar-trail.md | hit to 62 % at 0.5 s, to 28 % (fill turns red) at 1.7 s, heal to 100 % at 3.2 s |
| `staggered-list` | 3.8 s | `ListMotion.Reveal` from staggered-list.md | six menu rows reveal at 0.25 s; the list fades out at 3.2 s so the loop restarts empty |
| `number-counter` | 3.6 s | `Counter` from number-counter.md | gems 1,240 → 12,780 at 0.4 s, coins 48,500 → 489,800 at 1.2 s, both back at 2.6 s |
| `gallery` | ≤ 5 s | the Gallery sample | not a shot yet: see below |

**Gallery:** link the sample like the Pro repo links Prismfall (`ln -s ../../Packages/dev.bruno-fernandes.glint/Samples~/Gallery
Assets/Samples/Gallery`, ignored by git), then add a shot that clones `Gallery.uxml` with `Gallery.uss` into the
panel, sets the panel root's clock to the manual clock before adding `GlintGallery`'s behaviour, and records the
opening sequence (card, badge pop, list stagger, about 1.2 s) followed by Damage, Damage and Heal on the HP bar at
1.6, 2.4 and 3.6 s. `GlintGallery` runs from a `MonoBehaviour` on the default clock, so the shot drives the same calls
through the scene instead (or the sample gains a public `Play` for capture). Keep it under 5 s at 640 × 360.

When the GIFs are approved, embed them in the root `README.md` and the recipes page, for example
`![Toast](docs/media/toast.gif)`.

## Music

Lite GIFs are silent. If a Lite video is made, AI music (Flow Music) may be used in it only, never in the package;
record the track's source, generation date and commercial-use terms here.
