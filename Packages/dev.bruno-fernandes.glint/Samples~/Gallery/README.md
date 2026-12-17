# Gallery sample

One screen that shows the core of Glint Motion. Open `Gallery.unity` and enter Play mode.

- **FadeIn / Animate**: `card.FadeIn(0.4f)` and a slide-up with `Animate(...).Ease(CubicBezier.Css(...))`.
- **Keyframes**: a pop (`At(0.6f, ..., Ease.Out)` per-segment easing) and a breathing loop played with
  `iterations: GlintMotion.Infinite` and `PlaybackDirection.Alternate`.
- **Stagger**: `list.Children().Stagger(0.06f, ...)` with `Fill.Both`, so waiting items show their first frame.
- **Transition**: an HP bar whose fill retargets with `Transition.Set` and whose trail lags behind it.
- The opening is a `GlintMotion.Sequence()`.

Everything is in `GlintGallery.cs`, `Gallery.uxml` and `Gallery.uss`. The sample uses no art files: shapes and
colours are plain USS, and text uses the default Unity theme (`GalleryTheme.tss`).
