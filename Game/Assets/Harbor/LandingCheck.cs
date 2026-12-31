using UnityEngine;

namespace Titanium.Harbor
{
    internal static class LandingCheck
    {
        internal static bool Drop(HarborWalk player, float height, int rate, bool suited)
        {
            var outfit=player.Rig.Outfit;
            if(suited!=outfit.Equipped) outfit.Toggle();
            player.Respawn();
            player.Body.enabled=false;
            player.transform.position=HarborWalk.Spawn+Vector3.up*height;
            player.Body.enabled=true;
            bool impact=false,dead=false,dive=false,braced=false;
            for(int i=0;i<rate*5;i++)
            {
                player.Simulate(Vector2.zero,false,false,1f/rate);
                impact |= player.Falls.Locked;
                dead |= player.Falls.Dead;
                dive |= player.Falls.Dive>.35f;
                braced |= !player.Body.isGrounded && player.Falls.Brace>.42f;
            }
            if(!player.Body.isGrounded || player.Falls.Locked) return false;
            if(height<=3) return !impact && !dive && !dead && player.Health.Value==100;
            if(!impact || !dive || suited!=braced) return false;
            if(suited) return !dead && player.Health.Value==100;
            if(height>=18) return dead && player.Health.Value==100;
            if(dead) return false;
            int remaining=player.Health.Value;
            outfit.Toggle();
            outfit.Toggle();
            return Mathf.Abs(remaining-(100-(height-4)*8))<=2 && player.Health.Value==remaining;
        }

        internal static bool Voice()
        {
            if(ImpactVoice.Choose(0,-1,50,0,0)!=-1 || ImpactVoice.Choose(6,-1,0,0,1)!=-1 ||
               ImpactVoice.Choose(6,-1,65,.97f,2)!=-1 || ImpactVoice.Choose(1,0,40,.1f,0)!=0)
                return false;
            for(int prev=0;prev<6;prev++)
            {
                int mask=0;
                for(int k=0;k<5;k++)
                {
                    int picked=ImpactVoice.Choose(6,prev,42,.25f,k);
                    if(picked<0 || picked>=6 || picked==prev) return false;
                    mask|=1<<picked;
                }
                if((mask|(1<<prev))!=63) return false;
            }
            return true;
        }
    }
}
