using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using Yunting.Core;

public sealed class Residence
{
    // Files only contain relative scene data. All decompression takes place off the render thread.
    public sealed class Batch
    {
        public string id;
        public bool glass;
        public int vertices,indices;
        public byte[] bytes;
    }
    public sealed class Data
    {
        public string json,design;
        public readonly List<Batch> batches=new List<Batch>();
        public byte[] grove,illumination,horizon;
        public int width,height;
        public WalkField field;
    }
    public static byte[] Unzip(byte[] packed,int length)
    {
        byte[] result=new byte[length];
        using(var stream=new DeflateStream(new MemoryStream(packed,false),CompressionMode.Decompress)){
            for(int n=0;n<length;){
                int r=stream.Read(result,n,length-n);
                if(r<=0)throw new EndOfStreamException("不完整的漫游包");
                n+=r;
            }
        }
        return result;
    }
    public static Data Read(string folder,Action<float> progress)
    {
        var data=new Data();
        data.design=File.ReadAllText(Path.Combine(folder,"design.yt"),Encoding.UTF8);
        using (var file=new BinaryReader(File.OpenRead(Path.Combine(folder,"illumination.yt")))){
            data.width=file.ReadInt32();data.height=file.ReadInt32();
            if(data.width!=8192 || data.height<=0 || data.height>8192)throw new IOException("光照图尺寸不匹配");
            data.illumination=CompactCodec.Light(file.ReadBytes((int)file.BaseStream.Length-8),data.width,data.height);
        }
        data.field=new WalkField(Path.Combine(folder,"paths.yt"));
        data.horizon=Unzip(File.ReadAllBytes(Path.Combine(folder,"ridge.yt")),4096*448*4);
        data.grove=Unzip(File.ReadAllBytes(Path.Combine(folder,"grove.yt")),1536*1536*4);
        using(var r=new BinaryReader(File.OpenRead(Path.Combine(folder,"home.yt")))){
            if(r.ReadInt32()!=0x57593131)throw new IOException("资源格式错误");
            data.json=Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
            int count=0;
            while(true){
                int n=r.ReadByte();
                if(n==0)break;
                var b=new Batch{glass=r.ReadByte()!=0,vertices=r.ReadInt32(),indices=r.ReadInt32()};
                int size=r.ReadInt32();
                if(b.vertices<=0||b.vertices>65535||b.indices<=0||b.indices>60000||size<=0||size>2500000||++count>1600)
                    throw new IOException("网格数据不完整");
                b.id=Encoding.ASCII.GetString(r.ReadBytes(n));
                b.bytes=CompactCodec.Mesh(r.ReadBytes(size),b.vertices,b.indices);
                data.batches.Add(b);
                progress((float)r.BaseStream.Position/r.BaseStream.Length);
            }
        }
        return data;
    }
    static readonly VertexAttributeDescriptor[] Layout={
        new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
        new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm8,4),
        new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.UNorm8,4),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.UNorm8,4)
    };
    public sealed class Panel
    {
        public Door leaf;
        public Transform actor;
        public float target,t;
        public float Level { get {return leaf.floor==1?0:leaf.floor==2?3.6f:6.9f;} }
        public Vector3 ClosedMid {
            get {return new Vector3(leaf.x,Level+1.12f,leaf.z)+Quaternion.Euler(0,leaf.yaw,0)*Vector3.right*(leaf.w*.5f);}
        }
        public Vector3 Mid {get{return actor.TransformPoint(new Vector3(leaf.w*.5f,1.12f,0));}}
        public bool InWay(Vector3 p,float at,float radius)
        {
            if(p.y>Level+leaf.h-.08f||p.y+1.68f<Level+.03f)return false;
            float a=(leaf.yaw+leaf.angle*at)*Mathf.Deg2Rad;
            float u=p.x-leaf.x-leaf.dx*at, v=p.z-leaf.z-leaf.dz*at;
            float c=Mathf.Cos(a),s=Mathf.Sin(a);
            float x=Mathf.Max(0,Mathf.Abs(u*c-v*s-leaf.w*.5f)-leaf.w*.5f);
            float z=Mathf.Max(0,Mathf.Abs(u*s+v*c)-Mathf.Max(.026f,leaf.d*.5f));
            return x*x+z*z<radius*radius;
        }
        public void Set(float value)
        {
            t=value;
            actor.SetPositionAndRotation(new Vector3(leaf.x+leaf.dx*t,Level,leaf.z+leaf.dz*t),
                Quaternion.Euler(0,leaf.yaw+leaf.angle*t,0));
        }
    }
    readonly GameObject root,roofA,roofB,smallLeaves;
    readonly Material stone,glass,sky,tree,leaves;
    readonly Texture2D atlas,horizon;
    readonly Light sun;
    readonly Texture2DArray details;
    readonly Texture2D lightmap;
    public int lightRevision;
    Vector4 lastLights;
    static Texture2D Surface(string id)
    {
        var t=Resources.Load<Texture2D>("YT/Surface/"+id);
        if(!t)throw new System.IO.IOException("缺少材质 "+id);
        return t;
    }
    readonly Dictionary<string,Transform> parent=new Dictionary<string,Transform>();
    public readonly List<Panel> doors=new List<Panel>();
    public readonly WalkField field;
    public int triangleCount,quality;
    public bool covered;
    public InteriorDesign decor;
    public Transform Part(string id){return parent.TryGetValue(id,out var t)?t:null;}
    public Transform World=>root.transform;
    public void Section(float y){stone.SetFloat("_YTCut",y);glass.SetFloat("_YTCut",y);}
    public float night;
    readonly List<MeshRenderer> surfaces=new List<MeshRenderer>();
    readonly List<Mesh> models=new List<Mesh>();
    readonly List<Vector3> corners=new List<Vector3>();
    readonly List<int> tris=new List<int>();
    GameObject Group(string key,string label)
    {
        var go=new GameObject(label);
        go.transform.SetParent(root.transform,false);parent.Add(key,go.transform);return go;
    }
    static Material Create(string name)
    {
        Shader s=Resources.Load<Shader>("YT/"+name);
        if(!s||!s.isSupported)throw new InvalidDataException("显卡不支持材质 "+name);
        return new Material(s);
    }
    public Residence(Data data)
    {
        field=data.field;
        root=new GameObject("云庭  /  山院");
        roofA=Group("roofA","A  ·  露台开敞");
        roofB=Group("roofB","B  ·  屋面延至前柱");roofB.SetActive(false);
        smallLeaves=Group("leaf","林下地被");
        foreach(Door leaf in JsonUtility.FromJson<House>(data.json).doors){
            var panel=new Panel{leaf=leaf,actor=Group(leaf.id,leaf.name).transform};
            panel.Set(0);doors.Add(panel);
        }
        sky=Create("YuntingHills"); RenderSettings.skybox=sky;
        horizon=new Texture2D(4096,448,TextureFormat.RGBA32,true,true){wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
        horizon.SetPixelData(data.horizon,0);horizon.Apply(true,true);data.horizon=null;
        sky.SetTexture("_Ridges",horizon);
        leaves=Create("YuntingLeaves");
        tree=Create("YuntingGrove");atlas=new Texture2D(1536,1536,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
        atlas.SetPixelData(data.grove,0);atlas.Apply(true,true);tree.mainTexture=atlas;data.grove=null;
        stone=Create("YuntingStone");glass=Create("YuntingGlass");
        lightmap=new Texture2D(data.width,data.height,TextureFormat.RGBA32,false,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        lightmap.SetPixelData(data.illumination,0);lightmap.Apply(false,true);data.illumination=null;
        Shader.SetGlobalTexture("_YTRadiance",lightmap);
        Shader.SetGlobalVector("_YTMapScale",new Vector4(1f/data.width,1f/data.height,0,0));
        Shader.SetGlobalTexture("_YTWood",Surface("walnut_veneer_diff_2k"));
        Shader.SetGlobalTexture("_YTWoodN",Surface("walnut_veneer_nor_gl_1k"));
        Shader.SetGlobalTexture("_YTFabric",Surface("rough_linen_diff_1k"));
        Shader.SetGlobalTexture("_YTFabricN",Surface("rough_linen_nor_gl_1k"));
        Shader.SetGlobalTexture("_YTStone",Surface("marble_01_diff_1k"));
        Shader.SetGlobalTexture("_YTPlaster",Surface("beige_wall_001_nor_gl_1k"));
        Shader.SetGlobalTexture("_YTSummer",Surface("39915"));
        Shader.SetGlobalTexture("_YTInk",Surface("36453"));
        Shader.SetGlobalTexture("_YTMedallion",Surface("68291"));
        Shader.SetGlobalTexture("_YTSongbird",Surface("68450"));
        Shader.SetGlobalTexture("_YTRunner",Surface("69921"));
        Shader.SetGlobalTexture("_YTRiver",Surface("931206"));
        Shader.SetGlobalTexture("_YTSky",Surface("kloofendal_48d_partly_cloudy_puresky"));
        // Same order as the Blender side of the wet-clay, fruit and foliage atlas.
        string[] ids={"antique_ceramic_vase_01","ceramic_vase_03","food_pears_asian_01","potted_plant_01_pot","potted_plant_01_leaves","potted_plant_02_pot","potted_plant_02_leaves","pachira_aquatica_01_bark","pachira_aquatica_01_leaves","rock_moss_set_01"};
        var master=Surface(ids[0]+"_diff_1k");
        details=new Texture2DArray(master.width,master.height,ids.Length,master.format,true,false){
            name="原作器物",filterMode=FilterMode.Trilinear,anisoLevel=5,wrapMode=TextureWrapMode.Clamp
        };
        details.Apply(false,true);
        for(int i=0;i<ids.Length;i++){
            var slice=Surface(ids[i]+"_diff_1k");
            if(master.format!=slice.format || master.mipmapCount!=slice.mipmapCount)throw new IOException("贴图格式不一致 "+ids[i]);
            Graphics.CopyTexture(slice,0,details,i);
        }
        Shader.SetGlobalTexture("_YTDetails",details);
        sun=Group("sun","日照").AddComponent<Light>();
        sun.type=LightType.Directional;sun.renderMode=LightRenderMode.ForcePixel;
        sun.shadowBias=.038f;sun.shadowNormalBias=.21f;sun.shadowStrength=1f;
        RenderSettings.sun=sun;
        SetLighting(0f,Vector4.one);
    }
    public void Add(Batch b)
    {
        Transform owner;
        if(!parent.TryGetValue(b.id,out owner))owner=Group(b.id,b.id).transform;
        var go=new GameObject(b.id+(b.glass?"·玻璃":"")+" "+models.Count);
        go.transform.SetParent(owner,false);
        bool foliage=b.id=="leaf"||b.id=="canopy";
        go.layer=b.id=="forest"||b.id=="grove"||foliage||b.id=="coppice"||b.id=="land"?10:b.id=="yard"||b.id.StartsWith("car")||b.id.StartsWith("road")?9:8;
        var m=new Mesh{name=go.name};
        m.SetVertexBufferParams(b.vertices,Layout);
        m.SetVertexBufferData(b.bytes,0,0,b.vertices*28,0,MeshUpdateFlags.DontValidateIndices);
        m.SetIndexBufferParams(b.indices,IndexFormat.UInt16);
        m.SetIndexBufferData(b.bytes,b.vertices*28,0,b.indices*2,MeshUpdateFlags.DontValidateIndices);
        m.subMeshCount=1;
        m.SetSubMesh(0,new SubMeshDescriptor(0,b.indices,MeshTopology.Triangles),MeshUpdateFlags.DontValidateIndices);
        m.RecalculateBounds();
        m.UploadMeshData(false);
        b.bytes=null;
        go.AddComponent<MeshFilter>().sharedMesh=m;
        var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=b.id=="forest"?tree:foliage?leaves:b.glass?glass:stone;
        r.shadowCastingMode=b.glass||foliage?ShadowCastingMode.Off:ShadowCastingMode.On;
        if(b.id.StartsWith("@F/")||b.id.StartsWith("@I/")){
            var look=new MaterialPropertyBlock();look.SetFloat("_YTLook",-2);r.SetPropertyBlock(look);
        }
        r.receiveShadows=!b.glass;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        models.Add(m);surfaces.Add(r);triangleCount+=b.indices/3;
    }
    public void Roof(bool useB){if(covered!=useB)lightRevision++;covered=useB;roofA.SetActive(!useB);roofB.SetActive(useB);}
    public void SetLighting(float dusk,Vector4 lamps)
    {
        if(lamps!=lastLights || (night!=dusk && (dusk==0||dusk==.5f||dusk==1))) lightRevision++;
        lastLights=lamps;night=dusk;
        float gold=Mathf.SmoothStep(0f,1f,1f-Mathf.Abs(2f*dusk-1f));
        dusk=dusk<=.5f?.38f*dusk:.19f+1.62f*(dusk-.5f);
        tree.SetFloat("_YTNight",dusk);leaves.SetFloat("_YTNight",dusk);
        sun.transform.rotation=Quaternion.Euler(Mathf.Lerp(38f+7f*dusk,16.5f,gold),Mathf.Lerp(34f-78f*dusk,26.8f,gold),0);
        Shader.SetGlobalFloat("_YTGold",gold);
        Shader.SetGlobalVector("_YTSunDir",-sun.transform.forward);
        sun.intensity=Mathf.Lerp(1.04f,.40f,dusk);
        sky.SetFloat("_YTNight",dusk);glass.SetFloat("_YTNight",dusk);stone.SetFloat("_YTNight",dusk);
        stone.SetVector("_YTLamps",lamps);glass.SetVector("_YTLamps",lamps);
    }
    public void Finish(int wall,int floor,int wood,int cloth){lightRevision++;stone.SetVector("_YTFinish",new Vector4(wall,floor,wood,cloth));}
    public void Quality(int q)
    {
        quality=q;Shader.SetGlobalFloat("_YTQuality",q);smallLeaves.SetActive(q>0);
        QualitySettings.vSyncCount=0; Application.targetFrameRate=90;
        QualitySettings.shadows=q>0?ShadowQuality.All:ShadowQuality.HardOnly;
        QualitySettings.shadowResolution=q==2?ShadowResolution.VeryHigh:q==1?ShadowResolution.High:ShadowResolution.Medium;
        QualitySettings.shadowCascades=q==2?4:2;QualitySettings.shadowDistance=q==2?53f:q==1?40f:23f;
        QualitySettings.antiAliasing=q==2?4:q==1?2:0;
        QualitySettings.shadowProjection=ShadowProjection.StableFit;
        QualitySettings.shadowCascade4Split=new Vector3(.093f,.23f,.52f);
        sun.shadows=q>0?LightShadows.Soft:LightShadows.Hard;
    }
    // Exact triangle pick for the tape. No colliders need cooking when opening a 3.9 M triangle scene.
    public bool Hit(Ray world,out Vector3 point,float max=90f)
    {
        var hit=Structure(world,out point,out _,max);
        if(decor!=null&&decor.Pick(world,out var at,hit?Vector3.Distance(point,world.origin):max)!=null){
            point=world.GetPoint(at);return true;
        }
        return hit;
    }
    public bool Structure(Ray world,out Vector3 point,out Vector3 normal,float max=90f,float cut=1000,bool mount=false)
    {
        normal=Vector3.zero;bool solid=false;
        float best=max;
        for(int i=0;i<models.Count;i++){
            var surface=surfaces[i]; if(!surface.gameObject.activeInHierarchy||surface.sharedMaterial==tree)continue;
            float t;
            if(!surface.bounds.IntersectRay(world,out t)||t>best)continue;
            var tr=surface.transform;
            var ray=new Ray(tr.InverseTransformPoint(world.origin),tr.InverseTransformDirection(world.direction));
            var m=models[i];m.GetVertices(corners);m.GetTriangles(tris,0);
            for(int j=0;j<tris.Count;j+=3){
                var a=corners[tris[j]];var b=corners[tris[j+1]]-a;var c=corners[tris[j+2]]-a;
                var v=Vector3.Cross(ray.direction,c);
                float det=Vector3.Dot(b,v); if(Mathf.Abs(det)<.00000001f)continue;
                var d=ray.origin-a;
                float p=Vector3.Dot(d,v)/det; if(p<0||p>1)continue;
                var q=Vector3.Cross(d,b);
                float u=Vector3.Dot(ray.direction,q)/det; if(u<0||u+p>1)continue;
                float h=Vector3.Dot(c,q)/det;if(h>.04f&&h<best&&world.GetPoint(h).y<=cut){
                    best=h;
                    solid=!mount||(surface.sharedMaterial==stone&&tr.parent==Part("house"));
                    normal=tr.TransformDirection(Vector3.Cross(b,c)).normalized;
                    if(Vector3.Dot(normal,world.direction)>0)normal=-normal;
                }
            }
        }
        point=world.GetPoint(best);return best<max&&solid;
    }
    public void Dispose()
    {
        RenderSettings.skybox=null;
        if(decor!=null)decor.Dispose();
        foreach(var m in models)UnityEngine.Object.Destroy(m);
        foreach(var o in new UnityEngine.Object[]{stone,glass,sky,details,lightmap,tree,leaves,atlas,horizon,root})UnityEngine.Object.Destroy(o);
    }
}
