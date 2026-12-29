Shader "Yunting/Forest edge"
{
    Properties { _MainTex("Canopy atlas",2D)="white"{} _YTNight("Dusk",Float)=0 }
    SubShader {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _YTNight,_YTGold;
            float3 _YTSunDir;
            sampler2D _MainTex;
            struct Vtx { float4 vertex:POSITION; float4 normal:NORMAL; float4 color:COLOR0; float4 pbr:TEXCOORD0; };
            struct Out {float4 pos:SV_POSITION;float2 uv:TEXCOORD0; float3 world:TEXCOORD1;float2 lum:TEXCOORD2;};
            Out vert(Vtx v){
                Out o; o.pos=UnityObjectToClipPos(v.vertex);
                float card=floor(v.pbr.x*255.+.5);
                o.uv=((v.normal.xy*.997+.0015)+float2(fmod(card,2.),floor(card*.5)))*.5;
                o.world=v.vertex.xyz;o.lum=float2(v.color.r,v.normal.y);return o;
            }
            half4 frag(Out i):SV_Target {
                float4 sample=tex2D(_MainTex,i.uv);
                clip(sample.a-.235);
                float3 a=GammaToLinearSpace(saturate(sample.rgb/max(.15,sample.a)));
                float3 tree=a*i.lum.x*(.48+.75*i.lum.y)*lerp(float3(.98,1.07,1.18),float3(.18,.235,.345),_YTNight);
                float fog=smoothstep(24.,127.,length(i.world-_WorldSpaceCameraPos))*.465;
                tree=lerp(tree,lerp(float3(.42,.54,.63),float3(.09,.115,.19),_YTNight),fog);
                float rim=pow(saturate(dot(normalize(i.world-_WorldSpaceCameraPos),_YTSunDir)),4.);
                tree=lerp(tree,tree*float3(1.02,.762,.591)+float3(.112,.056,.017)*(.32+rim),_YTGold);
                return half4(tree,1);
            }
            ENDCG
        }
    }
}
