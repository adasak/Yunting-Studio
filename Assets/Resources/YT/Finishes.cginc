#ifndef YT_FINISHES_INCLUDED
#define YT_FINISHES_INCLUDED
sampler2D _YTWood,_YTWoodN,_YTFabric,_YTFabricN,_YTPlaster,_YTStone;
sampler2D _YTSummer,_YTRiver;
UNITY_DECLARE_TEX2D(_YTInk);
UNITY_DECLARE_TEX2D_NOSAMPLER(_YTMedallion);
UNITY_DECLARE_TEX2D_NOSAMPLER(_YTSongbird);
UNITY_DECLARE_TEX2D_NOSAMPLER(_YTRunner);
UNITY_DECLARE_TEX2DARRAY(_YTDetails);
float hash21(float2 p){
    float3 q=frac(p.xyx*float3(.1031,.11369,.13787));q+=dot(q,q.yzx+19.19);
    return frac((q.x+q.y)*q.z);
}
float noise21(float2 p){
    float2 a=floor(p),b=frac(p);b=b*b*(3.-2.*b);
    return lerp(lerp(hash21(a),hash21(a+float2(1,0)),b.x),lerp(hash21(a+float2(0,1)),hash21(a+1.),b.x),b.y);
}
float2 planar(float3 p,float3 n,out float3 t,out float3 b){
    float3 w=abs(n);
    if(w.y>max(w.x,w.z)){t=float3(1,0,0);b=float3(0,0,1);return p.xz;}
    if(w.x>w.z){t=float3(0,0,1);b=float3(0,1,0);return p.zy;}
    t=float3(1,0,0);b=float3(0,1,0);return p.xy;
}
float3 warp(float3 n,float3 d){
    return normalize(n+d-n*dot(n,d));
}
float linen(float2 uv){
    float3 thread=tex2D(_YTFabric,uv).rgb;
    return clamp((thread.g-.412)*2.63+.99,.38,1.72);
}
float marble(float2 p,out float mineral){
    float a=noise21(p*2.37);
    float b=noise21(p*7.15+1.3*a);
    float c=noise21(p*18.15+.91*b);
    float d=noise21(p*55.7+.47*c);
    float2 q=float2(p.x*.75+p.y*.54,p.y*.62-p.x*.41);
    float m=noise21(q*float2(3.55,1.32)+a*.72+b*.24+c*.064+d*.042);
    float x=abs(m-.46);
    float k=1.-smoothstep(.002,.016,x);
    mineral=(a-.49)*.101+(b-.5)*.065+(c-.5)*.048+(d-.5)*.049;
    return 1.+mineral-(.27*k+.12*exp2(-x*31.))*(.22+.78*saturate(2.*b-.7));
}
float border(float2 p,float2 c,float2 r){
    float2 edge=r-abs(p-c);
    float d=min(edge.x,edge.y);
    float feather=clamp(fwidth(d),.0007,.009);
    float a=1.-smoothstep(.031-feather,.031+feather,abs(d-.11));
    float b=1.-smoothstep(.005-feather,.005+feather,abs(d-.169));
    return max(a,b);
}
float engraving(float d,float width,float aa){
    return 1.-smoothstep(width-aa,width+aa,abs(d));
}
// Inlaid threshold. All motifs are cut into a plane, preserving the concrete steps.
void forecourt(float3 p,float grain,float irregular,inout float3 a,inout float r){
    float2 delta=p.xz-float2(7.25,-5.65);
    float2 dist=float2(3.044,2.214)-abs(delta);
    float aa=clamp(length(fwidth(delta))*.53,.0008,.023);
    float d=min(dist.x,dist.y);
    float3 ink=float3(.109,.104,.091)*(.51+grain+.28*irregular);
    float3 light=float3(.648,.59,.473)*(.75+.22*grain);
    float3 tea=float3(.256,.176,.112)*(.73+.53*grain);
    float3 pavement=a;
    if(d>0.){
        float band=engraving(d-.147,.072,aa)+engraving(d-.288,.017,aa);
        pavement=lerp(a,a*float3(.958,.899,.804),.56);
        pavement=lerp(pavement,ink,saturate(band));
        float fine=engraving(d-.141,.006,aa);
        pavement=lerp(pavement,light,fine);
        // Cast stone corner squares with a looped, stepped return.
        float2 q=abs(dist-.543);
        float m=max(q.x,q.y);
        float stroke=engraving(m-.247,.016,aa)+engraving(m-.185,.007,aa);
        pavement=lerp(pavement,ink,saturate(stroke));
        float diamond=engraving(q.x+q.y-.161,.018,aa);
        pavement=lerp(pavement,tea,diamond);
        float radius=length(delta);
        if(radius<1.667){
            float phi=atan2(delta.y,delta.x);
            float angle=abs(frac(phi*1.9098593+.5)-.5)*.523599;
            float r1=radius*cos(angle),r2=radius*sin(angle);
            float leaf=length(float2((r1-.644)*.57,r2))-.157;
            float leaf2=length(float2((r1-.714)*.53,r2))-.119;
            float stroke=engraving(radius-1.194,.038,aa)+engraving(radius-1.093,.013,aa)+engraving(radius-1.277,.012,aa);
            stroke+=engraving(radius-.242,.023,aa)+engraving(radius-.296,.009,aa);
            stroke+=engraving(leaf,.012,aa);
            pavement=lerp(pavement,ink,saturate(stroke)*.86);
            pavement=lerp(pavement,tea,saturate(engraving(leaf2,.012,aa)+engraving(radius-.137,.016,aa))*.84);
            float dotRadius=length(float2(r1-.993,r2));
            pavement=lerp(pavement,tea,1.-smoothstep(.032-aa,.032+aa,dotRadius));
            pavement=lerp(pavement,light,1.-smoothstep(-.058-aa,-.058+aa,leaf2));
        }
        r=lerp(r,.393,saturate(band));
    }
    a=pavement;
}
float2 artCoordinates(float k,float3 p){
    float2 uv=0;
    if(k==16.)uv=(p.zy-float2(8.469,1.056))*float2(.5176,.8278);
    if(k==17.)uv=(p.xy-float2(5.583,.876))/float2(3.334,2.166);
    if(k==18.)uv=(p.xy-float2(1.586,1.179))/1.7;
    if(k==19.)uv=(p.xy-float2(1.15,4.503))/float2(2.694,1.435);
    if(k==20.)uv=(p.zy-float2(7.733,4.689))/float2(1.714,.932);
    float level=p.y>7.?6.9:p.y>4.?3.6:0.;
    if(k==21.)uv=(p.zy-float2(9.067,1.581+level))/float2(1.226,.824);
    if(k==22.)uv=(p.zy-float2(9.429,1.581+level))/float2(.948,.824);
    if(k==23.)uv=(p.zy-float2(2.203,8.481))/float2(1.844,.824);
    if(k==24.)uv=(p.zy-float2(2.215,8.481))/float2(1.844,.824);
    if(k==25.)uv=(p.xy-float2(12.304,7.741))/float2(.618,1.271);
    if(k==26.)uv=(p.zy-float2(1.75,8.193))/float2(1.576,1.166);
    if(k==21.||k==24.)uv.x=1.-uv.x;
    return uv;
}
float3 painting(float k,float3 p){
    float2 uv=artCoordinates(k,p);
    float inset=min(min(uv.x,1.-uv.x),min(uv.y,1.-uv.y));
    uv=saturate((uv-.044)*1.0965);
    float3 silk=float3(.832,.749,.619);
    float3 ink;
    if(k==18.){
        // The round mount exposes the flowering branch and the long-tailed bird.
        float2 u=saturate((p.xy-float2(2.436,2.029))*float2(.273,.463)+float2(.675,.543));
        float3 raw=UNITY_SAMPLE_TEX2D_SAMPLER(_YTSongbird,_YTInk,float2(u.y,1.-u.x)).rgb;
        ink=raw*float3(1.47,1.84,2.44)+float3(.026,.017,.011);
    }else if(k==25.||k==22.||k==26.){
        float2 u=float2(.146+.69*uv.x,k==25.?.09+.81*uv.y:k==22.?.175+.246*uv.y:.36+.332*uv.y);
        float g=UNITY_SAMPLE_TEX2D(_YTInk,u).r;
        ink=lerp(float3(.021,.021,.018),silk,smoothstep(.217,.603,g));
    }else if(k==19.||k==21.||k==24.){
        float2 u=float2((k==19.?.248:k==21.?.493:.658)+uv.x*(k==19.?.214:.165),.193+.591*uv.y);
        float g=tex2D(_YTRiver,u).g;
        ink=lerp(float3(.022,.023,.019),silk,smoothstep(.036,.838,g));
    }else{
        float2 u=uv*float2(k==16.?.77:.935,.912)+float2(k==16.?.08:.032,.043);
        float3 raw=tex2D(_YTSummer,u).rgb;
        float a=smoothstep(.035,.307,raw.r);
        ink=lerp(float3(.028,.038,.041),float3(.857,.768,.621),a);
        ink*=1.+.12*(raw.r-raw.g);
    }
    float rim=1.-smoothstep(.001,.004,abs(inset-.031));
    if(k!=18.)ink=lerp(silk*(1.-rim*.49),ink,smoothstep(.042,.046,inset));
    return ink*lerp(1.,linen(p.xy+p.z*.81),.18);
}
#include "Dining.cginc"
void finishSurface(float k,float z,float3 p,float3 local,float inside,inout float3 n,inout float3 a,inout float rough,inout float metal){
    float3 t,b;
    float3 ln=mul(n,(float3x3)unity_ObjectToWorld);
    float2 uv=planar(local,ln,t,b);
    t=mul((float3x3)unity_ObjectToWorld,t);b=mul((float3x3)unity_ObjectToWorld,b);
    float2 grain=uv;
    float2 ss=uv*1.73;
    float3 q=abs(n);
    float2 fine=uv*1.91;
    float3 extra;
    if(k>=40.&&k<50.){
        float3 source=UNITY_SAMPLE_TEX2DARRAY(_YTDetails,float3(a.xy,k-40.)).rgb;
        a=source;
        metal=0.;rough=.61;
        if(k==40.){a*=float3(.9,1.,1.156);rough=.184;}
        if(k==41.){a*=.86;rough=.227;}
        if(k==42.){a*=1.21;rough=.458;}
        if(k==43.||k==45.){a=lerp(a,dot(a,float3(.31,.55,.14)).xxx,.62)*1.32;rough=.494;}
        if(k==44.||k==46.||k==48.){a*=float3(.94,1.19,1.1);rough=.657;}
        if(k==49.)rough=.798;
    }else if(k==1.||k==2.){
        bool horizontal=k==2.||q.y>.72;
        bool bark=inside<.4&&rough>.78;
        if(bark){
            float ridges=noise21(float2(uv.x*85.+1.1*noise21(uv*4.65),uv.y*12.));
            a*=(.543+.805*ridges)*(.764+.451*noise21(uv*54.5));
            float2 stroke=tex2D(_YTPlaster,uv*float2(8.24,3.4)).xy*2.-1.;
            n=warp(n,(t*stroke.x+b*stroke.y)*1.83);
            rough=.833;
            return;
        }
        if(horizontal)grain=uv.yx;
        grain=grain*float2(.82,.46)+float2(.145,.81)+dot(local,cross(mul(t,(float3x3)unity_ObjectToWorld),mul(b,(float3x3)unity_ObjectToWorld)))*.257;
        float3 g=tex2D(_YTWood,grain).rgb;
        float2 dn=tex2D(_YTWoodN,grain).xy*2.-1.;
        float values=clamp(.994+(g.g-.142)*9.31,.47,1.63);
        float pores=tex2D(_YTWood,grain*float2(2.84,1.21)).r;
        a*=float3(.675,.638,.599)*values*clamp(1.+(pores-.254)*1.17,.805,1.2);
        n=warp(n,(horizontal?(b*dn.x+t*dn.y):(t*dn.x+b*dn.y))*.72);
        float alias=saturate(47.*length(fwidth(grain)));
        rough=clamp(rough*.87+(values-1.)*.087+.055*alias,.308,.59);
    }else if(k==4.||k==28.||k==30.||k==35.||k==36.||k==52.||k==55.||k==56.){
        float2 u=(uv+dot(local,float3(.053,.017,.031)))*float2(.927,.796);
        if(k==30.)u*=.63;
        float w=linen(u);
        float2 dn=tex2D(_YTFabricN,u).xy*2.-1.;
        n=warp(n,(dn.x*t+dn.y*b)*.95);
        a*=w*(.895+.196*noise21(uv*8.))*(.924+.152*noise21(uv*143.));
        rough=.775;
        if(k==35.){
            float pebble=.36*noise21(uv*641.)+.39*noise21(uv*225.)+.25*noise21(uv*75.);
            a=float3(.133,.061,.031)*(.77+.16*w+.189*pebble);
            n=warp(n,(t*dn.x+b*dn.y)*.19);
            rough=.294+.187*pebble;
        }
        if(k==28.){
            float2 mid=p.z<2.?float2(1.685,.667):float2(3.147,.695);
            float2 size=p.z<2.?float2(.453,.394):float2(.553,.45);
            float2 map=.5+(p.zy-mid)/size*float2(.842,.815);
            map+=.02*sin(float2(17.,12.)*p.yz)+.018*n.zy;
            float3 print=UNITY_SAMPLE_TEX2D_SAMPLER(_YTMedallion,_YTInk,clamp(map,.084,.916)).rgb;
            a=lerp(a*.7,print*float3(1.39,1.36,.958)*(.68+.32*w),.92);
            rough=.58;
        }
        if(k==55.){
            float2 map=float2((p.z-1.86)*1.12,(p.y-.48)*1.91);
            float3 stitch=UNITY_SAMPLE_TEX2D_SAMPLER(_YTRunner,_YTInk,clamp(map,.06,.94)).rgb;
            float motif=saturate((stitch.r-.056)*6.7)*smoothstep(.56,.686,p.y)*(1.-smoothstep(.84,.901,p.y));
            float weave=.5+.5*cos((p.z+.07*p.y)*781.)*saturate(1.-173.*fwidth(p.z));
            a=(a*1.17+motif*float3(.132,.063,.018))*(.9+.175*weave);
            rough=.87;
        }
        if(k==56.){
            float2 radial=p.xz-float2(7.1497,8.9012);
            float theta=round(atan2(radial.y,radial.x)*1.273239545)*.78539816;
            float2 back=float2(dot(radial,float2(-sin(theta),cos(theta))),p.y-.748);
            float2 st=back/float2(.394,.186)+.5;
            float3 detail=UNITY_SAMPLE_TEX2D_SAMPLER(_YTSongbird,_YTInk,float2(.227+.635*st.y,.424-.38*st.x)).rgb;
            float fade=1.-smoothstep(.359,.463,max(abs(st.x-.5),abs(st.y-.5)));
            a=lerp(a,detail*float3(1.24,1.63,2.03)*w,.62*fade);
        }
        if(k==52.){
            float center=p.z>6.?(p.x<5.?1.246:8.454):(p.x<5.?1.916:12.584);
            float lengthwise=p.z>6.?(p.x<5.?(p.z-9.677)*.524:(p.z-9.904)*.534):(p.z-3.125)*.473;
            float2 map=float2(lengthwise+.5,(p.x-center)*1.74+.5);
            float3 print=UNITY_SAMPLE_TEX2D_SAMPLER(_YTRunner,_YTInk,clamp(map,.044,.956)).rgb;
            float3 thread=print*float3(1.43,1.66,1.61)*(.55+.45*w);
            a=lerp(a*.62,thread,.87);
            rough=.544+.128*w;
        }
        if(k==30.){
            float2 f=p.xz-float2(2.54,2.405);
            float2 box=abs(f)/float2(1.657,1.795);
            float edge=max(box.x,box.y);
            if(p.y<.05&&edge<1.01){
                float3 tuft=UNITY_SAMPLE_TEX2D_SAMPLER(_YTMedallion,_YTInk,.5+f*float2(.261,.241)).rgb;
                float motif=smoothstep(.062,.271,tuft.r);
                float trim=1.-smoothstep(.002,.005,min(abs(edge-.915),abs(edge-.981)));
                float2 dither=uv*4.31;
                a*=float3(.927,.86,.785)*(.94+.12*noise21(dither))*(1.-.375*motif-.43*trim);
            }
            a*=.824+.35*noise21(uv*83.3);
        }
    }else if(k>=16.&&k<=26.){a=painting(k,p);rough=.82;metal=0;}
    else if(k==27.){
        float fleck=noise21(uv*67.2);
        float cloud=noise21(uv*19.+.56*fleck);
        float brush=smoothstep(.4,.7,cloud+.11*sin(uv.y*53.+fleck*3.));
        a=lerp(float3(.03,.102,.162),float3(.598,.721,.686),brush);
        rough=.193;metal=.068;
    }else if(k==29.){a=float3(.006,.007,.008);rough=.107;metal=.16;}
    else if(k==3.||k==31.||k==34.||z==2.){
        bool stone=k==34.||k==31.||z==2.||rough<.51;
        float mineral=0.;
        float2 d=tex2D(_YTPlaster,uv*1.08).xy*2.-1.;
        if(stone){
            float m=marble(uv*.65,mineral);
            a*=m;
            if(k==34.){
                a=lerp(a,float3(.524,.468,.394)*m,.716);
                rough=.213+mineral*.27;
                if(p.y<.013&&q.y>.9){
                    float band=max(border(p.xz,float2(7.25,8.89),float2(2.29,2.045)),border(p.xz,float2(7.25,2.515),float2(2.26,1.952)));
                    band=max(band,border(p.xz,float2(2.455,2.39),float2(2.19,2.155)));
                    a=lerp(a,float3(.114,.067,.042)*pow(max(m,.01),3.),band);
                }
            }else if(k==31.){a*=m*m;rough=.217+mineral*.31;}
            n=warp(n,(d.x*t+d.y*b)*.068);
        }else{
            float f=noise21(uv*26.)-.5;
            float linenWeave=linen(uv*.93);
            a*=(1.+.068*f)*lerp(1.,linenWeave,.391);
            rough=.715;
            n=warp(n,(d.x*t+d.y*b)*.395);
        }
        if(z==2.&&_YTFinish.y>.5){
            if(_YTFinish.y<1.5){
                float strip=floor(uv.x*5.4);
                float2 cell=float2(uv.x*5.4,uv.y*.68+hash21(strip.xx));
                float gap=1.-smoothstep(.0,.014,min(abs(frac(cell.x+.5)-.5),abs(frac(cell.y+.5)-.5)*5.));
                a=float3(.42,.24,.111)*(.72+.36*hash21(floor(cell)))*(1.-.42*gap)*(.31+tex2D(_YTWood,uv*.7).g*4.8);
                rough=.405;
            }else{a*=float3(.32,.36,.41);rough=.39;}
        }
    }else if(k==5.||k==32.||k==33.||k==11.){
        float2 tc=uv*.294;
        float grain=tex2D(_YTStone,tc).g;
        float2 detail=tex2D(_YTPlaster,uv*1.6).xy*2.-1.;
        float surface=noise21(uv*.83)+.59*noise21(uv*4.31)+.36*noise21(uv*15.26);
        if(k==32.){
            a*=float3(.942,.952,.971)*(.81+.19*surface)*(.76+.66*grain);
            float2 tile=uv*float2(.321,.338);
            float joint=1.-smoothstep(.096,.425,surface);
            float weather=1.-smoothstep(.07,.87,abs(p.z+1.044));
            float bed=1.-smoothstep(1.39,2.1,min(abs(p.x-1.31),abs(p.x-13.23)));
            a*=(.916+.156*noise21(tile))*(1.-.164*joint)*(1.-.214*weather*bed);
            a*=lerp(.783+.449*noise21(uv*137.),1.,smoothstep(.002,.024,length(fwidth(uv))));
            rough=.517+.123*grain+.115*joint;
            if(q.y>.94)forecourt(p,grain,surface,a,rough);
        }else if(k==33.){
            float2 g=uv*float2(1.03,2.63);
            g.x+=.5*fmod(floor(g.y),2.);
            float2 s=abs(frac(g)-.5);
            float seam=smoothstep(.486,.5,max(s.x,s.y));
            a*=(.813+.187*hash21(floor(g))+.153*(surface-.5))*(1.-.45*seam);
        }else if(k==11.){
            float moss=noise21(p.xz*3.87),fine=noise21(p.xz*67.58);
            a=lerp(a,lerp(float3(.066,.075,.034),float3(.112,.18,.057),moss),.56);
            a*=(.44+.46*surface+.49*grain)*(.51+.83*fine+.219*noise21(p.xz*14.5));
        }else{
            a*=(.69+.31*surface)*(.69+.86*grain);
            if(k==5.&&p.x>20.75){
                float granules=lerp(noise21(uv*90.),.51,smoothstep(.008,.055,length(fwidth(uv))));
                a*=float3(.79,.815,.84)*(.727+.43*granules+.165*noise21(p.xz*8.7));
            }
        }
        n=warp(n,(t*detail.x+b*detail.y)*.87);
    }else if(k==7.){
        a*=float3(.84,.954,.781)*(.67+.33*noise21(p.xz*.755)+.44*noise21(uv*16.));
        rough=.627;
    }else if(k==53.||k==57.){
        float grain=noise21(uv*48.);
        float glaze=noise21(uv*14.6+grain*.23);
        if(k==53.){
            float v=smoothstep(.816,1.121,p.y);
            a=lerp(float3(.012,.044,.056),float3(.248,.406,.355),v);
            a*=.69+.442*glaze+.25*grain;
            rough=.169+.064*glaze;
            metal=.044;
        }else{
            float lip=smoothstep(.868,.872,p.y);
            float ring=1.-smoothstep(.0007,.002,abs(p.y-.862));
            a=lerp(a*float3(.838,1.06,.958)*(.798+.299*glaze),float3(.693,.352,.106),max(ring,lip));
            metal=.46*max(ring,lip);
            rough=.137+.063*grain;
        }
    }else if(k==51.){
        a*=.852+.25*noise21(p.xy*61.+p.z*39.);
        rough=.664;
    }else if(k==38.){a*=.826+.3*noise21(uv*float2(121.,5.2));rough=.511;}
    else if(k==8.){
        a*=.71+.28*noise21(p.xz*19.);
        rough=.28;
    }else if(k==9.){rough=clamp(rough*.864,.222,.52);metal=max(metal,.474);}
    else if(k==13.){rough=.146;}
    else if(k==14.){rough=.048;}
    if(diningMask(p)>.001)diningFinish(k,p,uv,t,b,n,a,rough,metal);
    if(z==1.&&_YTFinish.x>.5)a*=(_YTFinish.x<1.5?float3(1.05,.87,.69):float3(.73,.87,.985));
    if(z==3.&&_YTFinish.z>.5)a=_YTFinish.z<1.5?lerp(a,sqrt(a)*float3(1.17,1.06,.96),.87):a*float3(.36,.38,.41);
    if(z==4.&&_YTFinish.w>.5)a=dot(a,float3(.32,.52,.16))*(_YTFinish.w<1.5?float3(.48,.92,.86):float3(1.23,.56,.32));
}
#endif
