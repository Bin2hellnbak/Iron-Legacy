using UnityEngine;

namespace Titanium.Harbor
{
    // Only the original trim plate rides this hidden pivot. The brow stays on the head.
    public sealed class Faceplate
    {
        readonly Transform[] bones;
        readonly Transform lid;
        readonly Vector3 pivot;
        float travel;
        public bool Open { get; private set; }
        public bool Moving => travel != (Open ? 1 : 0);
        public Transform Head => bones[4];

        public Faceplate(Transform[] bones)
        {
            this.bones = bones;
            lid = bones[21];
            pivot = lid.localPosition;
            Pose();
        }

        public bool Toggle()
        {
            if (Moving) return false;
            Open = !Open;
            return true;
        }

        public void Reset()
        {
            Open = false;
            travel = 0;
            Pose();
        }

        public void Advance(float dt)
        {
            if (!Moving) return;
            travel = Mathf.MoveTowards(travel, Open ? 1 : 0, dt / .79f);
            Pose();
        }

        void Pose()
        {
            float unlock = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.055f,.27f,travel));
            float lift = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.19f,.945f,travel));
            float settle = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.87f,1,travel));
            // Break the seal along the face normal, clear the brow, then seat on the crown.
            lid.localRotation = Quaternion.Euler(-88*lift + 1.6f*settle,0,0);
            lid.localPosition = pivot + lid.localRotation*Vector3.forward*(.038f*unlock)
                + new Vector3(0,.01f*lift-.023f*settle,-.021f*lift);

        }
    }
}
