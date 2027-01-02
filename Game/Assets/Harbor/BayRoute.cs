using UnityEngine;
using System.Collections.Generic;

namespace Titanium.Harbor
{
    // Only a short, unobstructed alignment onto a powered pad. No world
    // navigation or assumptions about the orientation of the old warehouse.
    static class BayRoute
    {
        public static bool Find(Vector3 position,List<Vector3> stops)
        {
            stops.Clear();
            var delta=ServiceBay.Pad-position;
            if(!ServiceBay.Built || delta.sqrMagnitude>=3.35f*3.35f || Mathf.Abs(delta.y)>.45f) return false;
            if(delta.sqrMagnitude>.0001f && Physics.CapsuleCast(position+Vector3.up*.68f,position+Vector3.up*1.49f,
                .42f,delta.normalized,delta.magnitude,1,QueryTriggerInteraction.Ignore)) return false;
            stops.Add(ServiceBay.Pad);
            return true;
        }
    }
}
