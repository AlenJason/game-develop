
using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEngine;

namespace BreakoutIsle.Editor
{
    internal static class PrisonWayfinding
    {
        private static readonly Color Metal = new Color(0.12f, 0.18f, 0.23f);
        private static readonly Color Warm = new Color(0.96f, 0.83f, 0.56f);
        private static readonly Color Cool = new Color(0.65f, 0.87f, 0.94f);

        internal static void DressCellRoute()
        {
            var root = new GameObject("Cell Route Markings").transform;
            FloorLine(root, "Vent intake brackets", Warm, 0.055f,
                new Vector2(7.3f, 9.8f), new Vector2(7.3f, 9.55f), new Vector2(8.7f, 9.55f), new Vector2(8.7f, 9.8f));
            FloorLine(root, "Vent outlet brackets", Cool, 0.055f,
                new Vector2(18.3f, 9.8f), new Vector2(18.3f, 9.55f), new Vector2(19.7f, 9.55f), new Vector2(19.7f, 9.8f));
            FloorLine(root, "Sheltered edge by vent outlet", Cool, 0.055f,
                new Vector2(19.35f, 9.0f), new Vector2(20.35f, 9.0f), new Vector2(20.35f, 9.42f));
            FloorLine(root, "Office threshold base", Metal, 0.16f, new Vector2(23.18f, 10.03f), new Vector2(26.82f, 10.03f));
            FloorLine(root, "Office threshold edge", Cool, 0.045f, new Vector2(23.18f, 9.98f), new Vector2(26.82f, 9.98f));
            Plaque(root, "Exit Passage Sign", "SANG PHÒNG GIẶT", new Vector2(38.35f, 15.12f), 3.5f, 0.44f, Warm);
        }

        internal static void DressLaundryRoute()
        {
            var root = new GameObject("Laundry Route Markings").transform;
            FloorLine(root, "Cafeteria threshold ticks", Warm, 0.065f,
                new Vector2(18.86f, 6.19f), new Vector2(18.86f, 6.63f), new Vector2(19.24f, 6.63f));
            FloorLine(root, "Laundry threshold ticks", Cool, 0.065f,
                new Vector2(22.17f, 6.63f), new Vector2(22.55f, 6.63f), new Vector2(22.55f, 6.19f));
            FloorLine(root, "Cafeteria waiting recess", Warm, 0.055f,
                new Vector2(18.51f, 6.05f), new Vector2(18.51f, 5.72f), new Vector2(17.86f, 5.72f));
            FloorLine(root, "Laundry waiting recess", Cool, 0.055f,
                new Vector2(22.73f, 6.05f), new Vector2(22.73f, 5.72f), new Vector2(23.38f, 5.72f));
            Plaque(root, "To Laundry", "PHÒNG GIẶT  →", new Vector2(18.25f, 9.8f), 2.5f, 0.37f, Cool);
            Plaque(root, "To Cafeteria", "←  NHÀ ĂN", new Vector2(23.05f, 9.8f), 2.2f, 0.37f, Warm);
            Plaque(root, "Main Power Label", "ĐIỆN NHÀ ĂN", new Vector2(5.08f, 23.45f), 1.8f, 0.36f, Warm);
            Plaque(root, "Camera Cutoff Label", "CAM", new Vector2(32f, 4.52f), 0.92f, 0.33f, Cool);
        }

        internal static void DressFence(GateInteractable gate)
        {
            var mark = new GameObject("Worn Fence Ties").transform;
            mark.SetParent(gate.transform, false);
            mark.localPosition = new Vector2(0f, -0.04f);
            var ties = new Color(0.86f, 0.68f, 0.38f, 0.86f);
            Line(mark, "Left frayed tie", "Props", -430, ties, 0.06f,
                new Vector3(-0.33f, 0.20f), new Vector3(-0.18f, 0.1f), new Vector3(-0.25f, -0.05f));
            Line(mark, "Right frayed tie", "Props", -430, ties, 0.06f,
                new Vector3(0.34f, 0.20f), new Vector3(0.19f, 0.07f), new Vector3(0.28f, -0.08f));

            var sparksObject = new GameObject("Kìm chạm lưới", typeof(ParticleSystem));
            sparksObject.transform.SetParent(gate.transform, false);
            sparksObject.transform.localPosition = new Vector2(0f, -0.12f);
            var sparks = sparksObject.GetComponent<ParticleSystem>();
            var main = sparks.main;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.65f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.085f);
            main.startColor = new ParticleSystem.MinMaxGradient(Warm, new Color(1f, 0.61f, 0.2f));
            main.maxParticles = 18;
            var emission = sparks.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)5, (short)7, 6, 0.43f) });
            var shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.06f;
            var renderer = sparksObject.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            renderer.sortingLayerName = "Actors";
            renderer.sortingOrder = 2;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.3f;
            renderer.velocityScale = 0.05f;
            LevelKit.Set(gate, "cutGuide", mark.gameObject);
            LevelKit.Set(gate, "cutSparks", sparks);
        }

        private static void FloorLine(Transform parent, string name, Color color, float width, params Vector3[] points)
        {
            Line(parent, name, "Ground", 11, new Color(color.r, color.g, color.b, 0.63f), width, points);
        }

        private static void Plaque(Transform parent, string name, string text, Vector2 position,
            float width, float height, Color color)
        {
            var plate = new GameObject(name).transform;
            plate.SetParent(parent, false);
            plate.localPosition = position;
            Line(plate, "Rim", "Actors", 10, color, height,
                new Vector3(-width / 2f, 0f), new Vector3(width / 2f, 0f));
            Line(plate, "Plate", "Actors", 11, Metal, height - 0.065f,
                new Vector3(-width / 2f + 0.04f, 0f), new Vector3(width / 2f - 0.04f, 0f));

            var label = new GameObject("Label", typeof(TextMesh)).GetComponent<TextMesh>();
            label.transform.SetParent(plate, false);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = text;
            label.fontSize = 32;
            label.characterSize = height * 0.255f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = color;
            var renderer = label.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = label.font.material;
            renderer.sortingLayerName = "Actors";
            renderer.sortingOrder = 12;
        }

        private static LineRenderer Line(Transform parent, string name, string layer, int order,
            Color color, float width, params Vector3[] points)
        {
            var line = new GameObject(name, typeof(LineRenderer)).GetComponent<LineRenderer>();
            line.transform.SetParent(parent, false);
            line.useWorldSpace = false;
            line.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            line.sortingLayerName = layer;
            line.sortingOrder = order;
            line.startColor = line.endColor = color;
            line.startWidth = line.endWidth = width;
            line.positionCount = points.Length;
            if (points.Length > 0) line.SetPositions(points);
            return line;
        }
    }
}
