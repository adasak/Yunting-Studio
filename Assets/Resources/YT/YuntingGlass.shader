Shader "Yunting/Glazing"
{
    Properties
    {
        [HideInInspector] _YTNight ("Night", Float) = 0
        [HideInInspector] _YTCut ("Section Y", Float) = 10000
        [HideInInspector] _YTTint ("Feedback", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "GLAZING"
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Reflect.cginc"
            float _YTCut, _YTNight;
            float4 _YTTint,_YTLamps;
            struct Vertex { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR0; };
            struct Pane { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; half4 tint:COLOR0; };
            Pane vert(Vertex v)
            {
                Pane o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.tint = half4(GammaToLinearSpace(v.color.rgb),v.color.a);
                return o;
            }
            half4 frag(Pane i) : SV_Target
            {
                clip(_YTCut-i.world.y);
                float3 v = normalize(_WorldSpaceCameraPos.xyz-i.world);
                float3 n = normalize(i.normal);
                float3 r = reflect(-v,n);
                float fresnel = .065+.77*pow(1.-saturate(dot(n,v)),4.);
                float sky = smoothstep(-.25,.27,r.y);
                float3 reflection = lerp(float3(.105,.148,.126),float3(.52,.695,.775),sky);
                reflection = lerp(reflection, float3(.095,.17,.285)*(.6+.7*sky),_YTNight);
                float3 base = i.tint.rgb*lerp(float3(.88,.92,.95),float3(.45,.39,.35),_YTNight);
                float3 p=i.world;
                float inRoom=smoothstep(-.1,.25,min(min(p.x,14.5-p.x),min(p.z,11.11-p.z)));
                float3 env=localSpecular(p,r,.232,1.-_YTNight,inRoom);
                float3 color=lerp(base*.25,min(env,1.97),saturate(.467+fresnel*.77));
                if(i.tint.a>.4)color=lerp(base*.14,color,.66);
                float edge=0.;
                // Thin crystal on the dining turntable. Reflect the chandelier,
                // the two wall lamps and a refracted view from the room probe.
                float2 centre=p.xz-float2(7.15,8.9012);
                if(dot(centre,centre)<.925&&p.y>.774&&p.y<.978){
                    float3 N=dot(n,v)<0.?-n:n;
                    float3 bent=refract(-v,N,.766);
                    float3 throughGlass=localSpecular(p,bent,.149,1.-_YTNight,1.);
                    float pin=pow(saturate(dot(r,normalize(float3(7.15,2.22,8.901)-p))),27.);
                    float left=pow(saturate(dot(r,normalize(float3(5.32,1.68,10.71)-p))),96.);
                    float right=pow(saturate(dot(r,normalize(float3(9.114,1.68,10.71)-p))),96.);
                    float lip=smoothstep(.948,.952,p.y);
                    edge=clamp(.167+.45*fresnel+.245*lip+.19*(left+right+pin)*_YTLamps.x,0.,.735);
                    color=lerp(color,min(throughGlass,1.7)*float3(.859,.95,.946),.338);
                    color+=_YTLamps.x*float3(1.375,1.079,.779)*(pin+left+right+.175*lip);
                    color+=.16*fresnel;
                }
                color = lerp(color,_YTTint.rgb,_YTTint.a);
                #if defined(UNITY_COLORSPACE_GAMMA)
                    color = LinearToGammaSpace(max(color,0.));
                #endif
                float inside=saturate(min(min(_WorldSpaceCameraPos.x,14.5-_WorldSpaceCameraPos.x),min(_WorldSpaceCameraPos.z,11.1-_WorldSpaceCameraPos.z))*3.);
                float through=lerp(.93-.25*_YTNight,.536,inside);
                return half4(color, saturate(i.tint.a*through + fresnel*.64 + _YTTint.a*.36 + edge));
            }
            ENDCG
        }
    }
    Fallback Off
}
