Shader "Roll-a-Ball/Wet decals"
{
    Properties { _Noise("Breakup",2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-90" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Offset -1, -1
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct V { float4 clip:SV_POSITION; float3 world:TEXCOORD0; float2 uv:TEXCOORD1; };
            V Vert(float3 pos:POSITION,float2 uv:TEXCOORD0)
            {
                V o;
                o.world=TransformObjectToWorld(pos);
                o.clip=TransformWorldToHClip(o.world);
                o.uv=uv*2-1;
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float4 d=SAMPLE_TEXTURE2D(_Noise,sampler_Noise,i.world.xz*.49);
                float intensity=1-length(i.uv)+(d.b-.52)*1.17;
                float3 v=GetWorldSpaceNormalizeViewDir(i.world);
                float3 n=normalize(float3(d.r*.21-.105,1,d.g*.21-.105));
                float highlight=pow(saturate(dot(n,normalize(v+float3(.58,.67,.56)))),160);
                float3 sky=float3(.19,.38,.44)*pow(1-saturate(dot(v,n)),2);
                float3 col=float3(.035,.027,.017)+smoothstep(.38,.62,intensity)*(sky+highlight*.17);
                return half4(col,.61*smoothstep(.02,.31,intensity));
            }
            ENDHLSL
        }
    }
}
