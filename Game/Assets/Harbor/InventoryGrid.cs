using UnityEngine;

namespace Titanium.Harbor
{
    internal sealed partial class Workshop
    {
        void ItemIcon(float x,float y,int id)
        {
            Color steel=new(.68f,.79f,.86f),shadow=new(.16f,.28f,.36f);
            if(id==1)
            {
                for(int n=0;n<3;n++)
                {
                    float a=x+5*n,b=y+22-10*n;
                    Bar(new(a,b,50,10),shadow);
                    Bar(new(a,b,49,6),steel);
                    Bar(new(a,b,49,2),Color.white);
                    Bar(new(a+39,b,7,10),new Color(.29f,.44f,.54f));
                }
                return;
            }
            Bar(new(x+5,y,51,34),new Color(.08f,.47f,.4f));
            Bar(new(x+7,y+2,47,30),new Color(.05f,.29f,.29f));
            for(int n=0;n<6;n++)
            {
                Bar(new(x+10+n*7,y+30,4,6),Gold);
                Bar(new(x+10,y+4+n*4,41,1),ArcMenu.Cyan);
            }
            Bar(new(x+19,y+4,22,20),shadow);
            Bar(new(x+21,y+6,18,16),new Color(.04f,.08f,.11f));
            Bar(new(x+23,y+8,3,3),Color.white);
        }

        void DrawInventory(float x,float y)
        {
            var evt=Event.current;
            Vector2 mouse=evt.mousePosition;
            Bar(new(x,y,660,506),new Color(.009f,.038f,.066f,.94f));
            Bar(new(x,y,660,2),ArcMenu.Cyan);
            Text(x+23,y+15,"Inventory",28,Color.white);
            if(ArcMenu.Button(new(x+397,y+17,108,34),"Sort",ArcMenu.Icon.Controls,false,14)) SortInventory();
            if(ArcMenu.Button(new(x+515,y+17,122,34),"Close",ArcMenu.Icon.Back,false,14))
            { Cancel();p.Pause(false);return; }
            int over=-1;
            for(int i=0;i<slots.Length;i++)
            {
                Rect box=new(x+23+(i%5)*124,y+74+(i/5)*88,116,80);
                int id=slots[i],count=Count(id);
                bool hover=box.Contains(mouse);
                if(hover) over=i;
                Bar(box,hover || i==selected?new Color(.084f,.297f,.388f):
                    count>0?new Color(.043f,.155f,.217f):new Color(.075f,.18f,.25f,.42f));
                Bar(new(box.x,box.y,box.width,2),i==selected?Gold:hover || count>0?ArcMenu.Cyan:new Color(.14f,.32f,.38f));
                if(count==0) continue;
                ItemIcon(box.x+27,box.y+11,id);
                Text(box.x+9,box.y+48,Item(id),14,Color.white);
                Text(box.x+86,box.y+48,count.ToString(),14,Gold);
            }
            if(over>=0 && evt.type==EventType.MouseDown && evt.button==0)
            {
                selected=drag=Count(slots[over])>0?over:-1;
                origin=mouse;
                evt.Use();
            }
            var drop=new Rect(x+478,y+441,158,41);
            if(drag>=0)
            {
                if((mouse-origin).sqrMagnitude>16) ItemIcon(mouse.x-30,mouse.y-15,slots[drag]);
                if(evt.rawType==EventType.MouseUp && evt.button==0)
                {
                    if(over>=0 && over!=drag) Swap(drag,over);
                    else if(drop.Contains(mouse)) Drop(drag);
                    drag=-1;
                    evt.Use();
                }
            }
            Text(x+23,y+435,p.Crew.Active?"Shared supplies":"Field supplies",15,ArcMenu.Cyan);
            Text(x+23,y+461,"Drag to move or swap. Drop a stack on the ground.",14,Color.white);
            bool ready=selected>=0 && Count(slots[selected])>0;
            if(ArcMenu.Button(drop,"Drop stack",ArcMenu.Icon.Location,false,14,enabled:ready)) Drop(selected);
            GUI.color=Color.white;
        }
    }
}
