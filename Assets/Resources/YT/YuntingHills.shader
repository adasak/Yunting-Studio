Shader "Yunting/Mountain Sky"
{
    Properties {
        _Ridges("Distant canopy",2D)="black" {}
        _YTNight("Night",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _YTSky, _Ridges;
            float _YTNight,_YTGold;
            float3 _YTSunDir;
            struct Input {float4 vertex:POSITION;};
            struct Varyings {float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
            Varyings vert(Input i)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(i.vertex);
                o.dir=i.vertex.xyz;
                return o;
            }
            float rand2(float2 p)
            {
                float3 q=frac(p.xyx*float3(.105,.137,.097));
                q+=dot(q,q.zyx+41.1);
                return frac((q.x+q.y)*q.z);
            }
            float val(float2 p)
            {
                float2 a=floor(p), b=frac(p); b=b*b*(3.-2.*b);
                return lerp(lerp(rand2(a),rand2(a+float2(1,0)),b.x),
                            lerp(rand2(a+float2(0,1)),rand2(a+1.),b.x),b.y);
            }
            float ridge(float2 p)
            {
                return val(p)*.58+val(p*2.21)*.235+val(p*5.9)*.12+val(p*16.)*.05+val(p*69.)*.015;
            }
            half4 frag(Varyings i):SV_Target
            {
                float3 d=normalize(i.dir);
                float2 a=d.xz/max(length(d.xz),.0001);
                float3 haze=lerp(float3(.77,.81,.79),float3(.29,.49,.72),smoothstep(-.07,.5,d.y));
                haze+=float3(.14,.099,.057)*pow(saturate(dot(d,normalize(float3(-.84,.36,.32)))),8.);
                float dusk=_YTNight;
                float3 sky=lerp(haze,lerp(float3(.21,.19,.25),float3(.022,.05,.113),smoothstep(-.08,.3,d.y)),dusk);
                float2 skyUV=d.xz/max(d.y+.32,.21);
                float clouds=ridge(skyUV*1.54+float2(2.9,.0018*_Time.y))+.065*val(skyUV*72.);
                float veil=smoothstep(.465,.815,clouds)*smoothstep(.02,.36,d.y);
                sky=lerp(sky,float3(.982,.964,.9),.82*veil*(1.-dusk));
                float2 coords=float2(.5-atan2(d.z,d.x)*.15915494,1.-acos(clamp(d.y,-1.,1.))*.31830989);
                float3 cloudsHD=min(tex2Dlod(_YTSky,float4(coords,0,.82)).rgb,3.)*1.44;
                sky=lerp(sky,cloudsHD,smoothstep(.01,.22,d.y)*(1.-dusk)*.83);
                float disc=dot(d,_YTSunDir);
                float exposure=pow(saturate(disc),4.);
                float3 eveningSky=lerp(float3(1.24,.641,.328),float3(.147,.27,.462),smoothstep(.042,.54,d.y));
                float3 edge=lerp(float3(.82,.446,.323),float3(.43,.337,.355),smoothstep(.2,.64,d.y));
                eveningSky=lerp(eveningSky,edge,smoothstep(.46,1.48,cloudsHD.r)*.86);
                eveningSky+=float3(1.,.524,.178)*(.677*exposure+1.7*pow(saturate(disc),48.)+5.7*pow(saturate(disc),630.));
                sky=lerp(sky,eveningSky,_YTGold);
                sky+=float3(.94,.82,.49)*(.22*pow(saturate(disc),14.)+.72*pow(saturate(disc),320.)+.7*smoothstep(.9996,.9998,disc))*(1.-dusk);
                float2 stars=d.xz/max(.05,.93+d.y)*174.;
                float st=rand2(floor(stars));
                sky+=.72*dusk*smoothstep(.18,.53,d.y)*smoothstep(.987,1.,st)*(1.-smoothstep(0.,.17,length(frac(stars)-.5)));
                float fade=1.-dusk*.79;
                float slope=d.y/max(.05,length(d.xz));
                float2 c=float2(atan2(a.y,a.x)*.15915494,(slope+.263)/.674);
                float texel=length(fwidth(d))*651.89;
                float4 layers=tex2Dlod(_Ridges,float4(c,0,clamp(log2(max(.5,texel)),-.1,2.5)));
                float3 mountains=pow(saturate(layers.rgb/max(.06,layers.a)),2.);
                mountains=lerp(mountains,mountains*float3(.096,.146,.237),dusk);
                mountains=lerp(mountains,mountains*float3(.971,.729,.635)+float3(.09,.034,.018)+float3(.304,.126,.023)*exposure,_YTGold);
                float3 bg=lerp(sky,mountains,smoothstep(.05,.925,layers.a));
                float3 nearCol=lerp(float3(.16,.28,.224),float3(.11,.19,.32),dusk);
                float depth=(_WorldSpaceCameraPos.y+.59)/max(-d.y,.001);
                float2 ground=_WorldSpaceCameraPos.xz+d.xz*depth;
                float noise=val(ground*.12)*.65+val(ground*.72)*.27+val(ground*3.7)*.08;
                float3 grass=lerp(float3(.085,.158,.082),float3(.31,.397,.185),noise)*fade;
                grass*=lerp(float3(1,1,1),float3(.62,.71,1.13),dusk);
                float blend=smoothstep(33.,111.,depth);
                if(d.y<0 && depth>0)bg=lerp(lerp(grass,nearCol*fade,blend*.62),bg,smoothstep(58.,133.,depth));
                #if defined(UNITY_COLORSPACE_GAMMA)
                    bg=LinearToGammaSpace(bg);
                #endif
                return half4(bg,1);
            }
            ENDCG
        }
    }
}
