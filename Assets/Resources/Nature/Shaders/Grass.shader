Shader "Nature/Wind Grass"
{
    Properties { _BaseColor("Grass",Color)=(.26,.43,.12,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            CBUFFER_END
            struct A { float4 p:POSITION; float3 n:NORMAL; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct V { float4 p:SV_POSITION; half3 color:TEXCOORD0; half fog:TEXCOORD1; };
            V Vert(A v)
            {
                V o; float3 w=TransformObjectToWorld(v.p.xyz);
                float wind=sin(w.x*.8+w.z*.45+_Time.y*1.7)+.4*sin(w.z*1.6-_Time.y*2.3);
                w.xz+=float2(.17,.1)*wind*v.uv.y*v.uv.y;
                o.p=TransformWorldToHClip(w);
                Light sun=GetMainLight();
                o.color=_BaseColor.rgb*v.color.rgb*(SampleSH(half3(0,1,0))+sun.color*.65)*lerp(.6,1.2,v.uv.y);
                o.fog=ComputeFogFactor(o.p.z); return o;
            }
            half4 Frag(V i):SV_Target { return half4(MixFog(i.color,i.fog),1); }
            ENDHLSL
        }
    }
}
