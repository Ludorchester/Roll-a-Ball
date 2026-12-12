Shader "Roll-a-Ball/Atelier"
{
    Properties {
        _Tint ("Pigment",Color) = (1,1,1,1)
        _Style ("Finish", Float) = 0
        _Motion ("Tilt and reaction", Vector) = (0,0,0,0)
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Style;
                float4 _Motion;
            CBUFFER_END
            struct V {float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 local:TEXCOORD1; float3 world:TEXCOORD2;};
            V vert(float3 p:POSITION,float3 n:NORMAL){
                V o;
                o.world=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(n);
                o.local=p*2;
                return o;
            }
            float hash(float3 p){
                p=frac(p*.1031);
                p+=dot(p,p.yzx+33.33);
                return frac((p.x+p.y)*p.z);
            }
            float noise(float3 p){
                float3 a=floor(p), f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(lerp(hash(a),hash(a+float3(1,0,0)),f.x),lerp(hash(a+float3(0,1,0)),hash(a+float3(1,1,0)),f.x),f.y),
                  lerp(lerp(hash(a+float3(0,0,1)),hash(a+float3(1,0,1)),f.x),lerp(hash(a+float3(0,1,1)),hash(a+1),f.x),f.y),f.z);
            }
            float star(float3 p){
                float3 cell=floor(p);
                return smoothstep(.77,.98,hash(cell))*exp(-74*dot(frac(p)-.5,frac(p)-.5));
            }
            float panels(float3 p){
                float3 q=abs(p);
                float3 w=float3(dot(q.xy,float2(.525731,.850651)),dot(q.yz,float2(.525731,.850651)),dot(q.zx,float2(.525731,.850651)));
                float3 r=float3(dot(q.xy,float2(-.525731,.850651)),dot(q.yz,float2(-.525731,.850651)),dot(q.zx,float2(-.525731,.850651)));
                float a=max(w.x,max(w.y,w.z));
                float b=max(max(r.x,max(r.y,r.z)),max(min(w.x,w.y),min(max(w.x,w.y),w.z)));
                return a-b;
            }
            half4 frag(V i):SV_Target{
                float3 n=normalize(i.n),p=normalize(i.local),v=GetWorldSpaceNormalizeViewDir(i.world);
                float3 l=normalize(float3(-.43,.83,-.41)),h=normalize(v+l);
                float ndv=saturate(dot(n,v)), gloss=pow(saturate(dot(n,h)),100);
                float rim=pow(1-ndv,2.8);
                float3 r=reflect(-v,n);
                float t=_Time.y;
                float3 c=_Tint.rgb;
                float light=.44+.64*saturate(dot(n,l))+.12*n.y;
                float sheen=.18;
                if(_Style==1){ // Cutaway water marble, level stays in world space
                    float3 q=n-v*.32*ndv;
                    float u=q.y+dot(q.xz,_Motion.xy)+.053*sin(q.x*6+t*3)+.045*cos(q.z*5-t*2.5)-.12;
                    float depth=saturate(.55+u*.95);
                    float3 sea=lerp(float3(.009,.075,.41),float3(.025,.89,.98),depth);
                    float caustic=noise(q*5+t*.46)+noise(q*9-t*.42);
                    sea+=float3(.16,.59,.62)*pow(saturate(1-abs(caustic-1)*4),5);
                    float3 bub=q*5.7-float3(0,t*(.62+_Motion.z),0);
                    float d=length(frac(bub)-.5);
                    sea+=step(.6,hash(floor(bub)))*exp(-98*abs(d-.13));
                    c=lerp(sea,float3(.20,.61,.86)*(.55+.55*n.y),smoothstep(-.015,.015,u));
                    c+=float3(.38,.97,1)*exp(-42*abs(u))+.35*rim;
                    light=.95;sheen=1.6;
                } else if(_Style==2){
                    c=lerp(float3(.36,.006,.009),float3(1,.068,.018),smoothstep(-.85,.87,p.y));
                    c+=float3(.38,.21,.032)*smoothstep(.8,.99,noise(p*65));sheen=.88;
                } else if(_Style==3){
                    float seam=panels(p);
                    c=lerp(float3(.87,.89,.79),float3(.009,.022,.061),smoothstep(.214,.233,seam));
                    c*=.56+.44*smoothstep(.0,.016,min(seam,abs(seam-.22)));
                } else if(_Style==4){
                    float rings=length(p.xz+float2(.3,.07))*47+noise(p*4)*6;
                    c=lerp(float3(.15,.038,.012),float3(.83,.435,.137),.46+sin(rings)*.19+sin(rings*3)*.055+noise(p*14)*.3);
                } else if(_Style==5){
                    float3 facet=normalize(floor(p*3.9+.5)+.01);
                    float f=dot(facet,p)+dot(facet,TransformWorldToObjectDir(v))*.38;
                    c=(.55+.45*cos(float3(1,3,5)+f*13+facet.y*4))*.72+.17;
                    c=lerp(c,float3(.32,.81,1),.36)+.48*rim;
                    c+=pow(saturate(dot(facet,TransformWorldToObjectDir(h))),24);
                    sheen=1.3;
                } else if(_Style==6){
                    float3 q=p-v*ndv*.25;
                    float cloud=noise(q*2.6+t*.11)*.59+noise(q*6.7-t*.07)*.28+noise(q*17)*.13;
                    c=lerp(float3(.004,.002,.039),float3(.25,.035,.68),smoothstep(.33,.59,cloud));
                    c=lerp(c,float3(.04,.82,1),smoothstep(.56,.74,cloud));
                    c+=float3(.68,.10,.37)*exp(-20*abs(cloud-.53))*.53;
                    c+=(star(q*12)+star(q*28))*3+rim*float3(.16,.51,.95);light=1;sheen=.73;
                } else if(_Style==7){
                    c=float3(1,.51,.059)*(.28+.58*smoothstep(-.44,.22,r.y)+.35*sin(9*r.y));
                    c+=float3(.91,.69,.18)*pow(abs(r.x),8);sheen=1.7;
                }
                float highlight=smoothstep(.94,.98,dot(r,normalize(float3(-.52,.67,-.54))));
                return half4(c*light+rim*float3(.21,.27,.35)+sheen*(gloss+highlight*.68+rim*.32),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
