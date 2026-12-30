using UnityEngine;

namespace Titanium.Harbor
{
    public enum Surface { Concrete, Steel, Wood }

    public sealed class Footing : MonoBehaviour
    {
        public Surface Kind;

        public static Surface Below(Vector3 point)
        {
            if (Physics.Raycast(point+Vector3.up*.38f,Vector3.down,out var hit,1.1f,1,QueryTriggerInteraction.Ignore)
                && hit.collider.TryGetComponent<Footing>(out var surface)) return surface.Kind;
            return Surface.Concrete;
        }
    }
}
