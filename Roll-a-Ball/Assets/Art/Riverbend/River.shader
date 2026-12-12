Shader "Roll-a-Ball/Riverbend"
{
    Properties
    {
        _Current ("Ripple slopes and turbulence", 2D) = "gray" {}
        _Reflection ("Reflected bank", 2D) = "black" {}
        _MirrorReady ("Reflection active", Float) = 0
        _Impact ("Entry XZ and time", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-80" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            TEXTURE2D(_Current); SAMPLER(sampler_Current);
            TEXTURE2D(_Reflection); SAMPLER(sampler_Reflection);
            CBUFFER_START(UnityPerMaterial)
                float4 _Impact;
                float _MirrorReady;
            CBUFFER_END
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 flow : TEXCOORD1;
            };
            Varyings Vert(float3 position : POSITION, float3 flow : TEXCOORD0)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(position);
                float t = _Time.y;
                world.y += sin(world.x * 2.7 + world.z * 1.9 + t * 3.7) * .013
                         + sin(world.x * 4.3 - world.z * 3.3 + t * 5.1) * .009;
                o.clip = TransformWorldToHClip(world);
                o.world = world;
                o.flow = flow;
                return o;
            }
            half4 Ripple(float2 uv) { return SAMPLE_TEXTURE2D(_Current, sampler_Current, uv); }
            float Depth(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams); }
            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 uv = GetNormalizedScreenSpaceUV(i.clip);
                float eye = -TransformWorldToView(i.world).z;
                float depth = max(0,Depth(uv)-eye);
                float2 p = i.world.xz;
                float2 flow = i.flow.xy;
                float rough = i.flow.z;
                // Two overlapping phases advect the same surface without stretching it indefinitely.
                float cycle = t * .31;
                float2 offset = flow * 2.15;
                float2 u = p * float2(.19,.235);
                float4 a = Ripple(u + offset * frac(cycle) + .36);
                float4 b = Ripple(u + offset * frac(cycle+.5));
                float4 wave = lerp(b,a,1-abs(frac(cycle)*2-1));
                float4 fine = Ripple(float2(p.x*.47-p.y*.16,p.y*.58+p.x*.14)+float2(.39,.12)*t + wave.rg * .083);
                float2 slope = (wave.rg-.5)*.46 + (fine.rg-.5)*.22;
                slope *= .75 + rough*1.25;
                float2 delta = p-_Impact.xy;
                float age = t-_Impact.z;
                float dist = length(delta);
                float pulse = _Impact.w * saturate(1-age*.63) * exp(-3*abs(dist-age*2.65));
                slope += delta / max(.01,dist) * sin(dist*23-age*51) * pulse*.54;
                float3 n = normalize(float3(slope.x,1,slope.y));
                float3 v = GetWorldSpaceNormalizeViewDir(i.world);
                float2 bend = mul((float3x3)UNITY_MATRIX_V,float3(slope.x,0,slope.y)).xy;
                float2 refractUV = uv + bend*.095*saturate(depth*1.7);
                float refracted = Depth(refractUV)-eye;
                if (refracted<0) { refractUV=uv; refracted=depth; }
                float3 bed = SampleSceneColor(refractUV);
                float3 transmittance = exp(-max(0,refracted)*float3(1.23,.51,.39));
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                float shade = lerp(.51,1,sun.shadowAttenuation);
                float3 scatter = lerp(float3(.035,.39,.34),float3(.006,.127,.158),saturate(refracted*.35)) * shade;
                float caustic = pow(saturate(1-abs(wave.b+fine.b-1)*3.2),6);
                float3 below = bed * transmittance * (1+.65*caustic*shade) + scatter*(1-transmittance);
                float3 reflected = SAMPLE_TEXTURE2D(_Reflection,sampler_Reflection,clamp(uv+bend*.19,.002,.998)).rgb;
                float3 sky = float3(.41,.68,.83);
                reflected = lerp(sky,reflected,_MirrorReady);
                float fresnel = .036 + .82*pow(1-saturate(dot(v,n)),4);
                float3 color = lerp(below,reflected,saturate(fresnel+.115));
                float spec = saturate(dot(n,normalize(v+sun.direction)));
                float gleam = saturate(dot(n,normalize(v+normalize(float3(.59,.68,.52)))));
                color += sun.color * shade * (pow(spec,340)*2.5 + pow(gleam,590)*1.38 + pow(gleam,63)*.073);
                float rim = 1-smoothstep(.015,.38+wave.b*.25,depth);
                float lace = smoothstep(.52,.81,wave.a*.64+fine.b*.36);
                float foam = saturate(rim*(.34+lace*1.85) + rough*rough*lace*1.45 + pulse*.86);
                return half4(lerp(color,float3(.81,.97,.94)*shade,foam),1);
            }
            ENDHLSL
        }
    }
}
