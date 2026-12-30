using UnityEngine;

namespace Titanium.Harbor
{
    public enum Surface { Concrete, Steel, Wood }

    public sealed class Footing : MonoBehaviour
    {
        public Surface Kind;

        public static bool Contact(Vector3 heel, out RaycastHit hit, out Surface kind)
        {
            kind = Surface.Concrete;
            if (!Physics.Raycast(heel + Vector3.up * .25f, Vector3.down, out hit, .61f,
                1, QueryTriggerInteraction.Ignore) || hit.normal.y < .64f) return false;
            if (hit.collider.TryGetComponent<Footing>(out var surface)) kind = surface.Kind;
            return true;
        }

        public static Surface Below(Vector3 point)
        {
            Contact(point, out _, out var surface);
            return surface;
        }
    }
}
