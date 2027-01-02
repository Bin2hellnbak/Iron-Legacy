using UnityEngine;

namespace Titanium.Harbor
{
    internal sealed partial class Workshop
    {
        GUIStyle label;
        Texture2D thumbnail;
        void BeginThumbnail()
        {
            if(!thumbnail && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                thumbnail=PlanIcon.Create(station);
        }
        internal void Release()
        {
            if(thumbnail) Object.Destroy(thumbnail);
            if(worldCaption)Object.Destroy(worldCaption.gameObject);
            if(captionInk)Object.Destroy(captionInk);
            projection.Release();
            ReleaseStock();
        }
        static readonly Color Gold=new Color32(255,193,102,255);
        static void Bar(Rect r,Color c)
        {
            GUI.color=c;
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        void Text(float x,float y,string text,int size,Color c)
        {
            label??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft,fontStyle=FontStyle.Bold};
            label.fontSize=size;
            label.normal.textColor=c;
            GUI.Label(new Rect(x,y,565,size+15),text,label);
        }

        string Progress=>Stage switch
        {
            0=>"Ready to place", 1=>"Awaiting steel", 2=>"Awaiting circuits", _=>"Operational"
        };

        internal void Summary(float x,float y)
        {
            Bar(new(x,y,497,270),new Color(.012f,.059f,.091f,.91f));
            Bar(new(x,y,497,2),ArcMenu.Cyan);
            Text(x+23,y+19,"FIELD GUIDE",16,ArcMenu.Cyan);
            Text(x+23,y+65,GameKeys.Prompt("I     Inventory"),22,Color.white);
            Text(x+23,y+111,GameKeys.Prompt("B    Blueprints"),22,Color.white);
            Text(x+23,y+157,GameKeys.Prompt("E    Interact or pick up"),22,Color.white);
            Text(x+23,y+212,"Use the gantry pad to fit a suit",16,ArcMenu.Cyan);
        }

        internal void Draw(float w,float h)
        {
            bool pad=p.UsingPad;
            float x=54, y=(h-475)*.5f;
            if(inventoryOpen) { DrawInventory(x,y); return; }
            if(Browsing)
            {
                Bar(new(x,y,642,475),new Color(.01f,.044f,.071f,.92f));
                Bar(new(x,y,642,2),ArcMenu.Cyan);
                Text(x+24,y+14,"Blueprints",29,Color.white);
                if(ArcMenu.Button(new(x+501,y+17,118,34),"Close",ArcMenu.Icon.Back,false,13))
                { Cancel(); p.Pause(false);return; }
                for(int k=0;k<2;k++)
                {
                    var tab=new Rect(x+24+k*165,y+73,157,34);
                    if(ArcMenu.Button(tab,k==0?"All":"Equipment",k==0?ArcMenu.Icon.Controls:
                        ArcMenu.Icon.Settings,category==k,14)) category=k;
                }
                Text(x+502,y+75,"01    /    01",14,ArcMenu.Cyan);
                for(int k=0;k<6;k++)
                {
                    var card=new Rect(x+24+(k%3)*200,y+126+(k/3)*142,192,134);
                    Bar(card,k==0?new Color(.066f,.194f,.25f,.93f):new Color(.10f,.22f,.29f,.28f));
                    Bar(new(card.x,card.y,192,2),k==0?ArcMenu.Cyan:new Color(.22f,.51f,.6f,.32f));
                    if(k!=0) continue;
                    if(thumbnail) GUI.DrawTexture(new Rect(card.x+3,card.y+3,186,100),thumbnail,ScaleMode.ScaleToFit);
                    Text(card.x+15,card.y+100,"Gantry",16,Color.white);
                    if(card.Contains(Event.current.mousePosition))
                        Bar(new(card.x,card.y+131,192,3),Gold);
                    if(GUI.Button(card,GUIContent.none,GUIStyle.none)) SelectPlan();
                }
                Text(x+24,y+423,Stage==0?"12 steel    /    4 circuits    /    9 × 9 m":Progress,16,Gold);
                Text(x+427,y+423,pad?"A    Select":"Enter    Select",15,ArcMenu.Cyan);
                return;
            }
            float centre=w*.5f;

            if(placing)
            {
                Bar(new(centre-373,h-168,746,76),new Color(.012f,.048f,.081f,.91f));
                Bar(new(centre-373,h-168,746,2),ArcMenu.Cyan);
                Text(centre-349,h-162,pad?"LS   Move     RS   Look     LB / RB   Rotate     Triggers   Range":
                    GameKeys.Prompt("WASD  Move     Mouse  Look     Q / E  Rotate     Scroll  Range"),16,Color.white);
                Text(centre-349,h-130,pad?"Hold L3   Inspect     A   Place     B   Cancel":
                    "Hold right click   Inspect     Click   Place     Esc   Cancel",15,ArcMenu.Cyan);
                Text(centre+290,h-130,Mathf.RoundToInt(angle)+"°",15,Gold);
            }
            if(placing)
            {
                Text(centre-354,h-207,valid?"Gantry     /     Ready to place":"Clear, level ground needed",17,valid?ArcMenu.Cyan:Gold);
                return;
            }
            DrawSite(w,h,pad);
        }
    }
}
