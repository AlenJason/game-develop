using BreakoutIsle.Gameplay;
using UnityEngine;

namespace BreakoutIsle.Editor
{
    internal static class PrisonGateMounts
    {
        internal static void Apply(int level)
        {
            switch (level)
            {
                case 1:
                    var cellRail = GameObject.Find("Cell Door Rail and Lock").transform;
                    cellRail.localPosition = new Vector3(0f, .5f, 0f);
                    Fit("Locked Iron Cell Door", .0625f, -.5f, .9375f, 1.5f);
                    Fit("Prison Exit Gate", -1.3125f, -2f, 1.3125f, 2f);
                    Fit("Open Exit Shutter Frame", -1.3125f, -2f, 1.3125f, 2f, .875f);
                    break;
                case 2:
                    Fit("West Intake Rear Shutter", -1.375f, -2f, 1.375f, 2f);
                    Fit("Yard Gate - Key Required", -1.625f, -2.1875f, 1.625f, 1.875f);
                    break;
                case 3:
                    Fit("Rear Yard Gate - Service Lane", -1.625f, -2.1875f, 1.625f, 1.875f);
                    break;
            }
            FitColliders(level);
        }

        internal static void FitColliders(int level)
        {
            switch (level)
            {
                case 1:
                    FitCollider("Locked Iron Cell Door", 6.64f, 8.375f);
                    FitCollider("Prison Exit Gate", 11.625f, 14.6f);
                    break;
                case 2:
                    FitCollider("West Intake Rear Shutter", 4.625f, 8.375f);
                    FitCollider("Yard Gate - Key Required", 10.75f, 14.8f);
                    break;
                case 3:
                    FitCollider("Rear Yard Gate - Service Lane", -4.25f, -.2f);
                    break;
            }
        }

        private static void FitCollider(string name, float south, float north)
        {
            var box = GameObject.Find(name).GetComponent<BoxCollider2D>();
            box.size = new Vector2(.4375f, north - south);
            box.offset = new Vector2(0f, (south + north) * .5f - box.transform.position.y);
        }

        private static void Fit(string gateName, float foot, float south, float head, float north,
            float width = .4375f)
        {
            var gate = GameObject.Find(gateName).transform;
            AddSocket(gate, "South gate socket", south, foot, width);
            AddSocket(gate, "North gate socket", head, north, width);
            SortMountedGate(gate);
        }

        internal static void SortMountedGate(Transform gate)
        {
            var south = gate.Find("South gate socket");
            var north = gate.Find("North gate socket");
            // Use the same depth for the leaf and its mounts so both sit between the two wall faces.
            var depth = (south.position.y + north.position.y) * .5f;
            var order = YSortRenderer.SortingOrderForY(depth, 100);
            foreach (var renderer in gate.GetComponentsInChildren<SpriteRenderer>())
            {
                renderer.sortingLayerName = "Actors";
                renderer.sortingOrder = renderer.transform == north || renderer.transform == south ? order : order + 1;
            }
        }

        private static void AddSocket(Transform gate, string name, float bottom, float top, float width)
        {
            var socket = new GameObject(name, typeof(SpriteRenderer));
            socket.transform.SetParent(gate, false);
            socket.transform.localPosition = new Vector3(0f, (bottom + top) * .5f, 0f);
            var renderer = socket.GetComponent<SpriteRenderer>();
            renderer.sprite = LevelKit.SpriteAt(LevelKit.Root + "/Art/Environment/Prison/Walls/gate_mount_steel.png");
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = new Vector2(width, top - bottom);
        }
    }
}
