using System.IO;
using UnityEngine;

namespace BreakoutIsle.QA
{
    /// <summary>
    /// Records the main camera (including the HUD, switched to camera space) to numbered JPEG frames at a fixed
    /// frame rate, for assembling demo videos with ffmpeg. Works in batch mode with graphics.
    /// </summary>
    public sealed class QaFrameRecorder : MonoBehaviour
    {
        public string OutputFolder;
        public int Width = 1280;
        public int Height = 720;
        public int Quality = 88;
        public int FrameCount { get; private set; }
        public bool Recording { get; private set; }

        private RenderTexture _target;
        private Texture2D _readback;
        private Camera _camera;

        public static QaFrameRecorder Begin(string folder, int fps = 30)
        {
            var go = new GameObject("QA Frame Recorder");
            DontDestroyOnLoad(go);
            var recorder = go.AddComponent<QaFrameRecorder>();
            recorder.OutputFolder = folder;
            Directory.CreateDirectory(folder);
            Time.captureFramerate = fps;
            recorder.Recording = true;
            return recorder;
        }

        public void Stop()
        {
            Recording = false;
            if (_target != null) _target.Release();
        }

        private void LateUpdate()
        {
            if (!Recording) return;
            if (_camera == null || !_camera.isActiveAndEnabled)
            {
                _camera = Camera.main;
                if (_camera == null) return;
                foreach (var canvas in FindObjectsByType<Canvas>())
                {
                    if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = _camera;
                    canvas.planeDistance = 1f;
                    var layers = SortingLayer.layers;
                    canvas.sortingLayerID = layers[layers.Length - 1].id;
                    canvas.sortingOrder = 32000;
                }
            }
            if (_target == null)
            {
                _target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
                _readback = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            }
            var previous = _camera.targetTexture;
            _camera.targetTexture = _target;
            _camera.Render();
            _camera.targetTexture = previous;
            var active = RenderTexture.active;
            RenderTexture.active = _target;
            _readback.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            _readback.Apply(false);
            RenderTexture.active = active;
            File.WriteAllBytes(Path.Combine(OutputFolder, $"f{FrameCount:00000}.jpg"), _readback.EncodeToJPG(Quality));
            FrameCount++;
        }
    }
}
