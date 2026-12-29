using System;
using UnityEngine;
using Yunting.Core;

// Placement and walking share the same floor elevations. A rug can lie beneath
// a chair, while two objects on one table compete for the same surface.
public sealed partial class InteriorDesign {
    static Footprint Foot(Placement p,Furnishing f)=>new Footprint(new Planar(p.x,p.z),p.yaw,f.w,f.d,f.h,false);
    static bool Circle(Furnishing f)=>f.round&&Mathf.Abs(f.w-f.d)<.08f;
    static float Distance(Placement a,Placement b)=>Mathf.Sqrt((a.x-b.x)*(a.x-b.x)+(a.z-b.z)*(a.z-b.z));
    public bool Occupied(Vector3 v,float radius=.158f){
        foreach(var p in Plan.items){
            var f=Spec[p.key];
            if(p.y>v.y+1.65f||p.y+f.h<v.y+.2f||f.Wall||f.Rug||!String.IsNullOrEmpty(p.parent))continue;
            if(Mathf.Abs(v.x-p.x)>f.w+f.d+radius||Mathf.Abs(v.z-p.z)>f.w+f.d+radius)continue;
            float x=v.x-p.x,z=v.z-p.z;
            if(masks.TryGetValue(p.id,out var shape)){
                if(shape.Contains(x,z,p.yaw,radius))return true;
                continue;
            }
            if(Circle(f)){
                if(x*x+z*z<Mathf.Pow(.47f*f.w+radius,2))return true;
            }else{
                float r=radius-(f.category=="坐具"?.053f:0);
                if(Foot(p,f).DistanceSquared(new Planar(v.x,v.z))<r*r)return true;
            }
        }
        return false;
    }
    static bool Overlap(Placement a,Furnishing x,Placement b,Furnishing y){
        if(a.y+x.h<=b.y+.005f||b.y+y.h<=a.y+.005f)return false;
        if(x.Rug!=y.Rug)return false;
        if(Circle(x)&&Circle(y))return Distance(a,b)<(x.w+y.w)*.5f-.006f;
        if(Circle(x))return Foot(b,y).DistanceSquared(new Planar(a.x,a.z))<Math.Pow(x.w*.5-.005,2);
        if(Circle(y))return Foot(a,x).DistanceSquared(new Planar(b.x,b.z))<Math.Pow(y.w*.5-.005,2);
        return Foot(a,x).Depth(Foot(b,y))>Footprint.Skin;
    }
    public float PlaneHeight(Placement host,Vector3 pos){
        var h=Spec[host.key];
        return host.y+h.support+(host.key=="@C/table"&&new Vector2(host.x-pos.x,host.z-pos.z).magnitude<.393f?.037f:0f);
    }
    public Placement SurfaceBelow(Ray ray,int floor,out Vector3 at){
        Placement found=null;
        at=Vector3.zero;
        float best=100;
        foreach(var host in Plan.items){
            var spec=Spec[host.key];if(spec.support<=0||host.Floor!=floor||!string.IsNullOrEmpty(host.parent))continue;
            if(!new Plane(Vector3.up,host.P+Vector3.up*spec.support).Raycast(ray,out float d)||d>=best)continue;
            var pt=ray.GetPoint(d);var h=PlaneHeight(host,pt);
            pt=ray.GetPoint((h-ray.origin.y)/ray.direction.y);
            if(Circle(spec)?Vector2.Distance(new Vector2(host.x,host.z),new Vector2(pt.x,pt.z))>spec.w*.5f:Foot(host,spec).DistanceSquared(new Planar(pt.x,pt.z))>.0001)continue;
            best=d;found=host;at=pt;
        }
        return found;
    }
    public bool Supported(Placement p,Placement host){
        var f=Spec[p.key];var h=Spec[host.key];if(h.support<=0||Mathf.Abs(p.y-PlaneHeight(host,p.P))>.025f)return false;
        var a=Foot(p,f);var b=Foot(host,h);
        if(Circle(h)&&Circle(f))return Distance(p,host)+f.w*.5f<=h.w*.5f+.014f;
        if(Circle(h)){
            for(int j=0;j<4;j++)if((a.Corner(j)-b.C).LengthSq>Math.Pow(h.w*.5+.017,2))return false;
            return true;
        }
        var delta=a.C-b.C;
        return Math.Abs(delta.Dot(b.U))+a.Radius(b.U)<=b.A+.012&&Math.Abs(delta.Dot(b.V))+a.Radius(b.V)<=b.B+.012;
    }
    static bool SafeFloor(Placement p,Furnishing f,WalkField field){
        // The placement field is separate from the expanded walking field.
        // Test the plinth footprint rather than soft furnishings and overhanging leaves.
        float y=Bases[p.Floor];
        var rot=Quaternion.Euler(0,p.yaw,0);
        float edge=f.Rug?.065f:f.category=="陈设"?.098f:.054f;
        float ax=Mathf.Max(0,f.w*.5f-edge),az=Mathf.Max(0,f.d*.5f-edge);
        int nx=Mathf.Max(1,Mathf.CeilToInt(ax*6.5f)),nz=Mathf.Max(1,Mathf.CeilToInt(az*6.5f));
        for(int i=-nx;i<=nx;i++)for(int j=-nz;j<=nz;j++){
            float x=i/(float)nx,z=j/(float)nz;
            if(Circle(f)&&x*x+z*z>1.001f)continue;
            var pt=new Vector3(p.x,y,p.z)+rot*new Vector3(ax*x,0,az*z);
            if(!field.Fits(pt,p.Floor))return false;
        }
        return true;
    }
    public Residence.Panel collisionDoor;
    public float collisionPhase;
    public string Conflict(Placement p,bool surface=true,string rigidGroup=null){
        collisionDoor=null;collisionPhase=0;
        var f=Spec[p.key];
        if(!string.IsNullOrEmpty(p.parent)){
            var parent=Get(p.parent);
            if(parent==null||!Supported(p,parent))return "超出台面边缘";
        }else if(f.Small)return "请放到桌面、边几或柜面";
        else if(!f.Wall){
            if(surface&&!SafeFloor(p,f,house.field))return "超出地面或碰到固定构件";
            if(p.y+f.h>Bases[p.Floor]+(p.Floor==0?3.41f:3.22f))return "高度超过本层净空";
        }else if(p.y+f.h>Bases[p.Floor]+3.22f||p.y<Bases[p.Floor]+.13f)return "请调整悬挂高度";
        foreach(var panel in house.doors){
            if(panel.leaf.floor!=p.Floor+1||f.Rug||p.y>panel.Level+panel.leaf.h)continue;
            if((panel.ClosedMid-p.P).sqrMagnitude>36)continue;
            if(DoorSweep.Intersects(panel.leaf,Foot(p,f),out float t)){
                collisionDoor=panel;collisionPhase=t;return "阻挡"+panel.leaf.name+" · 开度 "+Mathf.RoundToInt(t*100)+"%";
            }
        }
        foreach(var other in Plan.items){
            if((rigidGroup!=null&&other.parent==rigidGroup)||p==other||p.id==other.parent||other.id==p.parent||p.Floor!=other.Floor)continue;
            if(Mathf.Abs(p.x-other.x)>5f||Mathf.Abs(p.z-other.z)>5f)continue;
            var spec=Spec[other.key];
            if(Overlap(p,f,other,spec))return "与「"+Title(other)+"」重叠";
        }
        return "";
    }
    public string GroupConflict(Placement p,Vector3 shift=default){
        string result=Conflict(p);
        if(result!=""||Spec[p.key].support<=0)return result;
        foreach(var item in Plan.items){
            if(item.parent!=p.id)continue;
            Vector3 pos=item.P;item.P+=shift;
            result=Conflict(item,true,p.id);
            item.P=pos;
            if(result!="")return Title(item)+" · "+result;
        }
        return "";
    }
    public bool Nearest(Placement p){
        Furnishing f=Spec[p.key];if(f.Wall)return false;
        Vector3 initial=p.P;
        Placement parent=Get(p.parent);
        for(int r=1;r<=25;r++){
            for(int i=0;i<8*r;i++){
                float a=i*(Mathf.PI*.25f/r),radius=r*(parent==null?.1f:.028f);
                p.P=initial+new Vector3(radius*Mathf.Cos(a),0,radius*Mathf.Sin(a));
                if(parent!=null)p.y=PlaneHeight(parent,p.P);
                if(GroupConflict(p,p.P-initial).Length!=0)continue;
                var dest=p.P;p.P=initial;Move(p,dest,p.yaw);return true;
            }
        }
        p.P=initial;return false;
    }
}
