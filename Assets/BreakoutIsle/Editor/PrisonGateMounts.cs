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
        }

        private static void Fit(string gateName, float foot, float south, float head, float north,
            float width = .4375f)
        {
            var gate = GameObject.Find(gateName).transform;
            AddSocket(gate, "South gate socket", south, foot, width);
            AddSocket(gate, "North gate socket", head, north, width);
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
            renderer.sortingLayerName = "Props";
            renderer.sortingOrder = -495;
        }
    }
}
