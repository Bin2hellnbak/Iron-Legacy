using UnityEngine;

namespace Titanium.Harbor
{
    // Match the centres and radii of the machined lights in TitaniumFinish.
    // Both the skin and the exhaust use the same plane in joint space.
    static class FlightPorts
    {
        // Left boot, right boot, left palm, right palm.
        public static Transform Joint(Transform[] bones, int port) =>
            bones[(port<2 ? 11 : 8) + port%2*8];

        public static Vector3 Offset(bool boot, int side)
        {
            var centre = boot ? new Vector3(.010f*side,-.098f,.066f)
                : new Vector3(.034f*side,side<0 ? -.019f : -.033f,.005f);
            var normal = boot ? Vector3.down : FlightPose.PalmNormal(side);
            return centre - normal * .004f;
        }

        // Fit only the recessed pad. The original curved vertices, cuff weights
        // and finger blend otherwise pull the glowing disc away from its axis.
        public static void Fit(Vector3[] positions, Vector3[] normals, BoneWeight[] skin,
            Vector3[] delta, Vector3[] tilt)
        {
            for (int i=0; i<positions.Length; i++)
            {
                int joint = skin[i].boneIndex0;
                bool boot = joint==11 || joint==19;
                if (!boot && joint!=8 && joint!=16) continue;
                int s = joint>=13 ? 1 : -1;
                var bind = boot ? new Vector3(.178f*s,.098f,-.054f) : new Vector3(.241f*s,.924f,.06f);
                var axis = boot ? Vector3.down : FlightPose.PalmNormal(s);
                var relative = positions[i] - (bind + Offset(boot,s));
                float depth = Vector3.Dot(relative,axis);
                float radius = (relative - axis*depth).magnitude;
                float pad = boot ? .037f : .021f;
                if (radius>=pad+.012f || Mathf.Abs(depth)>=.027f) continue;
                float fit = Mathf.SmoothStep(1,0,Mathf.InverseLerp(pad,pad+.012f,radius)) *
                    Mathf.SmoothStep(1,0,Mathf.InverseLerp(.015f,.027f,Mathf.Abs(depth)));
                // Put the correction in the flight blend, preserving the
                // original bind coordinates and the silhouette on foot.
                delta[i] = Vector3.Lerp(delta[i],-axis*depth,fit);
                tilt[i] = Vector3.Lerp(tilt[i],axis-normals[i],fit);
                var weight = skin[i];
                weight.weight0 = Mathf.Lerp(weight.weight0,1,fit);
                weight.weight1 *= 1-fit;
                weight.weight2 *= 1-fit;
                weight.weight3 *= 1-fit;
                skin[i] = weight;
            }
        }
    }
}
