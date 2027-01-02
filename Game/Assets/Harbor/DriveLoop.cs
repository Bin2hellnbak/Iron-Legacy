using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Overlap steady sections of the source, including the last/first pair.
    // Sine/cosine windows have constant combined power. No encoder padding
    // is added to the final loop because we play it directly as PCM.
    internal static class DriveLoop
    {
        internal static AudioClip Make(string key,float start,float end,float hopSeconds,int count,int seed)
        {
            var original=Resources.Load<AudioClip>("Harbor/"+key);
            int rate=original.frequency, hop=RoundToInt(rate*hopSeconds);
            var source=new float[original.samples];
            if(original.channels!=1 || !original.GetData(source,0))
                throw new System.InvalidOperationException("Mono source unavailable for "+key);
            int first=CeilToInt(start*rate),last=Min(source.Length,FloorToInt(end*rate))-2*hop;
            var rng=new System.Random(seed);
            var output=new float[count*hop];
            var window=new float[hop*2];
            for(int n=0;n<window.Length;n++) window[n]=Sin(PI*n/window.Length);
            for(int j=0;j<count;j++)
            {
                int offset=rng.Next(first,last);
                for(int n=0;n<window.Length;n++)
                    output[(j*hop+n)%output.Length]+=source[offset+n]*window[n];
            }
            if(key=="VisorOpen")
            {
                // Keep the moving drive, leaving the hard end latch to the
                // actual gantry. Match the level of the old limb motors.
                float lastSample=output[^1];
                float peak=0;
                for(int n=0;n<output.Length;n++)
                {
                    float sample=output[n];
                    output[n]=.6f*sample+.4f*lastSample;
                    lastSample=sample;
                    peak=Max(peak,Abs(output[n]));
                }
                for(int n=0;n<output.Length;n++) output[n]*=.39f/Max(.02f,peak);
                // Slew-limit brief metallic clicks, including across the wrap.
                float carry=output[^1];
                for(int n=-256;n<output.Length;n++)
                {
                    int i=(n+output.Length)%output.Length;
                    carry=MoveTowards(carry,output[i],.074f);
                    if(n>=0) output[i]=carry;
                }
            }
            var clip=AudioClip.Create(key+" sustained",output.Length,1,rate,false);
            clip.SetData(output,0);
            return clip;
        }
    }
}
