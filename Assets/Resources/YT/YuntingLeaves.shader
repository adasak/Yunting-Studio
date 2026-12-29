Shader "Yunting/Canopy"
{
    SubShader{
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Pass{
            Tags { "LightMode"="ForwardBase" }
            Cull Off
            CGPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            struct Mesh { float4 vertex:POSITION; float3 normal:NORMAL; float4 c:COLOR; float4 p:TEXCOORD0; };
            struct Leaf { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1;
                          float4 profile:TEXCOORD2; half3 albedo:COLOR; SHADOW_COORDS(3) };
            float _YTNight,_YTGold;
            Leaf vert(Mesh v){
                Leaf o;
                UNITY_INITIALIZE_OUTPUT(Leaf,o);
                float3 p=v.vertex.xyz;
                float phase=dot(p.xz,float2(.83,.37)) + _Time.y*1.23;
                float k=floor(v.p.x*255.+.5);
                float strength=k==1.?.012:.021;
                v.vertex.x+=sin(phase+sin(.79*phase)+p.y*.57)*strength;
                v.vertex.z+=cos(phase*.77+p.y*.31)*strength*.6;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=v.vertex.xyz;
                o.normal=v.normal;
                o.profile=float4(v.p.yz*2.-1.,k,frac(dot(v.c.xyz,float3(75.84,42.612,8.46))));
                o.albedo=GammaToLinearSpace(v.c.rgb);
                TRANSFER_SHADOW(o);
                return o;
            }
            half4 frag(Leaf i):SV_Target{
                float3 n=normalize(i.normal);
                float3 pigment=i.albedo;
                float day=1.-_YTNight;
                float3 p=i.world;
                float d=length(_WorldSpaceCameraPos-p);
                float3 sun=normalize(_WorldSpaceLightPos0.xyz);
                float k=i.profile.z;
                if(k>38.5){
                    float2 uv=i.profile.xy;
                    float x=uv.x,y=uv.y;
                    float width=pow(saturate(1.-x*x),.808)*(.804-.087*x);
                    float side=abs(y+.088*sin(x*4.+i.profile.w*5.)*(1.-x*x));
                    clip(width-side-.012*sin(96.*x+side*12.));
                    float coarse=smoothstep(.018,.057,side);
                    float veins=sin(34.5*(x-side*.612)+1.86*side*side);
                    pigment*=float3(.891,1.04,.71)*(.81+side*.29+.2*(1.-coarse)+.088*veins*saturate(1.-d*.092));
                    n.y+=.348*y;
                    n=normalize(n);
                }
                float ndl=dot(n,sun);
                float shade=SHADOW_ATTENUATION(i);
                float3 ground=float3(.194,.221,.146);
                float3 sky=lerp(ground,float3(.458,.559,.635),saturate(.46+.54*n.y));
                float3 backlit=float3(1.41,1.06,.674)*saturate(-ndl);
                float facing=pow(saturate(dot(sun,normalize(p-_WorldSpaceCameraPos))),4.);
                float3 light=sky+shade*(float3(1.49,1.25,.881)*saturate(ndl)+backlit*(.536+.58*facing));
                if(k<2.)light*=.64;
                float3 c=pigment*lerp(float3(.096,.16,.236),light,day);
                c=lerp(c,c*float3(1.27,.87,.528)+float3(.037,.012,.002)*facing,_YTGold);
                float amount=smoothstep(15.,102.,d)*.594;
                return half4(lerp(c,lerp(float3(.063,.09,.15),float3(.436,.542,.605),day),amount),1.);
            }
            ENDCG
        }
    }
}
