Shader "Yunting/Tour overlay" {
    Properties { _MainTex("Texture",2D)="white"{} _Round("Rect",Vector)=(0,0,0,0) }
    SubShader {
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Round;
            struct InVert{ float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR; };
            struct V{ float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR; };
            V vert(InVert v){V o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
            half4 frag(V i):SV_Target {
                float alpha=1.;
                if(_Round.w>2.5)return tex2D(_MainTex,float2(i.uv.x,1.-i.uv.y));
                if(_Round.w>1.5)alpha=pow(saturate(i.uv.y),1.6);
                else if(_Round.w>.5)alpha=tex2D(_MainTex,i.uv).a;
                else if(_Round.z>.1) {
                    float2 r=abs(i.uv-.5)*_Round.xy-.5*_Round.xy+_Round.z;
                    alpha=saturate(_Round.z+.45-length(max(r,0.)));
                }
                float3 rgb=i.color.rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    rgb=GammaToLinearSpace(rgb);
                #endif
                return half4(rgb,i.color.a*alpha);
            }
            ENDCG
        }
    }
}
