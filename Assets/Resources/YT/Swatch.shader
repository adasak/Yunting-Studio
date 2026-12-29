Shader "Yunting/Shelf specimen" {
 Properties { _YTLook("Style",Float)=0 }
 SubShader {
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 4.5
   #include "UnityCG.cginc"
   UNITY_DECLARE_TEX2DARRAY(_YTDetails);
   UNITY_DECLARE_TEX2D(_YTInk);
   #include "Design.cginc"
   struct Input {float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR0;float4 pbr:TEXCOORD0;};
   struct Output { float4 pos:SV_POSITION;float3 n:TEXCOORD0;float3 pigment:TEXCOORD1;float k:TEXCOORD2;};
   Output vert(Input v) {
    Output o;
    o.pos=UnityObjectToClipPos(v.vertex);o.n=UnityObjectToWorldNormal(v.normal);
    o.k=round(v.pbr.x*255.);
    o.pigment=GammaToLinearSpace(v.color.rgb);
    if(o.k>=40&&o.k<50){
      float2 uv=round(v.color.rb*255.)*256.+round(float2(v.color.g,v.pbr.y)*255.);
      o.pigment=float3(uv/65535.,0.);
    }
    return o;
   }
   float4 frag(Output i):SV_Target {
    float3 a=i.pigment, n=normalize(i.n);float k=round(i.k);
    if(k>=40.&&k<50.)a=UNITY_SAMPLE_TEX2DARRAY(_YTDetails,float3(a.xy,k-40.)).rgb;
    float rough=.5,metal=0.;
    designFinish(k,0.,0.,0.,1.,n,a,rough,metal);
    float l=dot(n,normalize(float3(-.5,.88,.35)));
    float3 v=normalize(UNITY_MATRIX_V[2].xyz);
    float sheen=pow(saturate(dot(n,normalize(v+float3(-.5,.88,.35)))),20.);
    return float4(saturate(a*(.51+max(l,0.)*.79+.12*n.y)+.12*sheen),1.);
   }
   ENDCG
  }
 }
}
