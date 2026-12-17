using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("BrunoCPF.Glint.Tests")]
[assembly: InternalsVisibleTo("BrunoCPF.Glint.Tests.Editor")]

// Glint FX (the paid package) joins the motion internals (overwrite, fill, StopAnimations, IsAnimating, first-frame
// writes) through these assemblies, which the same publisher owns. A public channel-extension API is planned.
[assembly: InternalsVisibleTo("BrunoCPF.Glint.Pro")]
[assembly: InternalsVisibleTo("BrunoCPF.Glint.Pro.Urp")]
[assembly: InternalsVisibleTo("BrunoCPF.Glint.Pro.InputSystem")]
[assembly: InternalsVisibleTo("BrunoCPF.Glint.Pro.Editor")]
