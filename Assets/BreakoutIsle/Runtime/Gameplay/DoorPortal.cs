using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    /// <summary>
    /// A door the player walks through with the interact key: moves Rook to <see cref="destination"/> (the matching door
    /// on the other side, e.g. a shop front and its interior laid out elsewhere in the scene). The camera follows on its
    /// own: <see cref="PixelCameraFollow"/> picks the view area that contains the player.
    /// </summary>
    public sealed class DoorPortal : MonoBehaviour, IPlayerInteractable
    {
        [SerializeField] private string persistentId;
        [SerializeField] private string prompt = "Vào trong";
        [SerializeField] private Vector2 destination;

        public string StableId => persistentId;
        public string Prompt => prompt;
        public Vector2 Destination => destination;

        public bool CanInteract(PlayerInteractor player) => player != null && isActiveAndEnabled;

        public bool Interact(PlayerInteractor player)
        {
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.position = destination;
                body.linearVelocity = Vector2.zero;
            }
            player.transform.position = new Vector3(destination.x, destination.y, player.transform.position.z);
            Physics2D.SyncTransforms();
            return true;
        }
    }
}
