using UnityEngine;

public class RunnerAudio : MonoBehaviour
{
    AudioSource effects,ambience;
    AudioClip click,pickup,jump,death,wind;
    public void Initialize()
    {
        effects=gameObject.AddComponent<AudioSource>(); effects.playOnAwake=false;
        ambience=gameObject.AddComponent<AudioSource>(); ambience.playOnAwake=false; ambience.loop=true;
        click=Tone("Click",620,.055f,1);
        pickup=Tone("Crystal",980,.12f,1.4f);
        jump=Tone("Jump",230,.15f,1.7f);
        death=Tone("End",190,.4f,.3f);
        const int rate=22050,length=rate*12;
        var samples=new float[length]; var rng=new System.Random(17); float low=0;
        for(int i=0;i<length;i++)
        {
            low=Mathf.Lerp(low,(float)rng.NextDouble()*2-1,.014f);
            samples[i]=low*.28f*(.75f+.25f*Mathf.Sin(i/(float)rate*.8f));
        }
        for(int i=0;i<rate/10;i++) samples[length-rate/10+i]=Mathf.Lerp(samples[length-rate/10+i],samples[i],i/(rate/10f));
        wind=AudioClip.Create("Forest air",length,1,rate,false); wind.SetData(samples,0);
        ambience.clip=wind; ambience.Play(); Apply();
    }
    static AudioClip Tone(string name,float frequency,float duration,float end)
    {
        const int rate=22050;
        var samples=new float[(int)(rate*duration)]; float phase=0;
        for(int i=0;i<samples.Length;i++)
        {
            float t=i/(float)samples.Length;
            phase+=2*Mathf.PI*Mathf.Lerp(frequency,frequency*end,t)/rate;
            samples[i]=(Mathf.Sin(phase)+.25f*Mathf.Sin(phase*2))*.13f*Mathf.Sin(Mathf.PI*t)*Mathf.Exp(-t*2);
        }
        var clip=AudioClip.Create(name,samples.Length,1,rate,false); clip.SetData(samples,0); return clip;
    }
    public void Apply()
    {
        if(effects!=null) effects.volume=RunnerProfile.Sfx;
        if(ambience!=null) ambience.volume=RunnerProfile.Ambience;
    }
    public void Click() { if(effects!=null) effects.PlayOneShot(click); }
    public void Pickup() { if(effects!=null) effects.PlayOneShot(pickup); }
    public void Jump() { if(effects!=null) effects.PlayOneShot(jump); }
    public void End() { if(effects!=null) effects.PlayOneShot(death); }
    void OnDestroy() { foreach(var clip in new[]{click,pickup,jump,death,wind}) if(clip!=null) Destroy(clip); }
}
