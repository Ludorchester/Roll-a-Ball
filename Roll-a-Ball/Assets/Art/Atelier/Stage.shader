Shader "Roll-a-Ball/DisplayStage"
{
    Properties {
        _Hue("Hue",Color)=(.01,.39,.31,1)
        _Woods("Forest",2D)="white"{}
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
        Pass {
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Woods);
            SAMPLER(sampler_Woods);
            CBUFFER_START(UnityPerMaterial)
                float4 _Hue;
            CBUFFER_END
            struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            V vert(float3 vertex:POSITION,float2 uv:TEXCOORD0) {V o;o.pos=TransformObjectToHClip(vertex);o.uv=uv;return o;}
            float hash(float2 p){ return frac(sin(dot(p,float2(21.33,97.51)))*4326.145); }
            half4 frag(V i):SV_Target{
                float2 p=i.uv*2-1;
                float3 woods=0;
                [unroll] for(int j=0;j<9;j++){
                    float2 v=float2(cos(j*2.4),sin(j*2.4))*.005*sqrt(j);
                    woods+=SAMPLE_TEXTURE2D(_Woods,sampler_Woods,i.uv+v).rgb/9;
                }
                float3 c=float3(.014,.035,.019)+woods*float3(.31,.34,.17)+_Hue.rgb*(.045+.45*exp(-2.45*dot(p,p)));
                c*=1-.5*saturate(dot(p,p)*.62);
                float2 tiles=p*float2(15,11);
                float2 id=floor(tiles);
                float2 d=frac(tiles)-.5;
                float h=hash(id);
                c+=smoothstep(.76,1,h)*(.62+.38*sin(h*34+_Time.y*2))*exp(-dot(d,d)*108)*float3(.95,.88,.46);
                float2 q=(p+float2(0,.49))*float2(1,5);
                float f=length(q);
                c+=_Hue.rgb*(.14*exp(-f*f*3)+.35*exp(-180*abs(f-.68))+.09*exp(-160*abs(f-.75)));
                c+=float3(.97,.66,.31)*exp(-220*abs(f-.72))*smoothstep(.6,1,cos(atan2(q.y,q.x)*20+_Time.y*.4));
                c*=1-.65*exp(-10*dot(q,q));
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
