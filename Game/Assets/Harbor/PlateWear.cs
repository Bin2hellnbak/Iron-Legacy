using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Titanium.Harbor
{
    // Persist stamps in the mesh atlas. A pose, paint change or wardrobe swap
    // never changes the contact point's UV. Keep every mark until service.
    sealed class PlateWear
    {
        [Serializable]
        sealed class Record
        {
            public int[] integrity;
            public List<int> stamps=new();
        }
        const int Width=1024;
        const string Slot="world.mk3.wear.1";
        readonly Material finish;
        readonly SuitHealth health;
        readonly bool persist;
        Record record=new();
        Texture2D mask;
        Color32[] paint;
        Vector2[] coords;
        BoneWeight[] weights;
        int[] triangles;
        Mesh pose;
        readonly List<Vector3> posed=new();
        bool dirty;
        float lastChange;
        int revision;
        internal int Count=>record.stamps.Count;
        internal bool NeedsService=>Count>0 || health.Damaged;

        internal PlateWear(WalkerRig rig,SuitHealth suit,bool save)
        {
            health=suit;
            finish=rig.Outfit.Finish;
            persist=save;
            if(!persist || !PlayerPrefs.HasKey(Slot)) return;
            var saved=JsonUtility.FromJson<Record>(PlayerPrefs.GetString(Slot));
            if(saved?.integrity?.Length!=18 || saved.stamps==null) return;
            record=saved;
            health.Restore(saved.integrity);
            foreach(int mark in saved.stamps) Print(mark);
            Upload();
        }

        internal void Changed()
        {
            dirty=true;
            lastChange=Time.unscaledTime;
        }

        internal void Save(bool force=false)
        {
            if(!persist || !dirty || (!force && Time.unscaledTime-lastChange<.8f)) return;
            record.integrity=health.Copy();
            PlayerPrefs.SetString(Slot,JsonUtility.ToJson(record));
            PlayerPrefs.Save();
            dirty=false;
        }

        internal void Repair()
        {
            health.Reset();
            record.stamps.Clear();
            if(mask)
            {
                Array.Clear(paint,0,paint.Length);
                Upload();
            }
            revision++;
            Changed();
            Save(true);
        }

        void Cache(Mesh mesh)
        {
            if(coords!=null)return;
            coords=mesh.uv;
            weights=mesh.boneWeights;
            triangles=mesh.GetTriangles(0);
            pose=new Mesh();
        }

        // The caller supplies the actual hit triangle and barycentric weights
        // on the armour submesh, even when the pilot is in mid-animation.
        internal bool Impact(Mesh mesh,int triangle,Vector3 barycentric,Plate plate,int damage)
        {
            Cache(mesh);
            if(triangle<0 || triangle>=triangles.Length/3 || damage<=0 ||
                barycentric.x<0 || barycentric.y<0 || barycentric.z<0 ||
                !(Mathf.Abs(barycentric.x+barycentric.y+barycentric.z-1)<.001f)) return false;
            int k=triangle*3;
            var uv=coords[triangles[k]]*barycentric.x+coords[triangles[k+1]]*barycentric.y+
                coords[triangles[k+2]]*barycentric.z;
            if(uv.x<-.5f)return false;
            Mark(uv,true,plate,damage);
            return true;
        }

        internal Plate Scrape(WalkerRig rig,Vector3 point,Vector3 normal,int damage)
        {
            Cache(rig.Outfit.Plates);
            rig.Skin.BakeMesh(pose);
            pose.GetVertices(posed);
            var frame=rig.Skin.transform;
            Vector3 local=frame.InverseTransformPoint(point);
            Vector3 axis=frame.InverseTransformDirection(normal);
            float best=float.PositiveInfinity;
            int index=-1;
            for(int k=0;k<triangles.Length;k+=3)
            {
                int i=triangles[k];
                if(coords[i].x<-.5f)continue;
                Vector3 delta=posed[i]-local;
                float d=Vector3.Dot(axis,delta)+.19f*delta.sqrMagnitude;
                if(d>=best)continue;
                best=d;
                index=i;
            }
            if(index<0)return Plate.Chest;
            int bone=weights[index].boneIndex0;
            int offset=bone>=13?1:0;
            var part=bone switch
            {
                4=>Plate.Helmet,21=>Plate.Faceplate,
                5 or 13=>Plate.LeftShoulder+offset,6 or 14=>Plate.LeftArm+offset,
                7 or 15=>Plate.LeftForearm+offset,8 or 16=>Plate.LeftHand+offset,
                9 or 17=>Plate.LeftThigh+offset,10 or 18=>Plate.LeftShin+offset,
                11 or 12 or 19 or 20=>Plate.LeftBoot+offset,_=>Plate.Chest
            };
            Mark(coords[index],false,part,damage);
            return part;
        }

        void Mark(Vector2 uv,bool dent,Plate plate,int damage)
        {
            health.Hit(plate,damage);
            int x=Mathf.FloorToInt(Mathf.Repeat(uv.x,1)*Width);
            int y=Mathf.FloorToInt(Mathf.Repeat(uv.y,1)*Width);
            int code=x|(y<<10)|(dent?1<<20:0)|((Count&127)<<21);
            record.stamps.Add(code);
            Print(code);
            Upload();
            Changed();
        }

        void Print(int code)
        {
            if(!mask)
            {
                mask=new Texture2D(Width,Width,TextureFormat.RGBA32,true,true){name="MK3 finish damage"};
                paint=new Color32[Width*Width];
                finish.SetTexture("_Scars",mask);
            }
            int cx=code&1023,cy=(code>>10)&1023;
            float a=(code>>21)*.61f+.29f;
            float c=Mathf.Cos(a),s=Mathf.Sin(a);
            bool dent=(code&(1<<20))!=0;
            for(int j=-16;j<=16;j++)
            for(int i=-16;i<=16;i++)
            {
                float u=i*c+j*s,v=j*c-i*s;
                float r=Mathf.Sqrt(i*i+j*j);
                float cut=dent?Mathf.Clamp01(4.5f-r):
                    Mathf.Clamp01(1.45f-Mathf.Abs(v+.33f*Mathf.Sin(.6f*u)))*Mathf.Clamp01(1.3f-Mathf.Abs(u)*.093f);
                float edge=dent?Mathf.Clamp01(1.4f-Mathf.Abs(r-4.66f)):
                    Mathf.Clamp01(1.2f-Mathf.Abs(v-1.5f))*Mathf.Clamp01(1.2f-Mathf.Abs(u)*.086f);
                int k=((cx+i)&1023)+Width*((cy+j)&1023);
                paint[k].r=(byte)Mathf.Max(paint[k].r,255*cut);
                paint[k].g=(byte)Mathf.Max(paint[k].g,255*edge);
            }
        }

        void Upload()
        {
            if(!mask)return;
            mask.SetPixels32(paint);
            mask.Apply();
        }

        // Cycle absolute marks through the existing pose stream. Lost frames
        // self-heal and a new observer sees wear without replaying impacts.
        internal int Next(uint sequence)=>Count==0?-1:record.stamps[(int)(sequence%Count)];
        internal int Revision=>revision;
        readonly HashSet<int> seen=new();
        internal void Follow(int generation,int mark)
        {
            if(generation!=revision)
            {
                Repair();
                revision=generation;
                seen.Clear();
            }
            if(mark<0 || mark>=1<<28 || !seen.Add(mark))return;
            Print(mark);
            Upload();
        }

        internal void Release()
        {
            Save(true);
            if(mask) Object.Destroy(mask);
            if(pose) Object.Destroy(pose);
        }
    }
}
