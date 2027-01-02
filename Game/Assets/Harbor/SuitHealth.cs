using System;
using UnityEngine;

namespace Titanium.Harbor
{
    // Damage sources name the plate they struck. Paired parts use wearer left/right.
    internal enum Plate
    {
        Helmet, Faceplate, Chest, Core,
        LeftShoulder, RightShoulder, LeftArm, RightArm, LeftForearm, RightForearm,
        LeftHand, RightHand, LeftThigh, RightThigh, LeftShin, RightShin, LeftBoot, RightBoot
    }

    internal sealed class SuitHealth
    {
        readonly int[] integrity = new int[Enum.GetValues(typeof(Plate)).Length];
        internal int this[Plate part] => integrity[(int)part];

        internal SuitHealth() => Reset();
        internal void Reset() => Array.Fill(integrity,100);

        internal bool Damaged=>Array.Exists(integrity,v=>v<100);
        internal int[] Copy()=>(int[])integrity.Clone();
        internal void Restore(int[] saved)
        {
            for(int i=0;i<integrity.Length;i++)integrity[i]=Mathf.Clamp(saved[i],0,100);
        }

        // Only for the remote display. The owning pilot keeps the actual values.
        internal void ReadIndicators(ulong levels)
        {
            for(int i=0;i<integrity.Length;i++)
                integrity[i]=(int)((levels>>(i*2))&3) switch { 1=>68,2=>23,_=>100 };
        }

        internal void Hit(Plate part,int damage)
        {
            if(damage<=0) return;
            int i=(int)part;
            integrity[i]=Mathf.Max(0,integrity[i]-damage);
        }

        internal void Land(float speed)
        {
            // The boots take the first load. Only the larger shocks reach the thighs.
            int load=Mathf.RoundToInt(Mathf.Max(0,speed-10)*1.1f);
            int shin=Mathf.RoundToInt(load*.58f);
            int thigh=Mathf.RoundToInt(Mathf.Max(0,load-6)*.35f);
            Hit(Plate.LeftBoot,load);
            Hit(Plate.RightBoot,load);
            Hit(Plate.LeftShin,shin);
            Hit(Plate.RightShin,shin);
            Hit(Plate.LeftThigh,thigh);
            Hit(Plate.RightThigh,thigh);
        }
    }
}
