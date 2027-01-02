using UnityEngine;

namespace Titanium.Harbor
{
    // The starter stock belongs to the world. Both players can use or retrieve
    // either stack, but only the host can take it out of circulation.
    internal sealed partial class Workshop
    {
        const string StockKey="world.cargo.v1.";
        readonly Vector4[] drops=new Vector4[3];
        readonly Transform[] parcels=new Transform[3];
        readonly int[] slots=new int[20];
        bool inventoryOpen;
        int selected=-1,drag=-1;
        Vector2 origin;

        internal CrewState.SitePlan Snapshot => new() { State=state, Angle=Angle, Steel=drops[1], Circuits=drops[2] };
        internal void Receive(CrewState.SitePlan plan)
        {
            drops[1]=plan.Steel;
            drops[2]=plan.Circuits;
            RefreshDrops();
            if(!state.Equals(plan.State) || Angle!=plan.Angle) Apply(plan.State,false,plan.Angle);
        }

        void RestoreStock()
        {
            System.Array.Clear(slots,0,slots.Length);
            for(int i=1;i<=2;i++)
            {
                int slot=p.Testing?i-1:PlayerPrefs.GetInt(StockKey+"slot"+i,i-1);
                if(slot<0 || slot>=slots.Length || slots[slot]!=0) slot=System.Array.IndexOf(slots,0);
                slots[slot]=i;
                drops[i]=!p.Testing && PlayerPrefs.HasKey(StockKey+i)?
                    JsonUtility.FromJson<Vector4>(PlayerPrefs.GetString(StockKey+i)):Vector4.zero;
            }
            RefreshDrops();
        }
        void SaveSlots()
        {
            if(p.Testing) return;
            for(int i=1;i<=2;i++) PlayerPrefs.SetInt(StockKey+"slot"+i,System.Array.IndexOf(slots,i));
            PlayerPrefs.Save();
        }
        static string Item(int id)=>id==1?"Steel":"Circuits";
        static int Bundle(int id)=>id==1?12:4;
        internal int Count(int id)=>id>0 && Stage<=id && drops[id].w==0?Bundle(id):0;
        void SendTransfer(int action,Vector3 point)
        {
            if(p.Crew.Active) p.Crew.Construct(action,point);
            else Accept(action,point,p.transform.position);
        }

        // -1 / -2 drop, -3 / -4 recover. Check support and range on the host.
        bool Transfer(int action,Vector3 target,Vector3 actor)
        {
            if(action < -4 || action>=0) return false;
            int id=action>=-2?-action:-action-2;
            if(action>=-2)
            {
                if(Count(id)==0 || !(Vector3.Distance(actor,target)<2.6f) ||
                    !Physics.Raycast(target+Vector3.up*1.4f,Vector3.down,out var floor,2.6f,1,QueryTriggerInteraction.Ignore) ||
                    floor.point.y<HarborWalk.Sea || floor.normal.y<.76f ||
                    Physics.CheckSphere(floor.point+Vector3.up*.32f,.25f,1,QueryTriggerInteraction.Ignore) ||
                    Physics.Linecast(actor+Vector3.up,floor.point+Vector3.up*.28f,1,QueryTriggerInteraction.Ignore)) return false;
                Vector3 hit=floor.point;
                drops[id]=new Vector4(hit.x,hit.y,hit.z,1);
            }
            else
            {
                if(drops[id].w==0 || Vector3.Distance(actor,(Vector3)drops[id])>3.5f ||
                    Physics.Linecast(actor+Vector3.up,(Vector3)drops[id]+Vector3.up*.21f,1,QueryTriggerInteraction.Ignore)) return false;
                drops[id]=Vector4.zero;
            }
            if(!p.Testing)
            {
                PlayerPrefs.SetString(StockKey+id,JsonUtility.ToJson(drops[id]));
                PlayerPrefs.Save();
            }
            RefreshDrops();
            return true;
        }

        void RefreshDrops()
        {
            for(int i=1;i<=2;i++)
            {
                if(drops[i].w==0) { if(parcels[i]) parcels[i].gameObject.SetActive(false); continue; }
                if(!parcels[i])
                {
                    var y=new Yard();
                    var trim=y.Finish("253540","",.52f,.6f);
                    var panel=y.Finish(i==1?"A4B4BF":"177267","",.49f,.51f);
                    var tag=ServiceBay.Lit(y,"9EE5FF",new Color(.08f,.63f,.83f));
                    for(int n=0;n<3;n++) y.Box(panel,0,.049f+.093f*n,0,.68f,.087f,.39f);
                    for(int s=-1;s<=1;s+=2) y.Box(trim,s*.225f,.14f,0,.06f,.294f,.413f);
                    y.Box(tag,0,.192f,-.2f,.18f,.031f,.02f);
                    y.Flush();
                    parcels[i]=y.Root;
                    parcels[i].name=Item(i);
                }
                parcels[i].position=drops[i];
                parcels[i].gameObject.SetActive(true);
            }
        }
        void ReleaseStock()
        {
            foreach(var t in parcels) if(t) Object.Destroy(t.gameObject);
        }
        int NearestDrop()
        {
            int best=0;
            float distance=3.2f;
            for(int i=1;i<=2;i++)
            {
                if(drops[i].w==0) continue;
                float d=Vector3.Distance(p.transform.position,drops[i]);
                if(d<distance) { best=i; distance=d; }
            }
            return best;
        }

        // One physical centre for both normal and speed-blurred rendering.
        internal Vector3 SiteCentre=>(Vector3)state+ServiceBay.Turn*new Vector3(0,2.33f,.4f);
        TextMesh worldCaption;
        Material captionInk;
        bool defocused;
        int captionStage=-1;
        internal void Lens(float wind)
        {
            defocused=wind>.002f;
            if(worldCaption)worldCaption.gameObject.SetActive(false);
            if(!defocused || Stage==0 || Powered || placing)return;
            var camera=p.View;
            var anchor=SiteCentre;
            var v=camera.WorldToViewportPoint(anchor);
            if(v.z<.28f || v.z>18 || v.x<0 || v.x>1 || v.y<0 || v.y>1 ||
                Physics.Linecast(camera.transform.position,anchor,1,QueryTriggerInteraction.Ignore))return;
            if(!worldCaption)
            {
                worldCaption=new GameObject("Survey readout").AddComponent<TextMesh>();
                worldCaption.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                captionInk=new Material(Resources.Load<Shader>("Harbor/Letter"));
                captionInk.mainTexture=worldCaption.font.material.mainTexture;
                worldCaption.GetComponent<MeshRenderer>().sharedMaterial=captionInk;
                worldCaption.fontSize=60;
                worldCaption.anchor=TextAnchor.MiddleCenter;
                worldCaption.color=ArcMenu.Cyan;
            }
            if(captionStage!=Stage)
            {
                captionStage=Stage;
                worldCaption.text="GANTRY\n"+(Stage==1?"Steel   0 / 12   12 remaining":"Steel   12 / 12   0 remaining")+
                    "\nCircuits   0 / 4   4 remaining";
            }
            // Include the supply caption in the same colour pass as the gantry.
            // Keep the normal interaction prompt in the menu at walking speed.
            float unit=2*v.z*Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f)/720;
            worldCaption.transform.SetPositionAndRotation(anchor,camera.transform.rotation);
            worldCaption.characterSize=unit*3.2f;
            worldCaption.gameObject.SetActive(true);
        }

        void DrawSite(float w,float h,bool pad)
        {
            if(defocused)return;
            int item=NearestDrop();
            if(item==0 && (Stage==0 || Powered)) return;
            Vector3 anchor=item!=0?(Vector3)drops[item]+Vector3.up*.59f:
                SiteCentre;
            var v=p.View.WorldToViewportPoint(anchor);
            if(v.z<.28f || v.z>18 || v.x<0 || v.x>1 || v.y<0 || v.y>1 ||
                Physics.Linecast(p.View.transform.position,anchor,1,QueryTriggerInteraction.Ignore)) return;
            float x=w*v.x-163,y=h*(1-v.y)-(item==0?56.5f:21.5f);
            string action=pad?"X":GameKeys.Prompt("E");
            float height=item!=0?43:Near?143:113;
            Bar(new(x,y,326,height),new Color(.006f,.043f,.064f,.77f));
            Bar(new(x,y,326,2),ArcMenu.Cyan);
            if(item!=0)
            {
                Text(x+17,y+6,action+"    Pick up "+Bundle(item)+" "+Item(item),16,ArcMenu.Cyan);
                return;
            }
            Text(x+16,y+6,"GANTRY",18,ArcMenu.Cyan);
            for(int i=1;i<=2;i++)
            {
                int supplied=Stage>i?Bundle(i):0;
                float row=y+15+i*29;
                Text(x+16,row,Item(i),15,Color.white);
                Text(x+115,row,supplied+" / "+Bundle(i),15,ArcMenu.Cyan);
                Text(x+191,row,(Bundle(i)-supplied)+" remaining",14,Color.white);
            }
            if(Near) Text(x+16,y+107,Count(Stage)>0?action+"    Supply "+Item(Stage):"Recover dropped "+Item(Stage),15,Gold);
        }

        void Drop(int index)
        {
            if(index<0 || Count(slots[index])==0) return;
            int id=slots[index];
            SendTransfer(-id,p.transform.position+Quaternion.Euler(0,p.Yaw,0)*new Vector3(id==1?-.48f:.48f,0,1.48f));
            selected=drag=-1;
        }

        internal void Swap(int a,int b)
        {
            (slots[a],slots[b])=(slots[b],slots[a]);
            selected=b;
            SaveSlots();
        }

        void SortInventory()
        {
            System.Array.Clear(slots,0,slots.Length);
            int first=Count(2)>0?2:1;
            slots[0]=first;
            slots[1]=3-first;
            selected=drag=-1;
            SaveSlots();
        }
    }
}
