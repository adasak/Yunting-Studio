#ifndef YT_DESIGN
#define YT_DESIGN
#ifdef YT_FINISHES_INCLUDED
#include "Gallery.cginc"
#endif
float4 _YTStyles0,_YTStyles1,_YTStyles2,_YTStyles3;
float _YTLook;
UNITY_DECLARE_TEX2D_NOSAMPLER(_YTFurniture);
float roomStyle(float3 p){
    if(_YTLook>-.5)return _YTLook;
    if(p.y<3.57){
        if(p.x<4.82)return p.z>4.77?_YTStyles0.z:_YTStyles0.y;
        return p.x<9.68&&p.z>6.72?_YTStyles0.x:_YTStyles0.w;
    }
    if(p.y<6.86)return p.z<=4.78?_YTStyles1.z:p.x<4.82?_YTStyles1.x:p.x>6.41&&p.x<9.68&&p.z>6.75?_YTStyles1.y:_YTStyles1.z;
    if(p.z<4.8)return p.x<4.3?_YTStyles2.x:p.x>10.2?_YTStyles2.y:_YTStyles1.w;
    return p.x<4.82?_YTStyles2.z:p.x>6.41&&p.x<9.68&&p.z>6.75?_YTStyles2.w:_YTStyles3.x;
}
void designFinish(float k,float zone,float3 p,float3 q,float inside,float3 n,inout float3 a,inout float rough,inout float metal){
    if(inside<.32||_YTLook< -1.5)return;
    float look=roomStyle(p);
    if(look<.5)return;
    float luma=dot(a,float3(.29,.61,.10));
    bool paris=look<1.5;
    bool arch=_YTLook<-.5;
    #ifdef YT_FINISHES_INCLUDED
    if(k>=16.&&k<=26.){a=styledCanvas(k,q,paris);rough=.79;return;}
    #endif
    if(k==1.||k==2.||zone==3.){
        bool panel=(arch&&abs(n.y)<.72);
        if(paris){
            float3 maple=float3(.94,.81,.63)*(.39+.41*sqrt(luma)+.42*luma);
            float3 honey=float3(.65,.344,.18)*(.175+luma*1.45);
            a=panel?maple:lerp(honey,maple,smoothstep(.31,.55,luma));
            rough=panel?.42:.29;
        }else{
            a=(.21+1.78*luma)*float3(.152,.103,.077)+.078*a;
            rough=.32;
        }
    }else if(zone==1.){
        a=lerp(a,(.32+luma*.48)*(paris?float3(1.08,1.,.885):float3(.855,.82,.784)),.87);
    }else if(zone==2.||k==34.){
        a=paris?a*float3(1.075,1.115,1.157):luma*float3(.56,.548,.517);
        rough=paris?.221:.244;
    }else if(k==4.||k==28.||k==35.||k==30.||zone==4.){
        float3 shell=(paris?float3(.951,.812,.603):float3(.582,.523,.468))*(.15+luma);
        float3 dark=(paris?float3(.144,.285,.366):float3(.349,.124,.049))*(.37+1.66*luma);
        a=lerp(dark,shell,smoothstep(.17,.38,luma));
        if(k==30.)a=(paris?float3(.54,.512,.452):float3(.232,.195,.165))*(.62+min(.7,luma));
    }else if(k==9.){
        a=paris?float3(.733,.475,.236)*(.43+luma):lerp(float3(.085,.065,.059),a,.42);
        rough=paris?.228:.31;
    }else if(k==53.||k==57.||k==64.){
        a=paris?float3(.45,.59,.694)*(.28+luma*1.93):float3(.098,.108,.106)*(.418+luma*2.67);
    }else if(k>=16.&&k<=26.){
        a=paris?lerp(a,float3(.92,.704,.446)*luma,.5):luma*float3(.812,.754,.689);
    }
}
// Three storeys share a world-space contact atlas. Green encodes table-top
// occlusion and blue the support elevation; floor shadows never follow the camera.
float placedShadow(float3 p,float3 n,float inside){
    if(inside<.1||n.y<.4)return 1.;
    float floorIdx=p.y<3.58?0.:p.y<6.88?1.:2.;
    float height=p.y-(floorIdx==0.?0.:floorIdx==1.?3.6:6.9);
    if(height>2.59)return 1.;
    float2 uv=(p.xz+float2(1.,4.))/18.;
    uv.y=(uv.y+floorIdx)/3.;
    float3 occ=UNITY_SAMPLE_TEX2D_SAMPLER(_YTFurniture,_YTInk,uv).rgb;
    float floorAO=occ.x*(1.-smoothstep(.048,.285,height));
    float topAO=occ.y*(1.-smoothstep(.012,.075,abs(occ.z*(255./70.)-height)));
    return 1.-saturate(floorAO+topAO)*.96;
}
#endif
