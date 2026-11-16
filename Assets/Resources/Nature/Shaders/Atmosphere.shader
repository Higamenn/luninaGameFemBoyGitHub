Shader "Nature/Atmosphere"
{
    Properties { _FogColor("Mist",Color)=(.62,.72,.58,1) _Density("Density",Float)=.014 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _FogColor; float _Density;
            CBUFFER_END
            struct A { float4 p:POSITION; };
            struct V { float4 p:SV_POSITION; };
            V Vert(A v) { V o; o.p=TransformObjectToHClip(v.p.xyz); return o; }
            half4 Frag(V i):SV_Target
            {
                float2 uv=i.p.xy/_ScaledScreenParams.xy;
                float depth=LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
                float alpha=1-exp(-pow(depth*_Density,2));
                if(depth>_ProjectionParams.z*.98) alpha=0;
                return half4(_FogColor.rgb,alpha);
            }
            ENDHLSL
        }
    }
}
