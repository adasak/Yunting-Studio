#ifndef YT_DINING_INCLUDED
#define YT_DINING_INCLUDED
// Cooked material IDs are local to the first-floor dining room. No auxiliary textures.
float diningMask(float3 p) {
    float3 d=float3(2.418,1.781,2.381)-abs(p-float3(7.25,1.68,8.845));
    return smoothstep(-.045,.081,min(d.x,min(d.y,d.z)));
}
float filteredRib(float coord){
    float fade=1.-smoothstep(.26,.61,fwidth(coord));
    return cos(coord*6.283185)*fade;
}
void diningFinish(float k,float3 p,float2 uv,float3 t,float3 b,
                 inout float3 n,inout float3 a,inout float rough,inout float metal) {
    float3 d=p-float3(7.14970,.792,8.90120);
    float2 v=d.xz;
    float r=length(v);
    if(k>=63.&&k<=65. || k==77. || k==71.){
        // Glaze is denser where the slip meets a change of profile. Oxide speckles
        // are band limited so the bowls retain their highlight as the camera moves.
        float2 st=uv+p.yz*.13;
        float ripple=noise21(st*74.)-.5;
        float patch=noise21(st*23.7+.14*ripple)-.5;
        float hf=1.-smoothstep(.0011,.0039,length(fwidth(st)));
        float fine=noise21(st*410.)-.5;
        float oxide=1.-hf*.31*smoothstep(.304,.413,fine);
        float mild=k==64.?.27:1.;
        a*=lerp(1.,oxide*(1.+.166*patch+.104*ripple+.129*fine*hf),mild);
        float2 grad=tex2D(_YTPlaster,st*2.11).xy*2.-1.;
        n=warp(n,(t*grad.x+b*grad.y)*(.046+.046*hf));
        rough=.153+.042*ripple+.034*patch+.042*hf*fine;
        if(k==65.)rough=.208+.087*ripple;
        if(k==71.){rough=.143;a*=1.14;}
        if(k==77.){
            float h=(p.y-.829)/.255;
            float drip=smoothstep(.22,.96,h+patch*.17+ripple*.063);
            a=lerp(float3(.008,.038,.044),float3(.069,.281,.241),drip)*(.97+.38*patch+.34*ripple)*oxide;
            a*=lerp(1.,1.17,smoothstep(.96,.997,h));
            rough=.176+.040*ripple;
        }
    }else if(k==66.){
        float th=round(atan2(v.y,v.x)*1.273239545)*.78539816;
        float2 q=v-.671*float2(cos(th),sin(th));
        float rho=length(q);
        float twist=atan2(q.y,q.x)*.15915494;
        float rib=filteredRib(322.*rho+twist);
        float weave=filteredRib(twist*92.+.68*rib);
        float fibres=linen(uv*1.36);
        a*=(1.+rib*.146+weave*.076)*(.62+.38*fibres);
        rough=.643+.103*rib;
    }else if(k==4.&&r>1.19&&r<1.58&&p.y>.5&&p.y<.83&&a.b>1.28*a.r){
        // Subdued interlocking silk on the inner faces. Align to each chair.
        float th=round(atan2(v.y,v.x)*1.273239545)*.78539816;
        float2 silkUV=float2(dot(v,float2(-sin(th),cos(th))),p.y-.739);
        float2 q=silkUV*20.;
        float2 stone=abs(frac(q+.5)-.5);
        float ring=abs(length(stone)-.305);
        float other=abs(length(.5-stone)-.305);
        float coverage=1.-smoothstep(.066,.24,length(fwidth(q)));
        float thread=1.-smoothstep(.006,.044,min(ring,other));
        a*=1.+(.31+.093*noise21(silkUV*153.))*thread*coverage;
        float d=abs(length(silkUV)-.031);
        float petal=abs(length(silkUV)-(.017+.006*cos(8.*atan2(silkUV.y,silkUV.x))));
        a+=float3(.26,.118,.021)*coverage*(1.-smoothstep(.0007,.00215,min(petal,d)));
    }else if(k==74.||k==75.||k==76.){
        float2 tc=p.xy*float2(.94,.73)+p.z*.14;
        float2 m=tex2D(_YTFabricN,tc).xy*2.-1.;
        float weft=linen(tc);
        a*=.566+.434*weft;
        n=warp(n,(m.x*t+m.y*b)*1.06);
        if(k==74.) a*=float3(1.046,1.058,1.116);
        if(k==75.){
            float h=abs(frac(p.y*17.)-.5);
            a=lerp(a,float3(.506,.321,.121),.58*(1.-smoothstep(.026,.054,abs(h-.28))));
        }
        rough=.682+.116*m.x;
    }else if(k==78.){
        float grain=noise21(uv*124.);
        a*=float3(.84,1.,.82)*(.75+.38*grain);
        rough=.409+.118*grain;
    }else if(k==1.||k==2.){
        // A softer waxed finish eliminates the hard streak on the lintel.
        float broad=smoothstep(8.94,9.28,p.x);
        float grain=noise21(uv*float2(3.3,1.26)+2.43);
        a*=float3(1.05,1.047,1.)*(.913+.154*grain);
        float rail=1.-smoothstep(.31,.55,p.y);
        rough=max(rough,.306+.148*broad+.02*rail+.046*grain);
        if(p.y>2.42&&p.x>9.25)rough=max(.515,rough);
    }else if(k==31. && r<.914){
        float m;
        float onyx=marble(p.xz*2.91+p.y*.115,m);
        a*=.96*float3(1.,1.014,1.029)*pow(max(onyx,.1),1.42);
        rough=.188+.24*m;
    }else if(k==9.){
        float scuff=noise21(uv*75.)-.5;
        float patina=noise21(uv*9.)-.5;
        a*=1.+.101*scuff+.104*patina;
        rough=clamp(rough+.071*scuff+.071*patina,.195,.48);
    }
}
// Analytic shape of the glowing bulbs on the enamel, glass, and lacquer.
// Select just the nearest pair on the wheel, avoiding eight specular evaluations.
float lanternPin(float3 p,float3 r,float rough){
    float h=2.302-p.y;
    float travel=h/max(.0001,r.y);
    float2 hit=p.xz+travel*r.xz-float2(7.15,8.901);
    float theta=atan2(hit.y,hit.x);
    float phi=(floor(theta*1.273239545)+.5)*.78539816;
    float2 diff=hit-.564*float2(cos(phi),sin(phi));
    float width=.073+rough*rough*travel*1.77;
    float b=dot(diff,diff)/(width*width);
    return smoothstep(.19,.4,r.y)*exp2(-1.8*b)*(.077/width);
}
float3 shadeSilk(float k,float3 p,float nv){
    float h=k==70.?(p.y-2.196)/.215:k==73.?(p.y-1.36)/.716:(p.y-2.276)/.133;
    float core=1.-smoothstep(.12,.608,abs(h-.492));
    float2 st=float2(p.x+.522*p.z,p.y);
    float weave=linen(st*2.86);
    float fibres=filteredRib(p.y*267.+st.x*.496);
    float surface=.897+.094*weave+.032*fibres+.064*(noise21(st*95.)-.5);
    float3 color=lerp(float3(1.36,.641,.242),float3(4.93,3.076,1.37),core);
    if(k==73.)color*=.789;
    if(k==72.)color*=.704;
    return color*surface*(.54+.46*nv);
}
#endif
