Shader "Nature/Sun Shaft"
{
    Properties { _BaseColor("Sunlight",Color)=(1,.8,.42,.12) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            CBUFFER_END
            struct A { float4 p:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; float4 screen:TEXCOORD1; float3 world:TEXCOORD2; };
            V Vert(A v) { V o; o.world=TransformObjectToWorld(v.p.xyz); o.p=TransformWorldToHClip(o.world); o.screen=ComputeScreenPos(o.p); o.uv=v.uv; return o; }
            half4 Frag(V i):SV_Target
            {
                float side=pow(saturate(1-abs(i.uv.x*2-1)),2.5);
                float ends=smoothstep(0,.15,i.uv.y)*(1-smoothstep(.75,1,i.uv.y));
                float sceneZ=LinearEyeDepth(SampleSceneDepth(i.screen.xy/i.screen.w),_ZBufferParams);
                float ownZ=-TransformWorldToView(i.world).z;
                float soft=saturate((sceneZ-ownZ)*.7);
                float grain=.85+.15*sin(i.world.x*2+i.world.z*1.4+_Time.y*.25);
                float fade=saturate(1-distance(_WorldSpaceCameraPos,i.world)/95);
                return half4(_BaseColor.rgb,_BaseColor.a*side*ends*soft*grain*fade);
            }
            ENDHLSL
        }
    }
}
