using Unity.Netcode;
using UnityEngine;

namespace Titanium.Harbor
{
    // Absolute frames tolerate dropped packets and let a late joiner start
    // midway through a flight or fitting without replaying old inputs.
    internal struct PilotFrame : INetworkSerializable
    {
        internal uint Number;
        internal int WearRevision,Stamp;
        internal Vector3 Position, Motion;
        internal float Heading, Bank, Day, Bay, Air, Dive, Brace;
        internal byte Shell, Trim;
        internal float Vertical, Phase;
        internal byte Foot, Strike, Visor;
        internal LandingFrame Fall;
        byte flags;
        internal bool Paused => (flags&64)!=0;
        internal bool Equipped => (flags&1)!=0;
        internal bool Open => (flags&2)!=0;
        internal bool Ground => (flags&4)!=0;
        internal bool Flying => (flags&8)!=0;
        internal bool Landing => (flags&16)!=0;
        internal bool Swimming => (flags&128)!=0;
        internal bool Boost => (flags&32)!=0;

        internal PilotFrame(HarborWalk p,uint number)
        {
            Number=number;
            WearRevision=p.Falls.Wear.Revision;
            Stamp=p.Falls.Wear.Next(number);
            Position=p.transform.position;
            Motion=p.Paused?Vector3.zero:p.Rig.Motion;
            Vertical=p.Rig.Vertical;
            Phase=p.Rig.Cycle;
            Foot=p.FootSignal;
            Strike=p.Falls.StrikeId;
            Visor=(byte)Mathf.RoundToInt(p.Rig.Visor.Travel*255);
            Fall=p.Falls.Locked?new LandingFrame(p):default;
            Heading=Mathf.Repeat(p.Heading,360);
            Bank=p.Bank;
            Day=p.Clock.Seconds;
            Bay=p.Gantry.Elapsed;
            Air=p.Delivery.Elapsed;
            Dive=p.Falls.Dive;
            Brace=p.Falls.Brace;
            var suit=p.Rig.Outfit;
            Shell=(byte)suit.Shell;
            Trim=(byte)suit.Trim;
            flags=(byte)((suit.Equipped?1:0)|(p.Rig.Visor.Open?2:0)|(p.Body.isGrounded?4:0)|
                (p.Flying?8:0)|(p.Falls.Locked?16:0)|(p.Rig.Surge.Driving?32:0)|(p.Paused?64:0)|(p.Swimming?128:0));
        }

        internal bool Valid => Position.sqrMagnitude<1e10f && Motion.sqrMagnitude<1e8f &&
            Mathf.Abs(Vertical)<200 && Phase>=0 && Phase<=1 && (!Landing || Fall.Valid) &&
            Heading>=0 && Heading<=360 && Mathf.Abs(Bank)<90 && Day>=0 && Day<=HarborClock.Period &&
            Bay>=-1 && Bay<=Mk3Gantry.Duration && Air>=-1 && Air<120 && (Air<0 || Bay<0) &&
            Dive>=0 && Dive<=1 && Brace>=0 && Brace<=1 && Shell<Armour.Palette.Length && Trim<Armour.Palette.Length;

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T:IReaderWriter
        {
            s.SerializeValue(ref Number);
            s.SerializeValue(ref WearRevision);
            s.SerializeValue(ref Stamp);
            s.SerializeValue(ref Position);
            s.SerializeValue(ref Motion);
            s.SerializeValue(ref Heading);
            s.SerializeValue(ref Bank);
            s.SerializeValue(ref Day);
            s.SerializeValue(ref Bay);
            s.SerializeValue(ref Air);
            s.SerializeValue(ref Dive);
            s.SerializeValue(ref Brace);
            s.SerializeValue(ref Shell);
            s.SerializeValue(ref Trim);
            s.SerializeValue(ref flags);
            s.SerializeValue(ref Vertical);
            s.SerializeValue(ref Phase);
            s.SerializeValue(ref Foot);
            s.SerializeValue(ref Strike);
            s.SerializeValue(ref Visor);
            if(Landing) Fall.NetworkSerialize(s);
            else if(s.IsReader) Fall=default;
        }
    }
}
