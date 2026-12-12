Shader "Roll-a-Ball/Canopy"
{
    Properties
    {
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Canopy("Canopy", 2D) = "white" {}
        _Clearing("Clearing center XZ, radius, dampness", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Canopy);
            SAMPLER(sampler_Canopy);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _Clearing;
            CBUFFER_END
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half fog : TEXCOORD2;
            };
            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL)
            {
                Varyings o;
                o.world = TransformObjectToWorld(position);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.world.xz * 0.064;
                uv += 0.006 * sin(uv.yx * 11 + _Time.y * float2(0.73, 1.1));
                float2 mirrored = abs(frac(uv * 0.5) * 2 - 1);
                half leaf = SAMPLE_TEXTURE2D(_Canopy, sampler_Canopy, mirrored).r;
                half3 normal = normalize(i.normal);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 sky = SampleSH(normal) * half3(0.82, 0.95, 1.1);
                half3 direct = sun.color * saturate(dot(normal, sun.direction)) * sun.shadowAttenuation;
                half3 color = _BaseColor.rgb * (sky + direct * lerp(0.21, 0.86, leaf));
                if (_Clearing.z > 0)
                {
                    float2 ground = i.world.xz;
                    half moss = SAMPLE_TEXTURE2D(_Canopy, sampler_Canopy, frac(ground * .29)).r;
                    half grain = SAMPLE_TEXTURE2D(_Canopy, sampler_Canopy, frac(ground * 1.61)).r;
                    half damp = smoothstep(.38, .72, moss * .78 + grain * .22);
                    color *= lerp(half3(1.13,1.09,1.02), half3(.66,.83,.76), damp * _Clearing.w);
                    float opening = 1 - smoothstep(1, _Clearing.z, distance(ground, _Clearing.xy));
                    color += opening * _BaseColor.rgb * half3(1.6,1.25,.61) * (.7 + leaf);
                }
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
