Shader "Drywake/Spindrift"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varying { float4 p:SV_POSITION; float4 c:COLOR; float2 uv:TEXCOORD0; };
            Varying Vert(float3 p:POSITION, float4 c:COLOR, float2 uv:TEXCOORD0)
            {
                Varying o;
                o.p = TransformObjectToHClip(p);
                o.c = c;
                o.uv = uv;
                return o;
            }
            half4 Frag(Varying i):SV_Target
            {
                float2 v = i.uv*2.-1.;
                float a = saturate(1.-dot(v,v));
                return half4(i.c.rgb,a*a*i.c.a);
            }
            ENDHLSL
        }
    }
}
