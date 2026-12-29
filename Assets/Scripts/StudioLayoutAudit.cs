#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using Yunting.Core;

// Keep the exact placement predicates in Assembly-CSharp. The editor can
// validate plain layout data without instantiating a Residence, camera or mesh.
public sealed partial class InteriorDesign
{
    private InteriorDesign() { }

    public sealed class Audit
    {
        public sealed class Finding
        {
            public string kind, text;
            public Placement subject, other;
            public Door door;
            public float phase;
        }

        readonly InteriorDesign rules = new InteriorDesign();
        public readonly Door[] doors;
        WalkField walkable;
        public Furnishing Model(Placement item) =>
            item!=null && item.key!=null && rules.Spec.TryGetValue(item.key,out var f)?f:null;

        public static Audit Load(string directory)
        {
            string design=File.ReadAllText(Path.Combine(directory,"design.yt"));
            string stock=Path.Combine(directory,"stock.yt");
            using(var r=new BinaryReader(File.OpenRead(Path.Combine(directory,"home.yt")))){
                if(r.ReadInt32()!=0x57593131)throw new InvalidDataException("无法识别 home.yt");
                int size=r.ReadInt32();
                if(size<=0 || size>8*1024*1024 || size>r.BaseStream.Length-8)
                    throw new InvalidDataException("住宅头部数据不完整");
                var meta=JsonUtility.FromJson<House>(Encoding.UTF8.GetString(r.ReadBytes(size)));
                var audit=new Audit(JsonUtility.FromJson<Catalogue>(design),meta.doors,
                    File.Exists(stock)?JsonUtility.FromJson<Stock>(File.ReadAllText(stock)):null);
                audit.walkable=new WalkField(Path.Combine(directory,"paths.yt"));
                return audit;
            }
        }

        public Audit(Catalogue data,Door[] leaves,Stock stock)
        {
            if(data?.items==null || data.items.Length==0 || leaves==null || leaves.Length==0)
                throw new InvalidDataException("家具目录或门扇清单为空");
            doors=leaves;
            foreach(var f in data.items){
                if(string.IsNullOrWhiteSpace(f.id) || f.w<=0 || f.d<=0 || f.h<=0)
                    throw new InvalidDataException("无效的家具尺寸或编号 "+f.id);
                f.cap=12;
                rules.Spec.Add(f.id,f);
            }
            if(stock==null)return;
            foreach(var e in stock.items){
                if(!rules.Spec.TryGetValue(e.id,out var f))continue;
                f.cap=Mathf.Clamp(e.capacity,1,99);
                if(e.support>=0 && e.support<=f.h+.05f)f.support=e.support;
            }
        }

        public Arrangement Original()
        {
            var result=new Arrangement();
            foreach(var f in rules.Spec.Values)
                if(!f.library)result.items.Add(new Placement {id=f.id,key=f.id,parent=f.parent,
                    x=f.x,y=f.y,z=f.z,yaw=f.yaw,style=-1});
            return result;
        }

        public static bool ValidPose(Placement p) =>
            p!=null && p.x>=-6 && p.x<26 && p.y>=-.36f && p.y<=10.4f && p.z>-13 && p.z<15 &&
            Mathf.Abs(p.yaw)<100000 && p.style>=-1 && p.style<=2;

        public List<Finding> Check(Arrangement plan)
        {
            if(plan==null || plan.version!=2 || plan.styles==null || plan.styles.Length!=Rooms.Length ||
               plan.styles.Any(s=>s<0 || s>=Names.Length) || plan.items==null || plan.items.Count>512)
                throw new InvalidDataException("需要 v2 方案、完整房间风格表和最多 512 件物品");
            var result=new List<Finding>();
            var seen=new HashSet<string>(StringComparer.Ordinal);
            var valid=new Dictionary<string,Placement>(StringComparer.Ordinal);
            foreach(var p in plan.items){
                string error=null;
                if(p==null || string.IsNullOrWhiteSpace(p.id) || p.id.Length>80)error="实例编号无效";
                else if(!seen.Add(p.id))error="实例编号重复";
                else if(Model(p)==null)error="目录中找不到原型 "+p.key;
                else if(!ValidPose(p))error="坐标、角度或风格无效";
                if(error!=null)result.Add(new Finding{kind="数据异常",text=error,subject=p});
                else valid.Add(p.id,p);
            }
            var placed=valid.Values.ToArray();
            foreach(var group in placed.GroupBy(p=>rules.Spec[p.key].model)){
                int capacity=rules.Spec.Values.First(f=>f.model==group.Key).cap;
                if(group.Count()>capacity)result.Add(new Finding{kind="库存不足",subject=group.First(),
                    text="已放 "+group.Count()+" 件，可用 "+capacity+" 件"});
            }
            for(int i=0;i<placed.Length;i++){
                var p=placed[i];var f=Model(p);
                float level=Bases[p.Floor];
                if(!string.IsNullOrEmpty(p.parent)){
                    if(!f.Small || !valid.TryGetValue(p.parent,out var host) || host==p ||
                       !string.IsNullOrEmpty(host.parent)|| host.Floor!=p.Floor || Model(host).support<=0)
                        result.Add(new Finding{kind="支撑异常",subject=p,text="支撑物无效或跨层  "+p.parent});
                    else if(!rules.Supported(p,host)){
                        float gap=p.y-rules.PlaneHeight(host,p.P);
                        result.Add(new Finding{kind="支撑异常",subject=p,other=host,
                            text=Mathf.Abs(gap)>.025f?"与台面高差 "+Mathf.RoundToInt(gap*1000)+" mm":"超出台面边缘"});
                    }
                }else if(f.Small){
                    result.Add(new Finding{kind="支撑异常",subject=p,text="摆件未关联台面"});
                }else if(f.Wall){
                    if(p.y<level+.13f || p.y+f.h>level+3.22f)
                        result.Add(new Finding{kind="高度异常",subject=p,text="挂画高度超限"});
                }else if(walkable!=null&&!SafeFloor(p,f,walkable)){
                    result.Add(new Finding{kind="越界",subject=p,text="超出地面或碰到固定构件"});
                }else if(p.y+f.h>level+(p.Floor==0?3.41f:3.22f)){
                    result.Add(new Finding{kind="高度异常",subject=p,text="超过本层净空"});
                }
                if(!f.Rug)foreach(var door in doors){
                    if(door.floor!=p.Floor+1 || p.y>=level+door.h || p.y+f.h<=level)continue;
                    if(DoorSweep.Intersects(door,Foot(p,f),out float t))
                        result.Add(new Finding{kind="门扇干涉",subject=p,door=door,phase=t,
                            text=door.name+"  开度 "+(t*100).ToString("0.0")+"%"});
                }
                for(int j=0;j<i;j++){
                    var q=placed[j];
                    if(p.Floor!=q.Floor || p.id==q.parent || q.id==p.parent)continue;
                    if(Overlap(p,f,q,Model(q)))
                        result.Add(new Finding{kind="家具重叠",subject=p,other=q,text="与 "+Model(q).name+" 重叠"});
                }
            }
            return result;
        }

        public static Vector3 DoorCenter(Door leaf,float t)
        {
            var frame=DoorSweep.At(leaf,t);
            return new Vector3((float)frame.C.X,Bases[leaf.floor-1],(float)frame.C.Z);
        }
    }
}
#endif
