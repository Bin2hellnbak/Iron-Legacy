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
        readonly Material tailoring, metal;
        readonly string preferences;
        public bool Equipped { get; private set; }
        public int Shell { get; private set; }
        public int Trim { get; private set; } = 1;

        public Armour(SkinnedMeshRenderer skin, Mesh plates, bool testing)
        {
            this.skin = skin;
            this.plates = plates;
            street = skin.sharedMesh;
            tailoring = skin.sharedMaterial;
            metal = new Material(Resources.Load<Shader>("Harbor/TitaniumFinish"));
            foreach (string map in new[] {"Plate","Alloy","Relief"})
                metal.SetTexture("_"+map, Resources.Load<Texture2D>("Harbor/"+map));
            metal.SetTexture("_Sky", Resources.Load<Texture2D>("Harbor/kloofendal_48d_partly_cloudy_puresky_1k"));
            if (!testing)
            {
                preferences = Path.Combine(Application.persistentDataPath,"armour.txt");
                Load();
            }
            Apply();
        }

        public void Toggle()
        {
            Equipped = !Equipped;
            var bounds = skin.localBounds;
            skin.sharedMesh = Equipped ? plates : street;
            skin.sharedMaterial = Equipped ? metal : tailoring;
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
