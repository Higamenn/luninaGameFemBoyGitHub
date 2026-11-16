using UnityEngine;

// A short, stylized sweat burst. No persistent stains or decals.
public class DeathSplash : MonoBehaviour
{
    Material material;
    public static void Emit(Vector3 position)
    {
        var go=new GameObject("SweatSplash");
        go.transform.position=position+Vector3.up;
        go.AddComponent<DeathSplash>().Play();
    }
    void Play()
    {
        material=new Material(Resources.Load<Shader>("Nature/Shaders/Sweat"));
        var particles=gameObject.AddComponent<ParticleSystem>();
        particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=particles.main;
        main.loop=false; main.duration=.12f; main.startLifetime=new ParticleSystem.MinMaxCurve(.55f,1.15f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(2.4f,5.2f);
        main.startSize=new ParticleSystem.MinMaxCurve(.065f,.14f);
        main.startColor=new Color(.96f,.99f,1,1);
        main.gravityModifier=1.15f; main.simulationSpace=ParticleSystemSimulationSpace.World;
        var shape=particles.shape; shape.shapeType=ParticleSystemShapeType.Sphere; shape.radius=.32f;
        var emission=particles.emission; emission.rateOverTime=0;
        emission.SetBursts(new[]{new ParticleSystem.Burst(0,85)});
        var fade=particles.colorOverLifetime; fade.enabled=true;
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.9f,.65f),new GradientAlphaKey(0,1)});
        fade.color=gradient;
        var renderer=particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=material; renderer.renderMode=ParticleSystemRenderMode.Stretch;
        renderer.lengthScale=.35f; renderer.velocityScale=.025f;
        particles.Play();
        Destroy(gameObject,1.6f);
    }
    void OnDestroy() { if(material!=null) Destroy(material); }
}
