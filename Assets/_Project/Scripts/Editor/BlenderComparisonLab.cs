using System.IO;
using Fairground.View.Attractions.BalloonThrow.Factories;
using Fairground.View.Attractions.BasketballHoop.Factories;
using Fairground.View.Attractions.DuckFishing.Factories;
using Fairground.View.Attractions.PunchingBall.Factories;
using Fairground.View.Attractions.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fairground.Editor
{
    /// <summary>
    /// Builds each attraction machine the way the game does, in an empty scene, and renders it from the same cameras the
    /// Blender scripts use for their preview PNGs (same positions, targets, lenses, sky, sun and ground), so the two can
    /// be compared image to image. Writes Temp/lab/&lt;machine&gt;_&lt;view&gt;.png.
    /// Menu: Fairground/Render Blender comparison. Also runs once when Temp/lab.request exists.
    /// </summary>
    static class BlenderComparisonLab
    {
        const int Layer = 31;
        const int Width = 1280;
        const int Height = 720;

        readonly struct View
        {
            public readonly string Name;
            public readonly Vector3 Camera;
            public readonly Vector3 Target;
            public readonly float Lens;

            public View(string name, Vector3 camera, Vector3 target, float lens)
            {
                Name = name;
                Camera = camera;
                Target = target;
                Lens = lens;
            }
        }

        static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        static string Request => Path.Combine(Root, "Temp", "lab.request");
        static string OutDir => Path.Combine(Root, "Temp", "lab");

        [InitializeOnLoadMethod]
        static void Boot()
        {
            if (!File.Exists(Request))
                return;

            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode)
                    return;

                File.Delete(Request);
                try { Run(); }
                catch (System.Exception e) { File.WriteAllText(Path.Combine(Root, "Temp", "lab_error.txt"), e.ToString()); }
            };
        }

        [MenuItem("Fairground/Render Blender comparison")]
        static void Run()
        {
            Directory.CreateDirectory(OutDir);
            Scene previous = SceneManager.GetActiveScene();
            Scene lab = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(lab);

            var others = new System.Collections.Generic.List<Light>();
            foreach (Light l in Object.FindObjectsByType<Light>())
                if (l.gameObject.scene != lab && l.enabled)
                {
                    others.Add(l);
                    l.enabled = false;
                }

            var sunGo = new GameObject("LabSun");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            RenderSettings.sun = sun;
            BlenderLighting.ApplyEnvironment(true);
            sunGo.layer = Layer;

            var camGo = new GameObject("LabCamera");
            camGo.layer = Layer;
            Camera cam = camGo.AddComponent<Camera>();
            cam.cullingMask = 1 << Layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BlenderLighting.SkyBackground;
            cam.allowHDR = false;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;

            Render("balloon", new BalloonThrowMachineFactory().Create().gameObject, cam,
                new Color(0.20f, 0.20f, 0.21f, 1f),
                new[]
                {
                    new View("preview", new Vector3(-5.2f, 2.6f, -8.8f), new Vector3(0f, 1.9f, -0.8f), 32),
                    new View("preview_front", new Vector3(0f, 2f, -7.6f), new Vector3(0f, 2.1f, 0f), 36),
                    new View("preview_console", new Vector3(0.4f, 1.7f, -4f), new Vector3(0.2f, 0.95f, -2.6f), 46),
                });

            Render("basketball", new BasketballMachineFactory().Create().transform.root.gameObject, cam,
                new Color(0.20f, 0.20f, 0.21f, 1f),
                new[]
                {
                    new View("preview", new Vector3(-3.6f, 2.3f, -7.4f), new Vector3(0f, 1.3f, -1f), 32),
                    new View("preview_front", new Vector3(0f, 1.7f, -7.2f), new Vector3(0f, 1.4f, -1f), 34),
                    new View("preview_console", new Vector3(0.6f, 1.5f, -5.4f), new Vector3(0.1f, 0.8f, -3.2f), 36),
                });

            Render("punching", new PunchPadFactory().Create().transform.root.gameObject, cam,
                new Color(0.20f, 0.20f, 0.21f, 1f),
                new[]
                {
                    new View("preview", new Vector3(-1.9f, 1.7f, -5.4f), new Vector3(0.05f, 1.35f, -0.2f), 32),
                    new View("preview_front", new Vector3(0f, 1.5f, -4.6f), new Vector3(0f, 1.4f, 0f), 40),
                    new View("preview_arm", new Vector3(-0.3f, 2f, -2.6f), new Vector3(0.2f, 1.9f, -0.6f), 40),
                });

            Render("duck", new DuckFishingMachineFactory().Create().gameObject, cam,
                new Color(0.42f, 0.43f, 0.46f, 1f),
                new[]
                {
                    new View("preview", new Vector3(-4.6f, 2.4f, -5.6f), new Vector3(0.4f, 1.6f, 0.6f), 32),
                    new View("preview_front", new Vector3(0f, 1.9f, -5.2f), new Vector3(0f, 1.9f, 0f), 36),
                    new View("preview_tank", new Vector3(0.3f, 2f, -2.6f), new Vector3(0f, 0.95f, 0.5f), 40),
                });

            foreach (Light l in others)
                if (l != null)
                    l.enabled = true;

            cam.targetTexture = null;
            rt.Release();
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(lab, true);
            File.WriteAllText(Path.Combine(Root, "Temp", "lab_done.txt"), "ok");
        }

        static void Render(string name, GameObject machine, Camera cam, Color ground, View[] views)
        {
            // factories build any prop in their own world position; Blender has the model at the origin
            machine.transform.position = Vector3.zero;
            SetLayer(machine);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.02f, -2.5f);
            floor.transform.localScale = new Vector3(20f, 0.04f, 20f);
            floor.GetComponent<Renderer>().sharedMaterial = BlenderLook.Create(ground, 0.85f);
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.layer = Layer;

            foreach (View v in views)
            {
                cam.transform.position = v.Camera;
                cam.transform.rotation = Quaternion.LookRotation(v.Target - v.Camera, Vector3.up);
                float halfH = Mathf.Atan(18f / v.Lens * (Height / (float)Width));
                cam.fieldOfView = 2f * halfH * Mathf.Rad2Deg;
                cam.Render();

                RenderTexture.active = cam.targetTexture;
                var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false, false);
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(OutDir, name + "_" + v.Name + ".png"), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }

            Object.DestroyImmediate(floor);
            Object.DestroyImmediate(machine);
        }

        static void SetLayer(GameObject go)
        {
            go.layer = Layer;
            foreach (Transform t in go.transform)
                SetLayer(t.gameObject);
        }
    }
}
