Shader "Nature/Forest Sky"
{
    Properties { _SunDirection("Sun direction",Vector)=(.3,.6,.7,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _SunDirection;
            struct A { float4 p:POSITION; };
            struct V { float4 p:SV_POSITION; float3 dir:TEXCOORD0; };
            V Vert(A v) { V o; o.p=TransformObjectToHClip(v.p.xyz); o.dir=v.p.xyz; return o; }
            half4 Frag(V i):SV_Target
            {
                float3 d=normalize(i.dir);
                float sun=saturate(dot(d,normalize(_SunDirection.xyz)));
                float3 sky=lerp(float3(.86,.83,.62),float3(.31,.58,.68),pow(saturate(d.y),.55));
                sky+=float3(1,.68,.3)*pow(sun,18)*.35+float3(2,1.5,.8)*pow(sun,1500);
                float cloud=sin(d.x*17+d.z*13)*sin(d.z*22-d.x*9);
                sky=lerp(sky,float3(.94,.91,.8),smoothstep(.25,.75,cloud)*saturate(d.y)*.3);
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
