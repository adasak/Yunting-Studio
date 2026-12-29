Shader "Yunting/Layered Surface"
{
    Properties
    {
        _YTLamps("Room lights",Vector)=(1,1,1,1)
        [HideInInspector] _YTLook("Look",Float)=-1
        _YTFinish("Finish",Vector)=(0,0,0,0)
        [HideInInspector] _YTNight ("Night", Float) = 0
        [HideInInspector] _YTCut ("Section Y", Float) = 10000
        [HideInInspector] _YTTint ("Feedback", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "SURFACE"
            Tags { "LightMode"="ForwardBase" }
            Cull Off
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            float _YTCut, _YTNight;
            float4 _YTTint,_YTLamps, _YTFinish;
            float2 _YTMapScale;
            sampler2D _YTRadiance,_YTFloorImage;
            float4x4 _YTRefVP;
            float _YTPlanar,_YTGround;
            #include "Reflect.cginc"
            #include "Finishes.cginc"
            #include "Design.cginc"

            struct Vertex {
                float4 vertex:POSITION;
                float3 normal:NORMAL;
                float4 color:COLOR0;
                float4 pbr:TEXCOORD0;
                float4 gi:TEXCOORD1;
            };
            struct Surface {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                centroid float3 normal:TEXCOORD1;
                float3 local:TEXCOORD2;
                float4 pbr:TEXCOORD3;
                half3 pigment:COLOR0;
                SHADOW_COORDS(4)
                centroid float4 light:TEXCOORD5;
            };
            Surface vert(Vertex v) {
                Surface o;
                UNITY_INITIALIZE_OUTPUT(Surface,o);
                float3 wp=mul(unity_ObjectToWorld,v.vertex).xyz;
                if(abs(v.pbr.x*255.-7.)<.45 && (wp.x<0.||wp.x>14.6||wp.z<-.5||wp.z>11.2)){
                    float phase=dot(wp.xz,float2(.83,.37))+_Time.y*1.23;
                    v.vertex.x+=sin(phase+sin(.79*phase)+.57*wp.y)*.022;
                    v.vertex.z+=cos(phase*.77+wp.y*.31)*.013;
                }
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.local=v.vertex.xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.pbr=v.pbr;
                o.pigment=GammaToLinearSpace(v.color.rgb);
                if(v.pbr.x*255.>39.5&&v.pbr.x*255.<49.5){
                    float2 uv=floor(v.color.rb*255.+.5)*256.+floor(float2(v.color.g,v.pbr.y)*255.+.5);
                    o.pigment=float3(uv/65535.,0);
                }
                float4 raw=floor(v.gi*255.+.5);
                if(raw.w>=128.){
                    float2 xy=raw.xz+(raw.yw-float2(0,128))*256.;
                    o.light=float4((xy*float2(.125,.25)+.5)*_YTMapScale,0.,2.);
                }else o.light=float4(v.gi.xyz,raw.w==0.?-1.:(raw.w-1.)/126.);
                TRANSFER_SHADOW(o);
                return o;
            }
            float coving(float3 p,float3 n,float2 center,float2 size,float h){
                float2 d=size-abs(p.xz-center);
                float edge=min(d.x,d.y);
                float y=h-p.y;
                return (1.-smoothstep(.07,.42,abs(y)))*smoothstep(-.16,.075,edge)
                    *exp2(-max(edge-.06,0.)*4.85)*(.25+.75*saturate(-n.y));
            }
            float coves(float3 p,float3 n){
                float f=0;
                if(p.y>2.78&&p.y<3.61){
                    f+=coving(p,n,float2(7.25,8.717),float2(2.02,1.71),3.391);
                    f+=coving(p,n,float2(12.10,8.95),float2(1.92,1.67),3.38);
                    f+=coving(p,n,float2(7.25,5.8),float2(2.06,.649),3.41);
                    f+=coving(p,n,float2(1.58,7.94),float2(1.202,2.64),3.37);
                }else if(p.y>6.2&&p.y<6.91){
                    if(p.z<4.8){
                        float x=p.x<4.84?2.44:p.x<9.7?7.25:12.06;
                        f+=coving(p,n,float2(x,2.52),float2(1.88,1.79),6.74);
                    }
                    f+=coving(p,n,float2(1.58,7.94),float2(1.21,2.64),6.7);
                    f+=coving(p,n,float2(8.12,8.94),float2(1.23,1.75),6.7);
                    f+=coving(p,n,float2(7.25,5.71),float2(2.01,.663),6.7);
                }else if(p.y>9.47&&p.y<10.32){
                    f+=coving(p,n,float2(7.25,2.648),float2(2.52,1.705),10.13);
                    f+=coving(p,n,float2(1.58,7.94),float2(1.21,2.64),10.12);
                    f+=coving(p,n,float2(8.12,8.94),float2(1.23,1.75),10.12);
                    f+=coving(p,n,float2(p.x<7.?2.16:12.35,3.095),float2(1.73,1.28),10.12);
                    f+=coving(p,n,float2(7.27,5.71),float2(2.01,.66),10.12);
                }
                return f;
            }
            float sheen(float3 p,float3 r,float3 n,float rough,float3 centre,float radius){
                float3 d=centre-p;float len2=dot(d,d)+.001;
                float size=radius*radius+len2*rough*rough*.78;
                float a=saturate(dot(d,r)*rsqrt(len2));
                float dist=len2*(1.-a*a);
                return (radius*radius/size)*exp2(-2.28*dist/size)*smoothstep(-.05,.32,dot(d,n));
            }
            float underTree(float3 p,float3 n,float sign,float cx){
                float3 to=p-float3(cx+sign*1.02,-.138,-1.45);
                float3 axis=float3(-sign*.595,.769,.232);
                float d=max(.0,dot(to,axis));
                float3 r=to-axis*d;
                float radius=.157+d*.404;
                float beam=exp2(-1.59*dot(r,r)/(radius*radius));
                float nl=saturate(dot(n,-to)*rsqrt(dot(to,to)+.028));
                return beam*(.48+.52*nl)*1.78/(.504+d*d*.54);
            }
            float3 fresnel(float3 f0,float nv,float rough){
                return f0+(max(1.-rough,f0)-f0)*pow(saturate(1.-nv),5.);
            }
            half4 frag(Surface i,float facing:VFACE):SV_Target{
                clip(_YTCut-i.world.y);
                float3 p=i.world;
                float3 n=normalize(i.normal)*(facing<0?-1.:1.);
                float3 v=normalize(_WorldSpaceCameraPos.xyz-p);
                float3 sun=normalize(_WorldSpaceLightPos0.xyz+float3(.0001,.0001,.0001));
                float k=floor(i.pbr.x*255.+.5),zone=floor(i.pbr.w*255.+.5);
                float rough=clamp(i.pbr.y,.118,.97),metal=saturate(i.pbr.z);
                float3 a=i.pigment;
                float3 test=p+n*.058;
                float front=test.y<6.88?((p.x>4.8&&p.x<9.7)?.465:.005):((p.x>4.27&&p.x<10.24)?.52:1.464);
                float e=min(min(test.x-.014,14.51-test.x),min(test.z-front,11.118-test.z));
                float inside=smoothstep(-.085,.105,e)* (1.-smoothstep(10.2,10.34,test.y))*smoothstep(-.18,-.018,test.y);
                float day=1.-_YTNight;
                float lamp=lerp(_YTLamps.w,p.y>=6.82?_YTLamps.z:p.y>=3.53?_YTLamps.y:_YTLamps.x,inside);
                float4 L=i.light;
                bool baked=L.w>=-.01;
                if(L.w>1.45)L=tex2Dlod(_YTRadiance,float4(L.xy,0,0));
                L.yzw*=L.yzw*float3(3.5,5.,1.25);
                if(!baked){
                    L=float4(.858,.48-.366*inside,.225*inside,.058);
                }
                float occ=L.x;
                float shadow=SHADOW_ATTENUATION(i);
                finishSurface(k,zone,i.local,i.local,inside,n,a,rough,metal);
                designFinish(k,zone,p,i.local,inside,n,a,rough,metal);
                float sky=saturate(.5+.54*n.y),nl=saturate(dot(n,sun)),nv=saturate(dot(n,v));
                float3 r=reflect(-v,n);
                float dining=diningMask(p);
                float3 warm=float3(1.,.675,.396);
                float3 blue=float3(.787,.899,1.02);
                float3 tint=lerp(float3(.986,.854,.706),float3(.83,.914,1.),sky);
                float3 moon=float3(.049,.076,.146)*(.61+.53*sky);
                float3 outside=lerp(moon,lerp(float3(.258,.231,.198),float3(.406,.485,.557),sky),day);
                outside*=.113+1.03*occ*occ;
                float3 interior=.022*float3(.81,.854,1.03)+day*(float3(.084,.073,.057)+.03*tint);
                interior*=.12+1.12*occ;
                interior+=blue*min(2.75,L.y)*(.011+.398*day);
                float3 irradiance=lerp(outside,interior,inside);
                float3 illuminant=lerp(float3(.095,.142,.257),float3(1.48,1.27,.979),day);
                // Low sun. Retain blue-violet skylight in the shade, warm the beam only.
                irradiance*=lerp(1.,lerp(float3(.711,.694,.879),float3(.792,.707,.743),inside),_YTGold);
                illuminant=lerp(illuminant,float3(2.42,1.13,.462),_YTGold);
                float direct=shadow*nl;
                irradiance+=direct*illuminant;
                float whiteBounce=lamp*occ*(.027+.044*inside);
                float3 accents=warm*(L.z*.996+L.w*1.37+whiteBounce);
                float glow=coves(p,n);
                accents+=glow*float3(1.,.578,.218)*2.40;
                float lower=exp2(-abs(p.y-6.494)*9.);
                float upper=exp2(-abs(p.y-10.126)*8.);
                float under=saturate(1.-abs(p.z+.76)*.72);
                float cornice=(lower+upper)*under;
                accents+=float3(1.,.558,.252)*cornice*1.13;
                // Project the recessed lamps up the trunks and onto the red lacquer at the entrance.
                if(p.z<.451 && p.z>-2.49 && p.y<3.28){
                    float cx=p.x<7.25?1.31:13.23;
                    if(abs(p.x-cx)<1.78){
                        float light=underTree(p,n,-1.,cx)+underTree(p,n,1.,cx);
                        accents+=float3(1.,.767,.443)*light;
                    }else if(p.x>5.6&&p.x<8.9&&p.z>-.36){
                        float2 delta=(p.xy-float2(7.25,1.91))*float2(.798,.574);
                        accents+=float3(1.,.712,.41)*.654*exp2(-dot(delta,delta))*(.16+.84*saturate(-n.z));
                    }
                }
                float3 baseLight=lamp*lerp(1.05,.837,day)*accents;
                if(inside>.34 && p.z>7.5 && p.y<3.45 && p.x<5.3 && p.x>4.86){
                    float zw=p.z-9.435;
                    float dz=abs(zw-clamp(round(zw/.688),-1.,1.)*.688);
                    float y=3.019-p.y;
                    float fall=.123+max(0.,y)*.295;
                    baseLight+=lamp*float3(1.,.847,.623)*.81*exp2(-2.82*dz*dz/(fall*fall)-1.86*abs(y-.48))*smoothstep(.0,.32,y);
                }
                irradiance+=baseLight;
                irradiance*=placedShadow(p,n,inside);
                if(dining>.001){
                    // Warm lamp pools, soft neutral bounce, blue skylight along the linen edges.
                    float3 north=float3(7.2,2.15,10.94)-p;
                    float solidAngle=1./(1.+dot(north,north)*.68);
                    float rim=saturate(dot(n,normalize(north+.0001)));
                    float skyEdge=day*dining*saturate(L.y*1.24)*(.16+.84*rim)*solidAngle;
                    irradiance+=float3(.34,.445,.556)*skyEdge;
                    irradiance+=float3(.89,.76,.63)*dining*lamp*.047*occ*occ;
                    irradiance*=lerp(float3(1.,1.,1.),float3(.986,.923,.875),dining*_YTNight);
                    if(k==78.)irradiance+=float3(.264,.315,.214)*(.25+.75*day)*(.32+.68*lamp);
                    if(k==74.||k==75.||k==76.)irradiance+=day*float3(.11,.121,.13)*(.68+.32*nv);
                }
                if(k==4.||k==36.)irradiance+=float3(.032,.032,.031)*sky*(.43+.57*day);
                if(k==36.)irradiance+=blue*(1.19*day+.021)*(.57+occ*.5);
                if(k==7.||k==44.||k==46.||k==48.)irradiance+=(.14+.44*saturate(dot(-n,sun)))*day;
                // North planting and pale stone visible from the dining and kitchen windows.
                if(p.z>13.17&&p.z<14.365&&p.x>4.6&&p.x<13.93&&p.y<4.3){
                    float adaptation=saturate((11.92-_WorldSpaceCameraPos.z)*.813);
                    irradiance+=day*(.126+.58*adaptation)*(.27+.73*occ)*float3(.92,1.,1.09);
                    if(p.x<10.85&&k!=7.&&k!=38.){
                        float light=1.05+smoothstep(.85,2.55,p.y)*1.53;
                        float canopy=noise21(.82*p.xy+.16*noise21(4.93*p.xy));
                        irradiance+=day*adaptation*light*(.38+.92*canopy)*float3(.881,.984,1.04);
                    }
                }
                if(k==32.&&p.z< -3.25&&p.y<-.24){
                    float2 dv=p.xz-(p.x<7.?float2(-.68,-6.03):float2(15.30,-9.72));
                    if(p.x<7.)dv=mul(float2x2(.958,-.288,.288,.958),dv);
                    float2 edge=max(0.,abs(dv)-float2(1.953,.748));
                    irradiance*=1.-.69*exp2(-dot(edge,edge)*10.);
                }
                float contact=saturate(pow(abs(occ),1.01)*1.091);
                float3 outCol=a*irradiance*(1.-metal*.81)*lerp(.39,1.,contact);
                if((k==4.||k==28.||k==35.)&&inside>.35)outCol+=.13*a*pow(1.-nv,3.)*contact;
                if(k==74.||k==75.||k==76.||k==36.)outCol+=dining*a*pow(1.-nv,2.)*contact*(.094+.149*day);
                float3 f0=lerp(float3(.039,.039,.039),a,metal);
                float3 F=fresnel(f0,nv,rough);
                float3 h=normalize(sun+v+.0001);
                float nh=saturate(dot(n,h));
                float alpha=max(.018,rough*rough);
                float dist=nh*nh*(alpha*alpha-1.)+1.;
                float D=min(16.,alpha*alpha/(3.14159*dist*dist+.00001));
                float g=(rough+1.)*(rough+1.)*.125;
                float GGX=1./(4.*(nv*(1.-g)+g)*(nl*(1.-g)+g)+.001);
                outCol+=direct*illuminant*F*D*GGX;
                float fam=k==1.||k==2.||k==13.||k==31.||k==34.||k==29.;
                if(rough<.643||metal>.36||k==14.){
                    float3 env=localSpecular(p,r,rough,day,inside);
                    if(_YTPlanar>.5&&_YTAux<.5&&abs(p.y-_YTGround)<.017&&n.y>.95&&(k==34.||zone==2.)){
                        float4 rp=mul(_YTRefVP,float4(p,1));
                        float2 u=rp.xy/rp.w*float2(.5,-.5)+.5;
                        float mask=smoothstep(0.,.034,min(min(u.x,1.-u.x),min(u.y,1.-u.y)));
                        float blur=clamp((rough-.149)*9.+.086*length(p-_WorldSpaceCameraPos.xyz),.8,5.5);
                        env=lerp(env,tex2Dlod(_YTFloorImage,float4(u,0,blur)).rgb,mask);
                    }
                    float f=lerp(1.,.38,rough)*smoothstep(.01,.67,occ);
                    float boost=k==34.?2.75:k==29.?1.41:k==13.?1.62:k==31.?1.41:fam>.5?.88:.93;
                    outCol+=F*min(env,metal>.35?2.25:5.8)*boost*f;
                    if(dining>.001 && rough<.54 && p.y<1.99 && k!=34.){
                        float pin=lanternPin(p,r,rough);
                        float windowSpec=sheen(p,r,n,rough,float3(7.2,2.16,10.91),.73);
                        outCol+=F*dining*saturate(occ+.18)*(pin*lamp*float3(2.44,1.814,1.091)+
                            windowSpec*day*float3(1.04,1.25,1.46));
                        // Reflected slit of daylight on the inner and outer rails.
                        if(k==1.||k==2.||k==9.||k==77.||k==63.||k==64.||k==65.){
                            float3 axis=float3(7.21,2.084,10.919)-p;
                            float3 delta=r-normalize(axis);
                            float3 gain=float3(.91,1.03,1.12)*day;
                            float glint=exp2(-dot(delta*float3(2.25,1.16,2.25),delta)*18.);
                            float edge=pow(1.-nv,4.);
                            outCol+=dining*contact*F*gain*(1.38*glint+.112*edge);
                        }
                    }
                    if(lamp>.01 && inside>.25 && rough<.58 && k!=34.){
                        float glint=0;
                        if(p.z>5.&&p.y<3.57){
                            glint+=sheen(p,r,n,rough,float3(7.15,2.2,8.9),.42)*2.45;
                            glint+=sheen(p,r,n,rough,float3(5.294,1.7,10.71),.13);
                            glint+=sheen(p,r,n,rough,float3(9.114,1.7,10.71),.13);
                        }else if(p.z<=5.&&p.y<6.82){
                            glint+=sheen(p,r,n,rough,float3(2.439,3.676,2.334),.59)*2.4;
                            glint+=sheen(p,r,n,rough,float3(3.478,1.347,4.286),.135)*1.19;
                            glint+=sheen(p,r,n,rough,float3(12.633,2.376,4.364),.289)*1.78;
                            glint+=sheen(p,r,n,rough,float3(7.25,3.5,2.1),.42)*1.5;
                        }else glint+=sheen(p,r,n,rough,float3(7.25,9.2,2.55),.52)*2.;
                        outCol+=warm*F*glint*lamp*saturate(occ+.17);
                    }
                    if(k==14.)outCol=env*.89;
                }
                if(k==54.){
                    float fibers=linen(p.xy+p.z*.71);
                    float folded=.87+.13*nv;
                    float interval=saturate(1.-abs(p.y-1.34)*2.67);
                    outCol=lerp(outCol,float3(3.62,2.043,.863)*(.55+.45*interval)*(.79+.21*fibers)*folded,lamp);
                }
                if(k==55.)outCol+=a*(.237+.254*pow(1.-nv,2.))*(.15+.613*day+.42*lamp);
                if(k==50.){
                    float height=p.y>2.399?(p.y-2.406)/.201:(p.y-2.151)/.243;
                    float d=abs(height-.51);
                    float profile=(.57+.43*nv)*(.55+.45*(1.-smoothstep(.245,.49,d)));
                    float mottling=.931+.106*noise21(p.xy*93.+p.z*53.)+.025*cos(p.y*755.);
                    outCol=lerp(outCol,float3(6.95,4.111,1.72)*profile*mottling,lamp);
                }
                if(k==51.)outCol+=a*(.061+.077*pow(1.-nv,2.))*lerp(1.,day+.3,1.-inside);
                if(k==70.||k==72.||k==73.)outCol=lerp(outCol,shadeSilk(k,p,nv),lamp);
                if(k==12.||k==37.){
                    bool car=(p.z<-3.8 && p.y<1.64 && (p.x<2.2||p.x>12.4));
                    float enabled=car?lamp*.16:lamp;
                    float3 shade=k==37.?float3(1.,.697,.382):float3(1.,.643,.294);
                    float profile=k==37.?.59+.41*abs(dot(n,v)):.97;
                    float3 fire=(car?a:shade)*profile*(k==37.?4.24:3.21);
                    if(k==37.){
                        float silk=linen(float2(p.x+.53*p.z,p.y)*2.3);
                        float backlit=.62+.54*abs(dot(n,v));
                        fire*=backlit*(.69+.31*silk)*float3(.714,.577,.421);
                    }
                    outCol=lerp(outCol,fire,enabled);
                }
                float fog=smoothstep(17.,121.,length(p-_WorldSpaceCameraPos))*(k==11.?.314:.539);
                outCol=lerp(outCol,lerp(float3(.065,.094,.155),float3(.49,.598,.677),day),fog);
                float veil=_YTGold*smoothstep(11.6,81.,length(p-_WorldSpaceCameraPos))*(.245+.41*pow(saturate(dot(-v,sun)),5.));
                outCol=lerp(outCol,float3(.774,.368,.167),veil);
                outCol=lerp(outCol,_YTTint.rgb,_YTTint.a);
                return half4(min(max(outCol,0.),12.),1.);
            }
            ENDCG
        }
        Pass
        {
            Name "SHADOWCASTER"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            float _YTCut;
            struct ShadowVertex { V2F_SHADOW_CASTER; float y : TEXCOORD1; };
            ShadowVertex vertShadow(appdata_base v)
            {
                ShadowVertex o;
                o.y = mul(unity_ObjectToWorld,v.vertex).y;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 fragShadow(ShadowVertex i) : SV_Target
            {
                clip(_YTCut - i.y);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback Off
}
