Shader "Roll-a-Ball/Forest Wisps"
{
    Properties
    {
        _Glow ("Intensity", Range(0,6)) = 2
    }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Glow;
            CBUFFER_END
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                nointerpolation float2 kind : TEXCOORD1;
                half4 color : COLOR;
            };
            Varyings Vert(float3 pos : POSITION, float2 uv : TEXCOORD0, float2 kind : TEXCOORD1, half4 color : COLOR)
            {
                Varyings o;
                float time = _Time.y + kind.y;
                if (kind.x == 1)
                {
                    pos += float3(sin(time*.83),sin(time*1.45),cos(time*.57)) * float3(.44,.32,.54);
                    color.a *= .59 + .41*sin(time*2.1);
                }
                if (kind.x == 2)
                    pos.x += 1.4*sin(time*.29);
                float3 world = TransformObjectToWorld(pos);
                o.pos = TransformWorldToHClip(world);
                o.uv = uv * 2 - 1;
                o.kind = kind;
                o.color = color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv;
                float r = length(p);
                float time = _Time.y + i.kind.y;
                half a;
                if (i.kind.x == 1) // Fireflies
                    a = exp(-r*r*7) + 2*exp(-r*r*120);
                else if (i.kind.x == 2) // Drifting ribbons of ground fog
                {
                    float w = p.y + .19*sin(p.x*5 + time*.6) + .08*sin(p.x*11 - time*.72);
                    a = saturate(1-r*r) * exp(-w*w*6) * (.65 + .27*sin(p.x*9 + w*4 + time*.53));
                }
                else if (i.kind.x == 3) // Leaves
                {
                    float edge = (1-abs(p.y)*abs(p.y))*.49 - abs(p.x + p.y*.13);
                    a = smoothstep(0,.08,edge) * (.45 + .45*step(0,p.x));
                }
                else if (i.kind.x == 4) // Direction chevron
                {
                    float d = abs(p.y + .7*abs(p.x) - .35);
                    a = (1-smoothstep(.10,.15,d)) * (1-smoothstep(.76,.9,abs(p.x))) * (.75+.25*sin(time*4));
                }
                else if (i.kind.x == 5) // Light through the canopy
                    a = pow(saturate(1-abs(p.x)),2) * saturate(1-p.y*p.y) * (.67+.26*sin(time*.7+p.x*17));
                else
                {
                    float theta = atan2(p.y,p.x + .00001);
                    float ticks = step(.42,cos(theta*12+time));
                    a = exp(-60*abs(r-.87)) + ticks*exp(-42*abs(r-.71)) + .11*saturate(1-r*r);
                }
                return half4(i.color.rgb * _Glow, a * i.color.a);
            }
            ENDHLSL
        }
    }
}
