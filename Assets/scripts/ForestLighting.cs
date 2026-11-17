using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class ForestLighting : MonoBehaviour
{
    Material sky,particleMaterial,mist;
    Transform mistPlane;
    VolumeProfile profile;
    ParticleSystem pollen;
    Transform cameraTarget;
    public void Initialize(Camera camera)
    {
        cameraTarget=camera.transform;
        camera.clearFlags=CameraClearFlags.Skybox;
        camera.allowHDR=true;
        var data=camera.GetUniversalAdditionalCameraData();
        data.renderPostProcessing=true; data.requiresDepthTexture=true;
        data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.66f,.76f,.69f);
        RenderSettings.ambientEquatorColor=new Color(.36f,.42f,.27f);
        RenderSettings.ambientGroundColor=new Color(.22f,.25f,.14f);
        RenderSettings.fog=false; RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogColor=new Color(.70f,.75f,.57f); RenderSettings.fogDensity=.012f;
        QualitySettings.shadowDistance=65;
        QualitySettings.vSyncCount=1; Application.targetFrameRate=60;
        var sun=RenderSettings.sun;
        if(sun==null) foreach(var light in FindObjectsByType<Light>(FindObjectsSortMode.None)) if(light.type==LightType.Directional) { sun=light; break; }
        if(sun==null) { sun=new GameObject("Sun").AddComponent<Light>(); sun.type=LightType.Directional; }
        sun.transform.rotation=Quaternion.Euler(48,-35,0);
        sun.color=new Color(1,.86f,.62f); sun.intensity=1.65f;
        sun.shadows=LightShadows.Soft; sun.shadowStrength=.85f; sun.shadowBias=.035f;
        RenderSettings.sun=sun;
        sky=new Material(Resources.Load<Shader>("Nature/Shaders/ForestSky"));
        sky.SetVector("_SunDirection",-sun.transform.forward);
        RenderSettings.skybox=sky;
        mist=new Material(Resources.Load<Shader>("Nature/Shaders/Atmosphere"));
        var fog=GameObject.CreatePrimitive(PrimitiveType.Quad);
        fog.name="AtmosphericMist";
        fog.GetComponent<Collider>().enabled=false; Destroy(fog.GetComponent<Collider>());
        fog.transform.SetParent(camera.transform,false);
        fog.GetComponent<Renderer>().sharedMaterial=mist;
        fog.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        mistPlane=fog.transform;
        var volume=gameObject.AddComponent<Volume>(); volume.isGlobal=true; volume.priority=100;
        profile=ScriptableObject.CreateInstance<VolumeProfile>(); volume.sharedProfile=profile;
        var bloom=profile.Add<Bloom>(true); bloom.intensity.Override(.28f); bloom.threshold.Override(1.15f); bloom.scatter.Override(.65f);
        var color=profile.Add<ColorAdjustments>(true); color.contrast.Override(9); color.saturation.Override(7); color.postExposure.Override(.15f);
        var balance=profile.Add<WhiteBalance>(true); balance.temperature.Override(7);
        var tone=profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
        var vignette=profile.Add<Vignette>(true); vignette.intensity.Override(.13f); vignette.smoothness.Override(.5f);
        particleMaterial=new Material(Resources.Load<Shader>("Nature/Shaders/Sweat"));
        pollen=new GameObject("SunlitPollen").AddComponent<ParticleSystem>();
        pollen.transform.SetParent(transform,false);
        var main=pollen.main; main.startLifetime=7; main.startSpeed=.08f; main.startSize=new ParticleSystem.MinMaxCurve(.018f,.045f);
        main.startColor=new Color(1,.91f,.58f,.5f); main.maxParticles=150; main.simulationSpace=ParticleSystemSimulationSpace.World;
        var shape=pollen.shape; shape.shapeType=ParticleSystemShapeType.Box; shape.scale=new Vector3(15,6,30);
        var emission=pollen.emission; emission.rateOverTime=15;
        pollen.GetComponent<ParticleSystemRenderer>().sharedMaterial=particleMaterial;
    }
    public void SetQuality(bool high)
    {
        QualitySettings.shadowDistance=high ? 65 : 24;
        var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if(pipeline!=null) pipeline.shadowDistance=high ? 65 : 24;
        QualitySettings.lodBias=high ? 1 : .55f;
        cameraTarget.GetComponent<Camera>().GetUniversalAdditionalCameraData().renderPostProcessing=high;
        if(pollen!=null) { var emission=pollen.emission; emission.rateOverTime=high ? 15 : 5; }
    }
    void Update()
    {
        if(pollen!=null) pollen.transform.position=cameraTarget.position+Vector3.forward*15+Vector3.up;
        if(mistPlane!=null)
        {
            var camera=cameraTarget.GetComponent<Camera>();
            float distance=camera.nearClipPlane+.02f;
            float height=2*distance*Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad);
            mistPlane.localPosition=Vector3.forward*distance;
            mistPlane.localScale=new Vector3(height*camera.aspect*1.01f,height*1.01f,1);
        }
    }
    void OnDestroy()
    {
        if(profile!=null) { foreach(var component in profile.components) Destroy(component); Destroy(profile); }
        if(sky!=null) Destroy(sky); if(particleMaterial!=null) Destroy(particleMaterial);
        if(mist!=null) Destroy(mist);
    }
}
