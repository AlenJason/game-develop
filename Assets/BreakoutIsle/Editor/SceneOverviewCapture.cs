using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace BreakoutIsle.Editor
{
    /// <summary>QA helper: renders a whole level from above to a PNG (run without -nographics).</summary>
    public static class SceneOverviewCapture
    {
        public static void CaptureFromCommandLine()
        {
            var args = System.Environment.GetCommandLineArgs();
            string scene = null, output = null;
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-captureScene") scene = args[i + 1];
                if (args[i] == "-captureOut") output = args[i + 1];
            }
            try
            {
                Capture(scene, output, 24);
                EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static void Capture(string scenePath, string output, int pixelsPerUnit)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var bounds = new Bounds();
            var first = true;
            foreach (var map in Object.FindObjectsByType<Tilemap>())
            {
                map.CompressBounds();
                if (map.cellBounds.size.x == 0) continue;
                var b = map.localBounds;
                b.center = map.transform.TransformPoint(b.center);
                if (first) { bounds = b; first = false; }
                else bounds.Encapsulate(b);
            }
            foreach (var sprite in Object.FindObjectsByType<SpriteRenderer>()) // props drawn past the tiles (house rows, trees)
                if (sprite.sprite != null && sprite.enabled) bounds.Encapsulate(sprite.bounds);
            bounds.Expand(2f);
            var width = Mathf.CeilToInt(bounds.size.x * pixelsPerUnit);
            var height = Mathf.CeilToInt(bounds.size.y * pixelsPerUnit);
            var cameraObject = new GameObject("Overview Camera");
            var cam = cameraObject.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = bounds.size.y / 2f;
            cam.aspect = bounds.size.x / bounds.size.y;
            cam.transform.position = new Vector3(bounds.center.x, bounds.center.y, -20f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.08f);
            foreach (var other in Object.FindObjectsByType<Camera>())
                if (other != cam) other.enabled = false;
            foreach (var canvas in Object.FindObjectsByType<Canvas>()) canvas.enabled = false;
            // 2D point lights build their mesh in LateUpdate, which never runs in a batch capture: build it now so the
            // overview shows the lights the player sees.
            var updateMesh = typeof(UnityEngine.Rendering.Universal.Light2D).GetMethod("UpdateMesh",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            foreach (var light in Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>())
                updateMesh?.Invoke(light, new object[] { true });
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllBytes(output, tex.EncodeToPNG());
            RenderTexture.active = null;
            Debug.Log("Captured " + scenePath + " -> " + output + " (" + width + "x" + height + ")");
        }
    }
}
