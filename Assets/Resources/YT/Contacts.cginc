// Small-radius obscurance for contact between moving panels, upholstery,
// chair legs and the floor. All distances are in view-space metres.
UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
sampler2D _Contacts;
float4 _Frustum;
float4 _ContactSize;
float _Strength;
float eye(float2 u){
    return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,u));
}
float3 surfaceAt(float2 u){
    float d=eye(u);
    return float3((u*2.-1.)*_Frustum.xy,1.)*d;
}
float3 shorter(float3 a,float3 b){
    return dot(a,a)<dot(b,b)?a:b;
}
float2 screenDepth(float2 uv){
    #if UNITY_UV_STARTS_AT_TOP
        if(_MainTex_TexelSize.y<0)uv.y=1.-uv.y;
    #endif
    return uv;
}
float4 gather(v2f_img i):SV_Target{
    float2 u=screenDepth(i.uv);
    float2 dx=float2(_Frustum.z,0);
    float2 dy=float2(0,_Frustum.w);
    u=(floor(u/_Frustum.zw)+.5)*_Frustum.zw;
    float3 center=surfaceAt(u);
    if(center.z>29.)return float4(0,center.z,0,1);
    float3 x=shorter(surfaceAt(u+dx)-center,center-surfaceAt(u-dx));
    float3 y=shorter(surfaceAt(u+dy)-center,center-surfaceAt(u-dy));
    float3 n=normalize(cross(y,x));
    float radius=min(.49,.16+center.z*.054);
    float scale=min(.42,radius*.50/center.z);
    float2 extent=scale/_Frustum.xy;
    float2 coord=floor(i.uv*_ContactSize.zw);
    float random=frac(52.982*frac(dot(coord,float2(.06711056,.00583715))));
    float th=6.283185*random;
    float2 dir=float2(cos(th),sin(th));
    float integral=0.;
    [unroll]for(int j=0;j<22;j++){
        float t=(j+.55+random*.4)/22.;
        float2 stepV=dir*(extent*t*t+_Frustum.zw*1.48);
        float2 xy=clamp(u+round(stepV/_Frustum.zw)*_Frustum.zw,.0001,.9999);
        float3 delta=surfaceAt(xy)-center;
        float d2=dot(delta,delta)+.00000001;
        float l=rsqrt(d2);
        float proj=max(0.,(dot(n,delta)-(.00017+.00023*center.z))*l-.046);
        float decay=saturate(1.-d2/(radius*radius));
        integral+=proj*decay*decay;
        dir=mul(float2x2(-.737369,-.67549,.67549,-.737369),dir);
    }
    return float4(min(integral/22.,.54),center.z,0,1);
}
float resolveAO(float2 uv){
    if(_Strength<.01)return 1.;
    float2 pivot=tex2D(_Contacts,uv).rg;
    float w=1.9;
    float accum=pivot.x*w;
    [unroll]for(int i=-1;i<=1;i++)
    [unroll]for(int j=-1;j<=1;j++){
        if(i==0&&j==0)continue;
        float2 nearVal=tex2D(_Contacts,uv+float2(i,j)*_ContactSize.xy*1.17).rg;
        float k=exp2(-abs(nearVal.y-pivot.y)/(.018+.013*pivot.y))*(i==0||j==0?1.15:.71);
        accum+=nearVal.x*k;w+=k;
    }
    return max(.36,exp2(-_Strength*accum/w));
}
float luma(half3 c){return dot(c,half3(.298,.587,.115));}
half4 antialias(v2f_img i) : SV_Target{
    float2 u=i.uv;
    float2 delta=abs(_MainTex_TexelSize.xy);
    half3 C=radiance(u);
    half3 tl=radiance(u+delta*float2(-1,-1));
    half3 tr=radiance(u+delta*float2(1,-1));
    half3 bl=radiance(u+delta*float2(-1,1));
    half3 br=radiance(u+delta*float2(1,1));
    float a=luma(tl),b=luma(tr),c=luma(bl),d=luma(br),lum=luma(C);
    float lower=min(lum,min(min(a,b),min(c,d)));
    float upper=max(lum,max(max(a,b),max(c,d)));
    if(upper-lower<max(.016,.102*upper))return half4(C,1);
    float2 dir=float2(c+d-a-b,a+c-b-d);
    float mask=max((a+b+c+d)*.038,.0068);
    dir=clamp(dir/(min(abs(dir.x),abs(dir.y))+mask),-6.0,6.0)*delta;
    half3 A=(radiance(u-dir*.168)+radiance(u+dir*.168))*.5;
    half3 B=A*.5+.25*(radiance(u+dir*.5)+radiance(u-dir*.5));
    float y=luma(B);
    return half4(lerp(C,y<lower||y>upper?A:B,.79),1);
}
