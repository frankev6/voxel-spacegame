Shader "Drywake/Sirocco"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varying { float4 p:SV_POSITION; float3 ray:TEXCOORD0; };
            Varying Vert(float3 p:POSITION)
            {
                Varying o;
                o.p = TransformObjectToHClip(p);
                o.ray = p;
                return o;
            }
            half4 Frag(Varying i):SV_Target
            {
                float3 dir = normalize(i.ray);
                float s = saturate(dot(dir, normalize(float3(.81,.72,-.32))));
                float altitude = saturate(dir.y*1.4);
                float3 color = lerp(float3(.88,.558,.325),float3(.071,.168,.256),pow(altitude,.64));
                color += float3(1.,.75,.42)*(.22*pow(s,6.)+.56*pow(s,100.)+3.*smoothstep(.99945,.99956,s));
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
