# Glint Motion media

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
| `gallery.gif` | 162 KB | 4.6 s | The Gallery sample's own UXML and USS, running the calls `GlintGallery` makes on the shot's manual clock (it is a `MonoBehaviour` on the default clock): card slides up, badge pops, list staggers in, glow breathes; Damage, Damage, Heal on the HP bar at 1.6, 2.4, 3.6 s |
| `hp-bar-trail.gif` | 14 KB | 4.4 s | `HpBar` from hp-bar-trail.md: hit to 62 % at 0.5 s, to 28 % (fill turns red) at 1.7 s, heal at 3.2 s |
| `staggered-list.gif` | 128 KB | 3.8 s | `ListMotion.Reveal` from staggered-list.md: six rows at 0.25 s, fade out at 3.2 s |
| `number-counter.gif` | 77 KB | 3.6 s | `Counter` from number-counter.md: gems and coins count up at 0.4 and 1.2 s, back at 2.6 s |
| `toast.gif` | 47 KB | 3.6 s | Toast: enter, wait, exit, over a quiet game screen |

The gallery GIF starts from the empty screen and ends after the heal, so its loop jumps back to the opening.

## Asset Store images

In `store/`, for the Glint Motion listing. Its own mark and palette, in the Glint FX family look, so the two listings
never look alike (Asset Store guideline 2.1.f): the prism's outline around a solid keyframe diamond, trailed by fading
copies; mint into ice and blue, no violet; flat motion tiles (easing curves, a keyframe track, a staggered list, an HP
bar with a trail, a toast) instead of FX's glass effect tiles. The tag line says "free".

| File | Size | What |
| --- | --- | --- |
| `store/key-icon.png` | 35 KB | 160 × 160: the mark, no text |
| `store/key-card.png` | 139 KB | 420 × 280: the mark and GLINT / MOTION on two lines |
| `store/key-cover.png` | 2.8 MB | 1950 × 1300: mark, wordmark, "Free, deterministic motion for UI Toolkit", publisher, tiles |
| `store/key-social.png` | 820 KB | 1200 × 630: the mark and the tiles, no text |
| `store/01-gallery.png` | 1.0 MB | 1920 × 1080: the Gallery sample at 2.75 s (card in, badge popped, list in, HP bar mid-trail) |
| `store/02-hp-bar-trail.png` | 0.9 MB | The HP bar recipe at 1.8 s: the fill has dropped to 28 %, the trail still lags |
| `store/03-staggered-list.png` | 0.9 MB | The staggered list recipe at 0.43 s, rows still arriving |
| `store/04-number-counter.png` | 0.9 MB | The number counter recipe at 1.42 s, coins mid-count |
| `store/05-toast.png` | 0.9 MB | The toast recipe at 0.57 s, just in |

The key images are rendered by the Glint FX store-media project's brand generator (`MotionArt.cs`, shots
`motion-cover`, `motion-card`, `motion-social`, `motion-icon`; that project is private), with the Exo 2 font (OFL). The
screenshots are rendered here: `tools/store_screenshots.sh` renders the scenes at 1920 × 1080 on a manual clock and
`tools/store_screenshots.py` frames one frame of each over the `motion-backdrop` image with a title, a description and
the recipe's own code line (JetBrains Mono, OFL). Scene pixels are the package's output, only scaled down.

## Music

Lite GIFs are silent. If a Lite video is made, AI music (Flow Music) may be used in it only, never in the package;
record the track's source, generation date and commercial-use terms here.
