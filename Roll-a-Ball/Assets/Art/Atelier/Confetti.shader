Shader "Roll-a-Ball/Confetti"
{
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+40" "RenderType"="Transparent" }
        Pass {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 pos:SV_POSITION; float2 p:TEXCOORD0; nointerpolation float k:TEXCOORD1; float4 c:COLOR; };
            V vert(float3 pos:POSITION,float3 uv:TEXCOORD0,float4 color:COLOR){
                V o; o.pos=TransformObjectToHClip(pos);o.p=uv.xy;o.k=uv.z;o.c=color;return o;
            }
            half4 frag(V i):SV_Target{
                float2 p=i.p;
                float d=length(p), a=1;
                if(i.k==1){a=exp(-4*d*d); i.c.rgb+=1.8*exp(-30*d*d);}
                if(i.k==2){a=1-smoothstep(.87,1,length(float2(p.x,p.y+.29*exp(-16*p.x*p.x))));i.c.rgb*=.85+.22*p.y;}
                if(i.k==3){a=1-smoothstep(.87,1,abs(p.x)+p.y*p.y); i.c.rgb*=.85+.25*sign(p.x);}
                if(i.k==4){a=1-smoothstep(.02,.07,abs(d-.91));}
                if(i.k==5){a=1-smoothstep(.86,1,length(float2(abs(p.x)-.53,p.y)*float2(2,1.2)));i.c.rgb*=1.1-p.y*.45;}
                if(i.k==6){a=saturate(1-d)*.56+1-smoothstep(.0,.17,abs(p.x)*abs(p.y)*8+d*.14);i.c.rgb+=.35;}
                if(i.k==7){a=1-smoothstep(.86,1,d);i.c.rgb+=exp(-20*dot(p+.28,p+.28));}
                if(i.k==8){
                    float2 q=float2(abs(p.x),p.y);
                    float upper=length((q-float2(.49,.31))*float2(2.12,1.85));
                    float lower=length((q-float2(.37,-.37))*float2(2.87,2.4));
                    float wing=min(upper,lower);
                    float body=length(q*float2(10,1.8));
                    a=1-smoothstep(.91,1,min(wing,body));
                    i.c.rgb*=.12+.88*(1-smoothstep(.71,.87,wing))*smoothstep(.9,1,body);
                    i.c.rgb+=.7*(1-smoothstep(.05,.12,length(q-float2(.63,.47))));
                }
                return half4(i.c.rgb,i.c.a*a);
            }
            ENDHLSL
        }
    }
}
