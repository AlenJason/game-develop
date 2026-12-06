using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    [RequireComponent(typeof(Camera))]
    public sealed class PixelCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(1)] private int pixelsPerUnit = 32;
        [SerializeField] private float verticalResolution = 360f;
        [Tooltip("World rect the view must stay inside (no void past the map edge). Zero size = follow freely.")]
        [SerializeField] private Rect bounds;
        [Tooltip("Separate areas (e.g. an interior laid out away from the map). While the target stands inside one, the view stays inside that one instead of the bounds.")]
        [SerializeField] private Rect[] rooms = new Rect[0];

        private Camera _camera;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = verticalResolution / (2f * pixelsPerUnit);
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            var halfHeight = _camera.orthographicSize;
            var position = SnapToPixelGrid(ClampToBounds(target.position, AreaFor(target.position, bounds, rooms), halfHeight * _camera.aspect, halfHeight), pixelsPerUnit);
            position.z = transform.position.z;
            transform.position = position;
        }

        /// <summary>The room containing <paramref name="position"/>, else the main bounds.</summary>
        public static Rect AreaFor(Vector3 position, Rect bounds, Rect[] rooms)
        {
            if (rooms != null)
                foreach (var room in rooms)
                    if (room.Contains(position)) return room;
            return bounds;
        }

        /// <summary>Keeps a view of half-size (halfWidth, halfHeight) inside <paramref name="area"/>; centres it when the area is smaller.</summary>
        public static Vector3 ClampToBounds(Vector3 position, Rect area, float halfWidth, float halfHeight)
        {
            if (area.width <= 0f || area.height <= 0f)
                return position;
            position.x = area.width <= 2f * halfWidth ? area.center.x : Mathf.Clamp(position.x, area.xMin + halfWidth, area.xMax - halfWidth);
            position.y = area.height <= 2f * halfHeight ? area.center.y : Mathf.Clamp(position.y, area.yMin + halfHeight, area.yMax - halfHeight);
            return position;
        }

        public static Vector3 SnapToPixelGrid(Vector3 position, int pixelsPerUnit)
        {
            var unit = 1f / Mathf.Max(1, pixelsPerUnit);
            position.x = Mathf.Round(position.x / unit) * unit;
            position.y = Mathf.Round(position.y / unit) * unit;
            return position;
        }
    }
}
