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

## GIFs

All 640 × 360, 30 fps, looping; embedded in the root `README.md`. Render with
`tools/readme_gifs.sh all` (it links the Gallery sample into `Assets/Samples/Gallery`, ignored by git).

| File | Size | Loop | What (code) |
| --- | --- | --- | --- |
| `gallery.gif` | 193 KB | 4.6 s | The Gallery sample's own UXML and USS, running the calls `GlintGallery` makes on the shot's manual clock (it is a `MonoBehaviour` on the default clock): card slides up, badge pops, list staggers in, glow breathes; Damage, Damage, Heal on the HP bar at 1.6, 2.4, 3.6 s |
| `hp-bar-trail.gif` | 14 KB | 4.4 s | `HpBar` from hp-bar-trail.md: hit to 62 % at 0.5 s, to 28 % (fill turns red) at 1.7 s, heal at 3.2 s |
| `staggered-list.gif` | 128 KB | 3.8 s | `ListMotion.Reveal` from staggered-list.md: six rows at 0.25 s, fade out at 3.2 s |
| `number-counter.gif` | 77 KB | 3.6 s | `Counter` from number-counter.md: gems and coins count up at 0.4 and 1.2 s, back at 2.6 s |
| `toast.gif` | 47 KB | 3.6 s | Toast: enter, wait, exit, over a quiet game screen |

The gallery GIF starts from the empty screen and ends after the heal, so its loop jumps back to the opening.

## Music

Lite GIFs are silent. If a Lite video is made, AI music (Flow Music) may be used in it only, never in the package;
record the track's source, generation date and commercial-use terms here.
