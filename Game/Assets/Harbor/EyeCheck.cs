using UnityEngine;

namespace Titanium.Harbor
{
    internal static class EyeCheck
    {
        public static bool Visible(SkinnedMeshRenderer skin, bool visible)
        {
            var eyes = skin.GetComponentInChildren<CharacterEyes>();
            if (!eyes || eyes.transform.parent != skin.bones[4]) return false;
            var surface = eyes.GetComponent<MeshFilter>().sharedMesh;
            var renderer = eyes.GetComponent<MeshRenderer>();
            return renderer && renderer.enabled == visible && surface && surface.vertexCount > 1000 &&
                renderer.sharedMaterial && (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null ||
                renderer.sharedMaterial.shader.isSupported && renderer.sharedMaterial.HasProperty("_Gaze"));
        }

        public static bool Timing(int rate)
        {
            var motion = new EyeMotion(381);
            float dt = 1f / rate;
            int count = 0;
            float start = -1, previous = -10, minGap = 10, maxGap = 0;
            float left = 0, right = 0;
            bool contact = false;
            for (int step=0; step<rate*90; step++)
            {
                motion.Step(dt,0);
                float now = step*dt;
                Vector2 gaze = motion.Gaze;
                if (!(motion.Lid>=0 && motion.Lid<=1 && Mathf.Abs(gaze.x)<=18 && Mathf.Abs(gaze.y)<7))
                    return false;
                left = Mathf.Min(left,gaze.x);
                right = Mathf.Max(right,gaze.x);
                if (motion.Lid>0 && start<0)
                {
                    if (count>0)
                    {
                        minGap = Mathf.Min(minGap,now-previous);
                        maxGap = Mathf.Max(maxGap,now-previous);
                    }
                    previous = start = now;
                    contact = false;
                }
                contact |= motion.Lid>.98f;
                if (motion.Lid==0 && start>=0)
                {
                    float duration = now-start;
                    if (!contact || duration<.20f-dt || duration>.31f+dt) return false;
                    count++;
                    start = -1;
                }
            }
            for (int i=0;i<rate/3;i++) motion.Step(dt,500);
            if (motion.Gaze.x<.5f) return false;
            Debug.Log($"Eye check {rate} Hz, {count} blinks, interval {minGap:F2} to {maxGap:F2} seconds");
            return count>=12 && count<=36 && minGap>.3f && maxGap<7 &&
                maxGap-minGap>1 && left<-6 && right>6;
        }
    }
}
