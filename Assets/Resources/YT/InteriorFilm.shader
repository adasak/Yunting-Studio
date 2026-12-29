Shader "Yunting/Film"
{
    Properties {
        _MainTex("Camera",2D)="white"{}
        _Halo("Bloom",2D)="black"{}
        _Glow("Spread",2D)="black"{}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex,_Halo,_Glow;
        float4 _MainTex_TexelSize,_Radius;
        float _Evening;
        half3 radiance(float2 uv){return tex2D(_MainTex,uv).rgb;}
        #include "Contacts.cginc"
        half4 bright(v2f_img i):SV_Target{
            float2 r=abs(_MainTex_TexelSize.xy)*.76;
            half3 c=(radiance(i.uv+r)+radiance(i.uv-r)+radiance(i.uv+float2(r.x,-r.y))+radiance(i.uv+float2(-r.x,r.y)))*.25;
            float y=max(c.r,max(c.g,c.b));
            return half4(min(c,6.)*(saturate((y-.70)/(y+.32))),1);
        }
        half4 blur(v2f_img i):SV_Target{
            half3 c=radiance(i.uv)*.218;
            float2 d=_Radius.xy;
            c+=(radiance(i.uv+d*1.41)+radiance(i.uv-d*1.41))*.255;
            c+=(radiance(i.uv+d*3.32)+radiance(i.uv-d*3.32))*.105;
            c+=(radiance(i.uv+d*5.25)+radiance(i.uv-d*5.25))*.031;
            return half4(c,1);
        }
        half4 develop(v2f_img i):SV_Target{
            float2 uv=i.uv;
            float2 uv2=uv;
            #if UNITY_UV_STARTS_AT_TOP
            if(_MainTex_TexelSize.y<0)uv2.y=1-uv2.y;
            #endif
            float3 c=radiance(uv)*resolveAO(uv);
            float3 glow=tex2D(_Halo,uv2).rgb*.069+tex2D(_Glow,uv2).rgb*.131;
            float2 v=uv-.5;
            float gain=.81+.126*_Evening;
            c=max(0.,(c+glow)*gain*(1.-dot(v,v)*.355));
            float3 x=c*.90;
            float3 tone=(x*(2.42*x+.205))/(x*(2.24*x+.854)+.22);
            float Y=dot(tone,float3(.245,.665,.09));
            tone=lerp(Y.xxx,tone,.921);
            tone=saturate(tone*(.802+.206*smoothstep(.0,.407,tone)));
            tone+=float3(.0018,.0021,.0025)*(1.-saturate(tone*3.));
            return half4(saturate(tone),1);
        }
        half4 subpixel(v2f_img i):SV_Target{
            return half4(radiance(i.uv)*.125,.125);
        }
        ENDCG
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment bright
            ENDCG
        }
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment blur
            ENDCG
        }
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment develop
            ENDCG
        }
        Pass {
            CGPROGRAM
            #pragma target 4.0
            #pragma vertex vert_img
            #pragma fragment gather
            ENDCG
        }
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment antialias
            ENDCG
        }
        Pass {
            Blend One One
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment subpixel
            ENDCG
        }
    }
}
