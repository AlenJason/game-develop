using UnityEngine;
using UnityEngine.Rendering;

namespace BreakoutIsle.Gameplay
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SecurityCameraCone : MonoBehaviour
    {
        private const int RayCount = 36;
        [SerializeField] private SecurityCamera securityCamera;
        [SerializeField] private LayerMask obstacleMask;
        private readonly Vector3[] _vertices = new Vector3[RayCount + 2];
        private readonly RaycastHit2D[] _nearestHit = new RaycastHit2D[1];
        private ContactFilter2D _obstacleFilter;
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private Material _material;

        public void Configure(SecurityCamera camera, LayerMask obstacles)
        {
            securityCamera = camera;
            obstacleMask = obstacles;
        }

        private void Awake()
        {
            if (securityCamera == null) securityCamera = GetComponentInParent<SecurityCamera>();
            _mesh = new Mesh { name = "Wall-clipped security camera view" };
            _mesh.MarkDynamic();
            var triangles = new int[RayCount * 3];
            for (var i = 0; i < RayCount; i++)
            {
                var index = i * 3;
                triangles[index] = 0;
                triangles[index + 1] = i + 1;
                triangles[index + 2] = i + 2;
            }
            _mesh.vertices = _vertices;
            _mesh.triangles = triangles;
            _obstacleFilter.SetLayerMask(obstacleMask);
            _obstacleFilter.useTriggers = false;
            GetComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = GetComponent<MeshRenderer>();
            _renderer.enabled = false;
            _renderer.sortingLayerName = "Actors";
            _renderer.sortingOrder = -75;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                _material = new Material(shader)
                {
                    name = "Security camera view tint",
                    color = new Color(0.9f, 0.62f, 0.16f, 0.18f)
                };
                _renderer.sharedMaterial = _material;
            }
        }

        private void LateUpdate()
        {
            if (securityCamera == null || !securityCamera.IsPowered)
            {
                if (_renderer != null) _renderer.enabled = false;
                return;
            }
            RebuildCone();
            _renderer.enabled = true;
        }

        private void RebuildCone()
        {
            var localForward = securityCamera.LocalForward;
            var range = securityCamera.DetectionRange;
            var angle = securityCamera.FieldOfViewDegrees;
            var origin = securityCamera.SightOrigin;
            var localOffset = (Vector2)transform.InverseTransformPoint(origin);
            var startAngle = Mathf.Atan2(localForward.y, localForward.x) * Mathf.Rad2Deg - angle * 0.5f;
            for (var i = 0; i <= RayCount; i++)
            {
                var degrees = startAngle + angle * i / RayCount;
                var radians = degrees * Mathf.Deg2Rad;
                var localDirection = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
                var worldDirection = (Vector2)transform.TransformDirection(localDirection);
                var hit = Physics2D.Raycast(origin, worldDirection, _obstacleFilter, _nearestHit, range);
                _vertices[i + 1] = localOffset + localDirection * (hit > 0 ? _nearestHit[0].distance : range);
            }
            _mesh.vertices = _vertices;
            _mesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
        }
    }
}
