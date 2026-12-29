// Printed directly on the authored canvas space so the motif follows its frame.
#ifndef YT_GALLERY
#define YT_GALLERY
float edgePrint(float p,float aa){return 1.-smoothstep(-aa,aa,p);}
float3 printLake(float2 uv,float ratio,float seed,float aa){
    float2 t=float2(uv.x*ratio+seed,uv.y);
    float glaze=noise21(t*float2(3.,3.7))*.53+noise21(t*float2(7.,10.))*.25+
                noise21(t*float2(19.,26.))*.15+noise21(t*float2(50.,84.))*.07;
    float scratch=noise21(t*float2(83.,236.))-.5;
    float x=t.x, y=t.y;
    float3 mist=float3(.898,.771,.552),blue=float3(.216,.369,.456);
    float3 shade=float3(.026,.067,.083);
    float3 c=lerp(mist,blue,smoothstep(.36,1.14,y)*(.43+.74*glaze));
    float2 moon=(uv-float2(.68+sin(seed)*.119,.68))*float2(ratio,1.);
    c+=float3(.24,.219,.164)*edgePrint(length(moon)-.065,aa);
    float h=.498+.112*sin(x*4.9)+glaze*.172+scratch*.019;
    c=lerp(c,lerp(mist,blue,.44+glaze*.28),edgePrint(y-h,aa));
    h=.437+.077*sin(6.9*x+1.2)+.122*glaze+scratch*.013;
    c=lerp(c,lerp(blue,shade,.14+.26*glaze),edgePrint(y-h,aa));
    float bank=.332+.045*sin(6.*x)+glaze*.195;
    c=lerp(c,lerp(blue,shade,.51+.32*glaze),edgePrint(y-bank,aa));
    // Water carries horizontal strokes of varnish and the broken shaft of sunlight.
    float streak=noise21(t*float2(16.,173.));
    float3 water=lerp(mist,blue,.29+glaze*.46+scratch*.29);
    water+=float3(.39,.318,.174)*saturate(1.-abs(moon.x)*5.5)*smoothstep(.43,.83,streak);
    c=lerp(c,water,edgePrint(y-.368-.005*scratch,aa));
    float shore=.224+.115*cos(x*4.)+.074*glaze+.037*scratch;
    float3 grove=lerp(shade,float3(.294,.241,.115),saturate((glaze-.24)*1.57+scratch*.54));
    c=lerp(c,grove,edgePrint(y-shore,aa));
    // Tapered cypresses clustered near the foreground, with bronze edge highlights.
    float row=uv.x*ratio*15.5;
    float rnd=hash21(float2(floor(row),seed));
    float r=abs(frac(row)-.5);
    float ay=(y-(.165+.089*cos(x*4.)))/(.16+rnd*.48);
    float crest=.386-.31*ay*ay+(glaze-.5)*.29+scratch*.11;
    float shape=max(r-crest,max(-ay,ay-1.));
    float cluster=saturate(1.28-abs(uv.x-(.25+.11*sin(seed)))*6.2)*.94;
    c=lerp(c,shade*(.34+glaze)+float3(.151,.082,.028)*saturate(1.6*r+scratch),
        edgePrint(shape,aa*10.)*cluster);
    return max(.012,c*(.88+.25*glaze+.138*scratch));
}
float3 printGallery(float2 uv,float ratio,float seed,float aa){
    float2 q=(uv-.5)*float2(ratio,1.);
    if(sin(seed)<0)q.x=-q.x;
    float m=noise21(q*float2(30.,180.)+seed),g=noise21(q*4.+seed);
    float3 chalk=float3(.787,.698,.555),burnt=float3(.552,.145,.052);
    float3 graphite=float3(.029,.037,.038),bronze=float3(.851,.527,.20);
    float3 c=chalk;
    float s=.12*sin(seed);
    float2 b=q-float2(-.147*ratio,.06-s);
    float o=length(float2(b.x,max(0.,b.y)))-min(ratio*.31,.352);
    c=lerp(c,lerp(float3(.285,.202,.151),chalk,.39*g),edgePrint(o,aa));
    float2 sun=q-float2(.142*ratio,.156+s*.448);
    c=lerp(c,burnt,edgePrint(length(sun)-.16,aa));
    float y=q.y+.19-.115*sin(q.x*3.7+seed)-.046*g;
    c=lerp(c,lerp(graphite,bronze,.09),edgePrint(y,aa));
    float2 r=q-float2(.091*ratio,-.224);
    float d=length(float2(r.x,max(0.,r.y)))-.179;
    c=lerp(c,graphite,edgePrint(d,aa));
    c=lerp(c,bronze*(.76+.36*m),edgePrint(abs(length(q-float2(-.047,s))-.327)-.0026,aa));
    c=lerp(c,bronze*(.87+.3*m),edgePrint(abs(d+.047)-.0021,aa)*edgePrint(q.y+.027,aa));
    float lines=abs(frac((q.x+.9)*36.)-.5);
    float lip=saturate(.7-aa*52.);
    c=lerp(c,bronze,lip*edgePrint(lines-.14,aa*28.)*edgePrint(abs(q.x+ratio*.244)-.103,aa)*edgePrint(q.y-.045,aa));
    return c*(.817+.197*m+.222*g);
}
// A small embossed wall panel, deliberately independent of the large landscape
// over the console. The drawing is in object coordinates, including when moved.
float3 cameo(float2 uv,float aa,bool classic){
    float2 p=uv-.5;
    float r=length(p);
    float grain=noise21(uv*157.)-.5;
    float drift=noise21(uv*float2(19,2.7))-.5;
    float3 bronze=float3(.78,.484,.192)*(1.+.38*grain+.17*drift);
    float3 clay=float3(.802,.741,.598)*(.96+.095*drift+.095*grain);
    float3 c=clay;
    if(classic){
        c=lerp(float3(.034,.067,.087),float3(.139,.254,.282),
                      saturate(.8+.23*p.x-r+.27*drift+.17*grain));
        float a=atan2(p.x,p.y+.00002);
        // A fluted border, two gold pinstripes and radial scallops in blue enamel.
        float ridge=.418+.011*cos(a*16.);
        float reeding=pow(saturate(.5+.5*cos(96.*a)),3.);
        c=lerp(c,bronze*(.34+.64*reeding),edgePrint(abs(r-.455)-.019,aa));
        c=lerp(c,bronze,edgePrint(abs(r-ridge)-.0027,aa));
        c=lerp(c,clay,edgePrint(abs(r-.384)-.0017,aa));
        [unroll] for(int j=0;j<3;j++){
            float n=j==0?16.:j==1?12.:8.;
            float t=(frac(a*n/6.2831853+j*.439)-.5)*6.2831853/n;
            float2 v=float2(sin(t),cos(t))*r;
            float tip=.353-float(j)*.085;
            float u=saturate(v.y/tip);
            float rib=pow(abs(sin((u*4.9-.39*abs(v.x)*9.)*3.14159)),9.);
            float halfw=(.047-.006*j)*pow(saturate(4.*u*(1.-u)),.78);
            float d=max(abs(v.x)-halfw,max(-v.y,v.y-tip));
            float3 glaze=lerp(float3(.17,.334,.404),clay,.20+.58*u+.22*j);
            glaze*=.92+.16*(v.x>0?1.:0.)+.15*grain-.065*rib;
            c=lerp(c,glaze,edgePrint(d,aa));
            float vein=max(abs(v.x)-.0016,v.y-.88*tip);
            c=lerp(c,bronze,edgePrint(min(abs(d)-.002,vein),aa));
        }
        c=lerp(c,bronze*(1.-8.*p.y),edgePrint(r-.047,aa));
    }else{
        // Concentric bronze inlay set into an offset, cross-cut stone disk.
        float3 stone=lerp(float3(.105,.084,.071),float3(.032,.032,.031),saturate(r+.3+.22*drift));
        float2 v=float2(.904*p.x+.427*p.y,.904*p.y-.427*p.x);
        float rr=length(v+float2(.065,0));
        c=stone*(1.+.28*grain+.39*drift);
        float stripe=abs(frac((v.y-.193)*39.)-.5);
        float3 cream=clay*(.97+.075*sin(102.*v.x+drift*10.)+.124*drift);
        c=lerp(c,cream,edgePrint(max(rr-.332,-v.x-.069),aa));
        c=lerp(c,float3(.443,.139,.052)*(.87+.22*grain+.31*drift),edgePrint(max(length(v+float2(.065,-.14))-.191,v.x+.065),aa));
        c=lerp(c,bronze,edgePrint(stripe-.105,aa*36.)*edgePrint(max(v.x+.109,rr-.323),aa));
        c=lerp(c,stone,edgePrint(length(v-float2(.079,-.05))-.095,aa));
        float rings=min(abs(rr-.365),abs(rr-.388));
        c=lerp(c,bronze,edgePrint(min(rings-.0021,abs(r-.457)-.0034),aa));
    }
    return c;
}
float3 styledCanvas(float k,float3 local,bool classic){
    float2 uv=artCoordinates(k,local);
    float ratio=k==16.||k==18.?1.:k==25.?.487:k==17.?1.538:k==19.||k==20.?1.86:k==22.?1.15:k==23.||k==24.?2.22:1.38;
    float rim=min(min(uv.x,1.-uv.x),min(uv.y,1.-uv.y));
    float2 q=k==18.?uv:(uv-.055)/.89;
    float aa=max(.00075,min(.025,length(fwidth(q))*.39));
    float3 c=0.;
    if(k==18.){
        c=cameo(q,aa,classic);
    }else{
        float seed=k*4.134;
        c=classic?printLake(q,ratio,seed,aa):printGallery(q,ratio,seed,aa);
        float3 paper=float3(.85,.794,.685);
        float3 frame=lerp(paper,float3(.445,.281,.115),edgePrint(abs(rim-.037)-.002,aa));
        c=lerp(c,frame,edgePrint(rim-.054,aa));
        c*=.905+.19*noise21(uv*386.);
    }
    return c;
}
#endif
