using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Yunting.Core;
using Object=UnityEngine.Object;

// Authoring data stays immutable. Parent-relative movement is evaluated as a
// rigid delta, so that any layout can be restored without accumulating drift.
[Serializable] public sealed class Furnishing {
    public string id,name,category,model,parent;
    public int floor;
    public float x,y,z,w,d,h,yaw,support;
    public bool round,library;
    [NonSerialized] public string group;
    public string Group=>string.IsNullOrEmpty(group)?category:group;
    public bool Wall=>category=="挂画";
    public bool Small=>category=="摆件";
    public bool Rug=>category=="地毯";
    public Vector3 Origin=>new Vector3(x,y,z);
    [NonSerialized] public int cap=12,preset=-1;
}
[Serializable] public sealed class Arrangement {
    public int version=2;
    public int[] styles=new int[13];
    public List<Placement> items=new List<Placement>();
}
[Serializable] public sealed class Placement {
    public string id,key,parent;
    public float x,y,z,yaw;
    public int style=-1;
    public Vector3 P { get=>new Vector3(x,y,z);set{x=value.x;y=value.y;z=value.z;} }
    public Placement Copy()=> (Placement)MemberwiseClone();
    public int Floor=>y>=6.89f?2:y>=3.59f?1:0;
}
public sealed partial class InteriorDesign {
    [Serializable] public class Catalogue { public Furnishing[] items; }
    [Serializable] public class Override { public string id,category;public int capacity,style;public float support; }
    [Serializable] public class Stock { public Override[] items; }
    readonly Residence house;
    public Arrangement Plan{get;private set;}
    public readonly Dictionary<string,Furnishing> Spec=new Dictionary<string,Furnishing>();
    public readonly List<Furnishing> library=new List<Furnishing>();
    public static readonly string[] Names={"新中式","法式轻奢","现代意式"};
    public static readonly string[] Rooms={"一楼餐厅","一楼客厅","一楼西北卧室","一楼门厅与厨卫","二楼西北卧室","二楼北卧室","二楼回廊与过厅","三楼茶厅","三楼西南卧室","三楼东南卧室","三楼西北卧室","三楼北卧室","三楼过厅与卫浴"};
    public static readonly float[] Bases={0,3.6f,6.9f};
    public static int Room(Vector3 p) {
        if(p.y<3.59f){
            if(p.x<4.82f)return p.z>4.77f?2:1;
            return p.x<9.68f&&p.z>6.72f?0:3;
        }
        if(p.y<6.89f)return p.z<=4.78f?6:p.x<4.82f?4:p.x>6.41f&&p.x<9.68f&&p.z>6.75f?5:6;
        if(p.z<4.8f)return p.x<4.3f?8:p.x>10.2f?9:7;
        return p.x<4.82f?10:p.x>6.41f&&p.x<9.68f&&p.z>6.75f?11:12;
    }
    sealed class Visual {
        public string key;public GameObject node; public MeshRenderer[] surfaces;
    }
    readonly Dictionary<string,Visual> visuals=new Dictionary<string,Visual>();
    readonly List<string> dead=new List<string>();
    readonly Dictionary<string,Placement> index=new Dictionary<string,Placement>();
    readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
    readonly string start;
    public int Count(Furnishing f)=>Plan.items.Count(v=>Spec[v.key].model==f.model);
    public Placement Get(string id)=>!string.IsNullOrEmpty(id)&&index.TryGetValue(id,out var p)?p:null;
    public int Look(Placement p)=>p.style>=0?p.style:Plan.styles[Room(p.P)];
    public static string Prefix(int style)=>style==1?"@F/":style==2?"@I/":"@C/";
    static string Suffix(string id)=>id.StartsWith("@C/")?id.Substring(3):id.Substring(1);
    public InteriorDesign(Residence home,string json) {
        house=home;Plan=new Arrangement();
        var types=new HashSet<string>();
        foreach(var spec in JsonUtility.FromJson<Catalogue>(json).items){
            spec.cap=12;spec.preset=-1;
            var t=home.Part(spec.id);
            if(t==null)throw new InvalidDataException("未载入模型 "+spec.id);
            t.gameObject.SetActive(false);
            Spec.Add(spec.id,spec);
            if(types.Add(spec.model))library.Add(spec);
            if(!spec.library)Plan.items.Add(new Placement{id=spec.id,key=spec.id,x=spec.x,y=spec.y,z=spec.z,yaw=spec.yaw,parent=spec.parent});
            for(int j=0;j<=2;j++){
                foreach(string path in new[]{Prefix(j)+Suffix(spec.id),Prefix(j)+"+"+Suffix(spec.id)}){
                    var variant=home.Part(path); if(variant)variant.gameObject.SetActive(false);
                }
            }
        }
        string stock=Path.Combine(Application.streamingAssetsPath,"stock.yt");
        if(File.Exists(stock)) foreach(var entry in JsonUtility.FromJson<Stock>(File.ReadAllText(stock)).items){
            if(!Spec.TryGetValue(entry.id,out var f))continue;
            f.group=entry.category;f.cap=Mathf.Clamp(entry.capacity,1,99);f.preset=Mathf.Clamp(entry.style,-1,2);
            if(entry.support>=0&&entry.support<=f.h+.05f)f.support=entry.support;
        }
        ReadContours();start=Snapshot(); Sync();
    }
    public string Snapshot()=>JsonUtility.ToJson(Plan);
    public string Factory=>start;
    readonly List<string> undo=new List<string>(),redo=new List<string>();
    public bool CanUndo=>undo.Count!=0;
    public bool CanRedo=>redo.Count!=0;
    public void Commit(string before){
        if(before!=null&&Snapshot()!=before){
            if(undo.Count>=100)undo.RemoveAt(0);
            undo.Add(before);redo.Clear();
        }
        Sync();
    }
    public void Back(bool forward){
        var from=forward?redo:undo;var into=forward?undo:redo;
        if(from.Count==0)return;
        into.Add(Snapshot());Restore(from[from.Count-1]);from.RemoveAt(from.Count-1);
    }
    public void Restore(string state){
        var v=JsonUtility.FromJson<Arrangement>(state);
        if(v==null||v.version!=2||v.styles==null||v.styles.Length!=13||v.styles.Any(s=>s<0||s>2)||v.items==null||v.items.Count>512)
            throw new InvalidDataException("方案文件不兼容");
        var seen=new Dictionary<string,Placement>();
        foreach(var p in v.items){
            if(p==null||string.IsNullOrWhiteSpace(p.id)||p.id.Length>80||seen.ContainsKey(p.id)||!Spec.ContainsKey(p.key)||
            !(p.x>=-6&&p.x<26&&p.y>=-.36f&&p.y<=10.4f&&p.z>-13&&p.z<15&&Mathf.Abs(p.yaw)<100000&&p.style>=-1&&p.style<=2))
                throw new InvalidDataException("方案含无效的家具或坐标");
            seen.Add(p.id,p);
        }
        foreach(var p in v.items){
            if(!string.IsNullOrEmpty(p.parent)&&(!seen.TryGetValue(p.parent,out var seat)||!string.IsNullOrEmpty(seat.parent)||seat==p||Spec[seat.key].support<=0))
                throw new InvalidDataException("摆件缺少支撑面");
        }
        foreach(var g in v.items.GroupBy(p=>Spec[p.key].model))if(g.Count()>library.First(f=>f.model==g.Key).cap)throw new InvalidDataException("家具数量超过库存");
        Plan=v;Sync();
    }
    public void ApplyStyle(int room,int style){
        var before=Snapshot();
        for(int i=0;i<Plan.styles.Length;i++)if(room<0||room==i)Plan.styles[i]=style;
        Commit(before);
    }
    public Placement Spawn(Furnishing f,Vector3 pos,int style=-1){
        if(Plan.items.Count>=512||Count(f)>=f.cap)return null;
        var p=new Placement{id="n"+Guid.NewGuid().ToString("N"),key=f.id,P=pos,yaw=f.yaw,parent="",style=style<0?f.preset:style};
        Plan.items.Add(p);index.Add(p.id,p);
        return p;
    }
    public void Remove(Placement p){
        string was=Snapshot();Plan.items.RemoveAll(a=>a.id==p.id||a.parent==p.id);Commit(was);
    }
    public void Move(Placement p,Vector3 dst,float angle){
        Quaternion spin=Quaternion.Euler(0,Mathf.DeltaAngle(p.yaw,angle),0);
        foreach(var k in Plan.items){
            if(k.parent!=p.id)continue;
            k.P=dst+spin*(k.P-p.P);
            k.yaw=Mathf.Repeat(k.yaw+angle-p.yaw,360);
            Show(k);
        }
        p.P=dst;p.yaw=Mathf.Repeat(angle,360);Show(p);
    }
    public Vector3 Point(Placement p,Vector3 initial){
        var f=Spec[p.key];
        return p.P+Quaternion.Euler(0,p.yaw-f.yaw,0)*(initial-f.Origin);
    }
    public void Sync(){
        index.Clear();masks.Clear();
        foreach(var p in Plan.items)index.Add(p.id,p);
        dead.Clear();foreach(var pair in visuals)if(!index.ContainsKey(pair.Key)){pair.Value.node.SetActive(false);Object.Destroy(pair.Value.node);dead.Add(pair.Key);}
        foreach(string key in dead)visuals.Remove(key);
        for(int s=0;s<3;s++){
            var t=house.Part(Prefix(s)+"fixed");if(t)t.gameObject.SetActive(Plan.styles[0]==s);
            for(int j=0;j<13;j++){var g=house.Part(Prefix(s)+"r"+j);if(g)g.gameObject.SetActive(Plan.styles[j]==s);}
        }
        for(int i=0;i<4;i++){
            var v=Vector4.zero;
            for(int a=0;a<4&&4*i+a<13;a++)v[a]=Plan.styles[4*i+a];
            Shader.SetGlobalVector("_YTStyles"+i,v);
        }
        foreach(var p in Plan.items)Show(p);
        UpdateContacts();house.lightRevision++;
    }
    public void Show(Placement p){
        int style=Look(p);
        var f=Spec[p.key];
        string suffix=Suffix(f.id),path=Prefix(style)+suffix;
        Transform model=style==0?null:house.Part(path);
        bool authored=model!=null;
        Transform extra=house.Part(Prefix(style)+"+"+suffix);
        if(!model)model=house.Part(f.id);
        if(!visuals.TryGetValue(p.id,out var live)||live.key!=path){
            if(live!=null){live.node.SetActive(false);Object.Destroy(live.node);}
            var holder=new GameObject(Title(p));holder.transform.SetParent(house.World,false);
            void Make(Transform t,bool bespoke){
                var part=Object.Instantiate(t.gameObject,holder.transform,false);
                part.SetActive(true);
                props.Clear();props.SetFloat("_YTLook",bespoke?-2:style);
                foreach(var mr in part.GetComponentsInChildren<MeshRenderer>())mr.SetPropertyBlock(props);
            }
            Make(model,authored);
            if(extra)Make(extra,true);
            live=new Visual{node=holder,key=path,surfaces=holder.GetComponentsInChildren<MeshRenderer>()};
            visuals[p.id]=live;
        }
        if(sourceMasks.TryGetValue(path,out var profile)||sourceMasks.TryGetValue(p.key,out profile))masks[p.id]=profile;
        Quaternion q=Quaternion.Euler(0,p.yaw-f.yaw,0);
        live.node.transform.SetPositionAndRotation(p.P-q*f.Origin,q);
    }
    public void Tint(Placement p,Color tint){
        if(p==null||!visuals.TryGetValue(p.id,out var live))return;
        foreach(var r in live.surfaces){r.GetPropertyBlock(props);props.SetVector("_YTTint",tint);r.SetPropertyBlock(props);}
    }
    readonly List<Vector3> meshPoints=new List<Vector3>();
    readonly List<int> meshIndices=new List<int>();
    // Pick the visible surface of each item. Chair arms and the space below
    // a table are intentionally not an opaque box.
    public Placement Pick(Ray world,out float best,float max,int floor=-1){
        best=max;Placement selected=null;
        foreach(var item in Plan.items){
            if(floor>=0&&item.Floor!=floor)continue;
            if(!visuals.TryGetValue(item.id,out var live))continue;
            foreach(var r in live.surfaces) {
                if(!r.bounds.IntersectRay(world,out float t)||t>=best)continue;
                var tr=r.transform;
                Vector3 o=tr.InverseTransformPoint(world.origin),dir=tr.InverseTransformDirection(world.direction);
                Mesh m=r.GetComponent<MeshFilter>().sharedMesh;
                m.GetVertices(meshPoints);m.GetTriangles(meshIndices,0);
                for(int j=0;j<meshIndices.Count;j+=3){
                    Vector3 a=meshPoints[meshIndices[j]],b=meshPoints[meshIndices[j+1]]-a,c=meshPoints[meshIndices[j+2]]-a;
                    Vector3 u=Vector3.Cross(dir,c);float det=Vector3.Dot(b,u);
                    if(Mathf.Abs(det)<1e-9f)continue;
                    Vector3 d=o-a;float v=Vector3.Dot(d,u)/det;if(v<0||v>1)continue;
                    var q=Vector3.Cross(d,b);float w=Vector3.Dot(dir,q)/det;if(w<0||w+v>1)continue;
                    float h=Vector3.Dot(c,q)/det;
                    if(h>.036f&&h<best){best=h;selected=item;}
                }
            }
        }
        return selected;
    }
    const int Edge=384;
    readonly Color32[] pixels=new Color32[Edge*Edge*3];
    Texture2D contact;
    public void UpdateContacts(){
        if(!contact)contact=new Texture2D(Edge,3*Edge,TextureFormat.RGBA32,false,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        Array.Clear(pixels,0,pixels.Length);
        foreach(var p in Plan.items){
            var f=Spec[p.key];if(f.Rug||f.Wall)continue;
            float radius=Mathf.Max(f.w,f.d)*.74f+.32f;
            float k=Edge/18f,x0=(p.x+1)*k,z0=(p.z+4)*k;
            float c=Mathf.Cos(p.yaw*Mathf.Deg2Rad),s=Mathf.Sin(p.yaw*Mathf.Deg2Rad);
            int maxX=Math.Min(Edge-1,(int)(x0+radius*k)),maxZ=Math.Min(Edge-1,(int)(z0+radius*k));
            bool tabletop=!string.IsNullOrEmpty(p.parent);
            bool chair=f.category=="坐具"&&f.w<1;
            for(int j=Math.Max(0,(int)(z0-radius*k));j<=maxZ;j++)
                for(int i=Math.Max(0,(int)(x0-radius*k));i<=maxX;i++){
                    float dx=(i+.5f-x0)/k,dz=(j+.5f-z0)/k;
                    float x=Mathf.Abs(dx*c-dz*s),z=Mathf.Abs(dx*s+dz*c);
                    float sd=f.round?Mathf.Sqrt(x*x+z*z)-f.w*.48f:Mathf.Max(x-.46f*f.w,z-.46f*f.d);
                    float soft=Mathf.Clamp01(.62f-sd*(tabletop?7:2.55f));
                    float dark=soft*(tabletop?.52f:chair?.22f:.44f);
                    if(chair){
                        float lx=x-f.w*.336f,lz=z-f.d*.35f;
                        dark+=.56f*Mathf.Clamp01(1-(lx*lx+lz*lz)*150);
                    }
                    int n=(j+p.Floor*Edge)*Edge+i;
                    byte amount=(byte)(Mathf.Clamp01(dark)*255);
                    if(tabletop){
                        if(amount>pixels[n].g){pixels[n].g=amount;pixels[n].b=(byte)Mathf.Clamp((p.y-Bases[p.Floor])*70f,0,255);}
                    }else if(amount>pixels[n].r)pixels[n].r=amount;
                }
        }
        contact.SetPixels32(pixels);contact.Apply(false,false);
        Shader.SetGlobalTexture("_YTFurniture",contact);
    }
    public void Dispose(){if(contact)Object.Destroy(contact);}
}
