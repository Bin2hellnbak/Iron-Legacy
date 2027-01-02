using System;
using System.IO;
using UnityEngine;

namespace Titanium.Harbor
{
    // Swap skins on the same animated skeleton. Keep the player's camera,
    // contact points, animation phase and shadow mode through each change.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Armour
    {
        public static readonly (string Name, Color32 Paint)[] Palette = {
            ("Pearl", new(245,248,250,255)), ("Silver", new(162,177,196,255)),
            ("Carbon", new(52,60,73,255)), ("Ruby", new(202,36,46,255)),
            ("Gold", new(241,179,73,255)), ("Jade", new(27,165,139,255)),
            ("Cobalt", new(43,111,225,255)), ("Iris", new(144,87,212,255))
        };
        readonly SkinnedMeshRenderer skin;
        readonly Mesh street, plates;
        internal byte DisplayProfile=>MarkIIIDisplay.Id;
        internal Mesh Plates => plates;
        readonly Material metal;
        internal Material Finish => metal;
        readonly Material[] streetMaterials, suitMaterials;
        readonly Faceplate visor;
        readonly string preferences;
        public bool Equipped { get; private set; }
        public int Shell { get; private set; }
        public int Trim { get; private set; } = 1;

        public Armour(SkinnedMeshRenderer skin, Mesh plates, bool testing, Faceplate visor)
        {
            this.skin = skin;
            this.plates = plates;
            street = skin.sharedMesh;
            this.visor = visor;
            streetMaterials = skin.sharedMaterials;
            metal = new Material(Resources.Load<Shader>("Harbor/TitaniumFinish"));
            suitMaterials = new[] {metal, streetMaterials[0]};
            foreach (string map in new[] {"Plate","Alloy","Relief"})
                metal.SetTexture("_"+map, Resources.Load<Texture2D>("Harbor/"+map));
            metal.SetTexture("_Sky", Resources.Load<Texture2D>("Harbor/kloofendal_48d_partly_cloudy_puresky_1k"));
            if (!testing)
            {
                preferences = Path.Combine(Application.persistentDataPath,"armour.txt");
                Load();
            }
            Apply();
            if (!testing) CaptureQuay();
        }

        // One small static cubemap, rendered once across several frames. The
        // player is excluded so the reflection cannot contain a second suit.
        void CaptureQuay()
        {
            QualitySettings.realtimeReflectionProbes=true;
            skin.gameObject.layer=2;
            var go=new GameObject("Quay reflections");
            go.transform.position=HarborWalk.Spawn+Vector3.up*1.6f;
            var probe=go.AddComponent<ReflectionProbe>();
            probe.enabled=false;
            probe.mode=UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode=UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode=UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.cullingMask=1;
            probe.resolution=512;
            probe.size=Vector3.one;
            probe.farClipPlane=1250;
            probe.enabled=true;
            capture=probe;
            pending=-2;
        }

        ReflectionProbe capture;
        int pending=-1;
        public void FinishCapture()
        {
            if (pending==-2)
            {
                pending=capture.RenderProbe();
                return;
            }
            if (pending<0 || !capture || !capture.IsFinishedRendering(pending)) return;
            pending=-1;
            if (!capture.texture) return;
            metal.SetTexture("_Quay",capture.texture);
            metal.SetFloat("_Reflections",1);
        }

        public void Toggle()
        {
            Equipped = !Equipped;
            Dress(Equipped);
            visor.Reset();
        }

        public void Portrait(bool active)
        {
            Dress(active || Equipped);
            metal.SetFloat("_Portrait", active ? 1 : 0);
        }

        void Dress(bool plated)
        {
            var bounds = skin.localBounds;
            skin.sharedMesh = plated ? plates : street;
            // Index zero means gloves on the suit and jaw on street clothes.
            for(int i=0;i<skin.sharedMesh.blendShapeCount;i++) skin.SetBlendShapeWeight(i,0);
            skin.sharedMaterials = plated ? suitMaterials : streetMaterials;
            skin.localBounds = bounds;
        }

        public void Paint(int shell, int trim)
        {
            Shell = shell % Palette.Length;
            Trim = trim % Palette.Length;
            Apply();
            if (preferences == null) return;
            try
            {
                File.WriteAllText(preferences, Shell + "," + Trim);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("Couldn't save armour colours. They will last for this session.");
            }
        }

        void Apply()
        {
            metal.SetColor("_Shell", Palette[Shell].Paint);
            metal.SetColor("_Trim", Palette[Trim].Paint);
        }

        void Load()
        {
            try
            {
                if (!File.Exists(preferences) || new FileInfo(preferences).Length > 32) return;
                string[] pair = File.ReadAllText(preferences).Split(',');
                if (pair.Length == 2 && int.TryParse(pair[0],out int shell) && int.TryParse(pair[1],out int trim)
                    && (uint)shell < Palette.Length && (uint)trim < Palette.Length)
                {
                    Shell = shell;
                    Trim = trim;
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("Couldn't load armour colours. Using pearl and silver.");
            }
        }
    }
}
