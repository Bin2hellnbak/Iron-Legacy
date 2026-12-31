using UnityEngine;

namespace Titanium.Harbor
{
    // Measure actual lost height from the apex, independently of the camera,
    // flight state or clothing. Catching a fall resets the accumulated drop.
    internal sealed class LandingHealth
    {
        internal const int Maximum=100;
        internal int Value { get; private set; } = Maximum;
        internal float Drop { get; private set; }
        float peak;
        bool descending;

        internal void Reset()
        {
            Value=Maximum;
            descending=false;
            Drop=0;
        }

        internal int Move(float before, float after, float vertical, bool grounded, bool suited)
        {
            if(vertical>=-1 || after>before+.002f)
            {
                descending=false;
                Drop=0;
                return 0;
            }
            if(!descending) peak=before;
            peak=Mathf.Max(peak,before);
            Drop=Mathf.Max(0,peak-after);
            descending=!grounded;
            if(!grounded || suited || Drop<=4 || vertical>-10) return 0;
            int loss=Mathf.Min(Value,Mathf.Max(1,Mathf.RoundToInt((Drop-4)*8)));
            Value-=loss;
            return loss;
        }
    }
}
