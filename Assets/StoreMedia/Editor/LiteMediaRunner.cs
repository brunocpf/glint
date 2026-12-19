using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace BrunoCPF.Glint.StoreMedia
{
    /// <summary>
    /// Renders the README GIF frames for the recipes in Play mode: each shot builds a small plain-USS scene in an offscreen
    /// panel on a manual Glint clock, stepped exactly 1/60 s per frame, and writes PNG frames that tools/readme_gifs.sh
    /// turns into GIFs. Dev project only: nothing here ships in the package.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    [InitializeOnLoad]
    internal static class LiteMediaRunner
    {
        private const string JobKey = "BrunoCPF.Glint.StoreMedia.Job";
        private const float Frame = 1f / 60f;
        private static IEnumerator? _routine;

        static LiteMediaRunner()
        {
            if (SessionState.GetString(JobKey, "").Length == 0)
            {
                return;
            }

            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            if (SessionState.GetString(JobKey + ".State", "") == "done" && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Finish();
            }
        }

        /// <summary>
        /// Batch-mode entry: <c>-executeMethod BrunoCPF.Glint.StoreMedia.LiteMediaRunner.RenderFromCommandLine
        /// -mediaOut &lt;folder&gt; [-mediaShots name,name|all] [-mediaScale n]</c>: n is the render scale (default 2; 3 makes
        /// the 640 x 360 scenes 1920 x 1080 for store screenshots). Quits with 0 when every shot rendered.
        /// </summary>
        public static void RenderFromCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            int o = Array.IndexOf(args, "-mediaOut");
            int s = Array.IndexOf(args, "-mediaShots");
            string output = o >= 0 ? args[o + 1] : throw new ArgumentException("-mediaOut <folder> is required");
            SessionState.SetString(JobKey, Path.GetFullPath(output) + "|" + (s >= 0 ? args[s + 1] : "all"));
            SessionState.SetString(JobKey + ".State", "pending");
            int k = Array.IndexOf(args, "-mediaScale");
            SessionState.SetInt(JobKey + ".Scale", k >= 0 ? int.Parse(args[k + 1], System.Globalization.CultureInfo.InvariantCulture) : 2);
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            string state = SessionState.GetString(JobKey + ".State", "");
            if (change == PlayModeStateChange.EnteredPlayMode && state == "pending")
            {
                SessionState.SetString(JobKey + ".State", "running");
                string[] job = SessionState.GetString(JobKey, "").Split('|');
                _routine = Run(job[0], job[1]);
                EditorApplication.update += Tick;
            }
            else if (change == PlayModeStateChange.EnteredEditMode && state == "done")
            {
                Finish();
            }
        }

        private static void Tick()
        {
            bool more;
            bool failed = false;
            try
            {
                more = _routine!.MoveNext();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                failed = true;
                more = false;
            }

            if (!more)
            {
                EditorApplication.update -= Tick;
                SessionState.SetBool(JobKey + ".Failed", failed);
                SessionState.SetString(JobKey + ".State", "done");
                EditorApplication.ExitPlaymode();
            }
        }

        private static void Finish()
        {
            bool failed = SessionState.GetBool(JobKey + ".Failed", false);
            SessionState.EraseString(JobKey);
            SessionState.EraseString(JobKey + ".State");
            SessionState.EraseBool(JobKey + ".Failed");
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            Debug.Log("Store media: " + (failed ? "FAILED" : "done"));
            EditorApplication.Exit(failed ? 1 : 0);
        }

        private static IEnumerator Run(string output, string names)
        {
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/StoreMedia/StoreMediaTheme.tss");
            foreach (LiteShot shot in names == "all" ? LiteShots.All : names.Split(',').Select(LiteShots.Named))
            {
                Debug.Log("Store media: rendering " + shot.Name);
                string folder = Path.Combine(output, shot.Name);
                Directory.CreateDirectory(folder);
                foreach (string old in Directory.GetFiles(folder, "*.png"))
                {
                    File.Delete(old);
                }

                int scale = SessionState.GetInt(JobKey + ".Scale", 2);
                var target = new RenderTexture(shot.Width * scale, shot.Height * scale, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                target.Create();
                PanelSettings settings = ScriptableObject.CreateInstance<PanelSettings>();
                settings.scaleMode = PanelScaleMode.ConstantPixelSize;
                settings.scale = scale; // 2x by default, downscaled by ffmpeg for clean edges
                settings.forceGammaRendering = true;
                settings.clearColor = true;
                settings.colorClearValue = Color.black;
                settings.themeStyleSheet = theme;
                settings.targetTexture = target;
                var host = new GameObject("Store media panel");
                host.SetActive(false);
                var document = host.AddComponent<UIDocument>();
                document.panelSettings = settings;
                host.SetActive(true);
                yield return null;

                GlintClock clock = GlintClock.Manual();
                VisualElement root = document.rootVisualElement;
                root.SetGlintClock(clock);
                Action<float> onTime = shot.Build(root);
                yield return null;
                yield return null;

                int frames = Mathf.RoundToInt(shot.Duration * 60);
                for (int i = 0; i <= frames; i++)
                {
                    onTime((float)clock.Time);
                    yield return null; // render the state at this time
                    File.WriteAllBytes(Path.Combine(folder, "frame_" + i.ToString("0000") + ".png"), Png(target));
                    clock.Step(Frame);
                }

                Object.DestroyImmediate(host);
                settings.targetTexture = null;
                Object.DestroyImmediate(settings);
                target.Release();
                Object.DestroyImmediate(target);
                Debug.Log("Store media: " + shot.Name + " wrote " + (frames + 1) + " frames");
            }
        }

        private static byte[] Png(RenderTexture target)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            var read = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false, true);
            read.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            read.Apply();
            RenderTexture.active = previous;
            Color32[] pixels = read.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i].a = 255;
            }

            read.SetPixels32(pixels);
            byte[] png = read.EncodeToPNG();
            Object.DestroyImmediate(read);
            return png;
        }
    }
}
