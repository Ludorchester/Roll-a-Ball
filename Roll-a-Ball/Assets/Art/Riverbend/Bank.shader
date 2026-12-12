Shader "Roll-a-Ball/Riverbank"
{
    Properties
    {
        _Noise ("Stone and soil",2D)="white"{}
        _Canopy ("Sunlight",2D)="white"{}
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            TEXTURE2D(_Canopy); SAMPLER(sampler_Canopy);
            struct V { float4 clip:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float4 mask:COLOR; };
            V Vert(float3 pos:POSITION,float3 normal:NORMAL,float4 mask:COLOR)
            {
                V o;
                o.p=TransformObjectToWorld(pos);
                o.clip=TransformWorldToHClip(o.p);
                o.n=TransformObjectToWorldNormal(normal);
                o.mask=mask;
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float2 uv=i.p.xz;
                float steep = 1 - smoothstep(.25,.76,abs(normalize(i.n).y));
                uv += i.p.y * steep * float2(.71,.65);
                float4 grain=SAMPLE_TEXTURE2D(_Noise,sampler_Noise,uv*1.65);
                float4 loam=SAMPLE_TEXTURE2D(_Noise,sampler_Noise,uv*.19);
                float leaf=SAMPLE_TEXTURE2D(_Canopy,sampler_Canopy,abs(frac(uv*.034+.001*sin(_Time.y+uv.yx))*2-1)).r;
                float3 n=normalize(i.n+float3(grain.r-.5,0,grain.g-.5)*.31);
                float wet=saturate(i.mask.b+.9-smoothstep(.1,.97,i.p.y+.42*loam.a));
                float3 earth=lerp(float3(.225,.12,.07),float3(.62,.43,.22),loam.b);
                float3 grass=lerp(float3(.041,.132,.055),float3(.38,.57,.091),loam.a);
                float3 stone=lerp(float3(.16,.122,.097),float3(.66,.625,.52),grain.a);
                float3 tint=lerp(stone,earth,i.mask.r);
                tint=lerp(tint,grass,smoothstep(.19,.78,i.mask.g+.35*(grain.a-.5)));
                tint*= (.62+.67*grain.b)*lerp(1,.54,wet);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.p));
                float3 view=GetWorldSpaceNormalizeViewDir(i.p);
                half3 light=SampleSH(n)*.84+sun.color*saturate(dot(n,sun.direction))*sun.shadowAttenuation*lerp(.41,1,leaf);
                float sheen=pow(saturate(dot(n,normalize(view+float3(.58,.69,.56)))),48);
                return half4(tint*light + wet*sheen*.15,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
