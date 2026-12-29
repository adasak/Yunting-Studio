#ifndef YT_REFLECT_INCLUDED
#define YT_REFLECT_INCLUDED
samplerCUBE _YTEnvironment;
sampler2D _YTSky;
float3 _YTRoomLo,_YTRoomHi,_YTOrigin;
float _YTProbe,_YTAux,_YTQuality,_YTGold;
float2 skyUV(float3 d){
    return float2(.5-atan2(d.z,d.x)*.15915494309,1.-acos(clamp(d.y,-1.,1.))*.318309886);
}
float3 skyReflection(float3 r,float blur,float day){
    float3 image=tex2Dlod(_YTSky,float4(skyUV(r),0,blur*6.0+1.0)).rgb;
    float sky=smoothstep(-.046,.165,r.y);
    image=lerp(float3(.063,.084,.047),min(1.3*image,3.6),sky);
    image*=lerp(1.,float3(1.22,.721,.534),_YTGold);
    return lerp(float3(.018,.037,.075)*(.42+sky),image,day);
}
float3 localSpecular(float3 p,float3 r,float rough,float day,float inside)
{
    float3 reflected=0.;
    float3 bd=_YTRoomHi-_YTRoomLo;
    float3 room=saturate((p-_YTRoomLo)/max(bd,.01));
    float3 from=min(p-_YTRoomLo,_YTRoomHi-p);
    float useBox=smoothstep(-.24,.01,min(min(from.x,from.y),from.z));
    if(_YTProbe>.5 && _YTAux<1.5 && (_YTProbe>1.5||useBox>.001)){
        float3 plane=lerp(_YTRoomLo,_YTRoomHi,step(0.,r));
        float3 dist=(plane-p)/(r+float3(.00001,.00001,.00001));
        float t=max(.001,min(dist.x,min(dist.y,dist.z)));
        float3 dir=lerp(r,p+t*r-_YTOrigin,_YTProbe>1.5?0.:useBox);
        float3 env=texCUBElod(_YTEnvironment,float4(dir,clamp(rough*7.5-.55,.12,6.9))).rgb;
        reflected=min(env,6.);
    }
    else if(inside>.55)reflected=float3(.35,.263,.178)*lerp(.52,1.,day)*(.45+.65*saturate(r.y+.45));
    else reflected=skyReflection(r,rough,day);
    return reflected;
}
#endif
