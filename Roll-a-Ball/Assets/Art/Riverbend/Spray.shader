Shader "Roll-a-Ball/Spray"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR;};
            V vert(float3 vertex:POSITION,float2 uv:TEXCOORD0,half4 color:COLOR)
            {
                V o;
                o.pos=TransformObjectToHClip(vertex);
                o.uv=uv*2-1;
                o.tint=color;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float r=length(i.uv);
                return half4(i.tint.rgb*(1.2+.8*saturate(i.uv.y)),i.tint.a*(1-smoothstep(.28,1,r)));
            }
            ENDHLSL
        }
    }
}
