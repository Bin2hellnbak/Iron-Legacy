using UnityEngine;

namespace Titanium.Harbor
{
    sealed class MarkIIIDisplay
    {
        internal const byte Id=3;
        internal const string Projector="Harbor/VisorGlass";
        internal const string Name="MARK III OS";
        GUIStyle type;
        int last=-1;
        string percent;
        internal string Boot(float time)=>time<.54f?"OPTICS    /    LINK":time<.76f?"ARMOUR    /    SYNC":"SYSTEMS    ONLINE";

        internal void Draw(float height,float alpha,float slide,float charge)
        {
            if(alpha<.01f)return;
            var old=GUI.color;
            float x=Mathf.Round(49+slide), y=Mathf.Round(height*.5f)-90;
            Color ice=new(.58f,.9f,1),dark=new(.01f,.058f,.094f,.83f);
            int level=Mathf.CeilToInt(100*charge);
            if(last!=level){last=level;percent=level+"%";}
            type??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,
                fontSize=12,fontStyle=FontStyle.Bold,padding=new RectOffset(),wordWrap=false};
            void Box(float u,float v,float w,float h,Color tint)
            {
                tint.a*=alpha;
                GUI.color=tint;
                GUI.DrawTexture(new Rect(x+u,y+v,w,h),Texture2D.whiteTexture);
            }
            Box(-5,0,10,4,ice);
            Box(-10,4,20,137,ice);
            Box(-9,5,18,135,dark);
            Color tint=charge<.12f?new(1,.37f,.12f):new(.19f,.8f,1);
            float fill=131*Mathf.Clamp01(charge);
            if(fill>0)
            {
                Box(-7,138-fill,14,fill,tint);
                Box(-7,138-fill,2,fill,ice);
                for(int i=1;i<10;i++)Box(-7,138-Mathf.Round(i*13.1f),14,1,dark);
            }
            GUI.color=new Color(1,1,1,alpha);
            type.normal.textColor=Color.black;
            GUI.Label(new Rect(x-25,y+145,50,18),percent,type);
            type.normal.textColor=ice;
            GUI.Label(new Rect(x-25,y+144,50,18),percent,type);
            GUI.color=old;
        }
    }
}
