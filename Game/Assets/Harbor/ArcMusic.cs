using UnityEngine;

namespace Titanium.Harbor
{
    // Owned by the local scene only. Keep one loop through title submenus.
    internal sealed class ArcMusic : MonoBehaviour
    {
        AudioSource source;
        float target;
        const float Level=.31f;
        public bool Ready => source && source.clip && source.loop && source.spatialBlend==0;
        public bool Requested => target>0;

        public void SetTitle(bool visible)
        {
            if (!source)
            {
                source=gameObject.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.volume=0;
                source.spatialBlend=0;
                source.loop=true;
                source.clip=Resources.Load<AudioClip>("Harbor/ArcDrive");
            }
            target=visible ? Level : 0;
            if (visible && !source.isPlaying && source.clip) source.Play();
        }

        void Update()
        {
            if (!source) return;
            source.volume=Mathf.MoveTowards(source.volume,target*GameMix.Music,Time.unscaledDeltaTime*(target>0?1.35f:.7f));
            if (target==0 && source.volume==0 && source.isPlaying) source.Stop();
        }
    }
}
