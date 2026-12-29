using System;
using UnityEngine;
using UnityEngine.Rendering;

// Forward HDR camera with one local reflection capture and a live, oblique
// projection of the current stone floor. Auxiliary cameras never draw the HUD.
[RequireComponent(typeof(Camera))]
public sealed class InteriorLens:MonoBehaviour
{
    public Residence house;
    public Action<Camera> overlay;
    Camera view,aux;
    Material film;
    RenderTexture cube,floor;
    // Assigned only for F8. A floating-point sum of the eight subpixel samples
    // before FXAA gives fine threads and rails a clean silhouette.
    public RenderTexture photoTarget;
    // Only three local probes are retained. A quick step back through a doorway
    // can reuse the preceding room's six faces until the finish or lighting changes.
    struct Capture
    {
        public RenderTexture image;
        public int room,revision,stamp;
    }
    readonly Capture[] recent=new Capture[3];
    int lastRoom=-400,revision=-1,clock;
    static int aid=Shader.PropertyToID("_YTAux");
    static int pid=Shader.PropertyToID("_YTPlanar");
    static int rid=Shader.PropertyToID("_YTProbe");
    void Awake()
    {
        view=GetComponent<Camera>();
        view.depthTextureMode=DepthTextureMode.Depth;
        film=new Material(Resources.Load<Shader>("YT/InteriorFilm"));
        var go=new GameObject("局部反射采样");
        aux=go.AddComponent<Camera>();aux.enabled=false;
        Shader.SetGlobalFloat(aid,0);
        Shader.SetGlobalFloat(pid,0);
        Shader.SetGlobalFloat(rid,0);
    }
    void OnDestroy()
    {
        if(aux)Destroy(aux.gameObject);
        if(film)Destroy(film);
        for(int i=0;i<recent.Length;i++)Drop(ref recent[i].image);
        cube=null;Drop(ref floor);
    }
    void Drop(ref RenderTexture t){if(t){t.Release();Destroy(t);t=null;}}
    RenderTexture Get(int w,int h,bool isCube)
    {
        var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear){
            dimension=isCube?TextureDimension.Cube:TextureDimension.Tex2D,
            useMipMap=true,autoGenerateMips=false,antiAliasing=1,filterMode=FilterMode.Trilinear,
            wrapMode=TextureWrapMode.Clamp,name=isCube?"室内外环境反射":"地砖倒影"};
        rt.Create();return rt;
    }
    static int Room(Vector3 eye,out Vector3 min,out Vector3 max,out float ground)
    {
        float x=eye.x,y=eye.y,z=eye.z;
        int storey=y<3.55f?0:y<6.85f?1:2;
        ground=storey==0?.005f:storey==1?3.605f:6.905f;
        int bay=x<4.8f?0:x<9.7f?1:2;
        if(x<.08f||x>14.43f||z<0||z>11||y>10.22f||(storey==2&&z<((x<4.4f||x>10.1f)?1.5f:.5f))){
            min=new Vector3(-4,-.3f,-12);max=new Vector3(20,15,14);
            ground=-100;return y>=7?102:x>13?101:x<1?103:z>10?104:100;
        }
        int back=z<4.76f?0:z<6.8f?1:2;
        if(bay==1&&storey==0&&z>4.76f)back=2;
        bool tall=back==0&&storey<2;
        if(tall&&z<3.5f)ground=.005f;
        min=new Vector3(bay==0?.11f:bay==1?4.85f:9.76f,tall?.01f:ground,back==2?6.79f:back==1?4.72f:storey==2?(bay==1?.58f:1.5f):.09f);
        max=new Vector3(bay==0?4.77f:bay==1?9.62f:14.41f,tall?6.62f:ground+(storey==0?3.23f:3.07f),back==2?10.95f:back==1?6.79f:4.67f);
        if(bay==1&&storey==0&&back==2)min.z=4.735f;
        if(back==2&&bay==0)max.x=3.06f;
        if(back==2&&bay==1&&storey>0)min.x=6.68f;
        if(back==2&&bay==2&&storey>0)min.x=12.2f;
        return storey*9+back*3+bay;
    }
    void Probe(int room,Vector3 lo,Vector3 hi)
    {
        bool outside=room>=100;
        int dim=house.quality>1?256:128;
        int slot=0;
        bool reuse=false;
        for(int i=0;i<recent.Length;i++){
            var entry=recent[i];
            if(entry.image && entry.room==room && entry.revision==house.lightRevision && entry.image.width==dim && entry.image.IsCreated()){
                reuse=true;slot=i;break;
            }
            if(entry.stamp<recent[slot].stamp)slot=i;
        }
        if(!recent[slot].image||recent[slot].image.width!=dim){
            Drop(ref recent[slot].image);recent[slot].image=Get(dim,dim,true);
        }
        cube=recent[slot].image;
        Vector3 p=(lo+hi)*.5f;
        p.y=lo.y+Mathf.Min(1.57f,(hi.y-lo.y)*.5f);
        if(room==7)p=new Vector3(7.15f,1.49f,7.74f);
        if(room==8)p=new Vector3(12.54f,1.5f,8.51f);
        if(room==19)p=new Vector3(7.24f,8.4f,3.84f);
        if(room==100)p=new Vector3(7.22f,2.75f,-7.03f);
        if(room==101)p=new Vector3(17.15f,2.58f,-4.31f);
        if(room==102)p=new Vector3(7.25f,9f,-5);
        if(room==103)p=new Vector3(-2.1f,2f,2.3f);
        if(room==104)p=new Vector3(7f,2f,12.5f);
        aux.transform.SetPositionAndRotation(p,Quaternion.identity);
        aux.targetTexture=null;
        aux.ResetWorldToCameraMatrix();aux.ResetProjectionMatrix();
        aux.nearClipPlane=.045f;
        aux.farClipPlane=outside?98:27;
        aux.cullingMask=outside?view.cullingMask:((1<<8)|(1<<9));
        Shader.SetGlobalFloat(aid,2);
        Shader.SetGlobalFloat(rid,0);
        if(reuse||aux.RenderToCubemap(cube)){
            if(!reuse)cube.GenerateMips();
            recent[slot].room=room;
            recent[slot].revision=house.lightRevision;
            recent[slot].stamp=++clock;
            Shader.SetGlobalTexture("_YTEnvironment",cube);
            Shader.SetGlobalVector("_YTRoomLo",lo);Shader.SetGlobalVector("_YTRoomHi",hi);
            Shader.SetGlobalVector("_YTOrigin",p);
            lastRoom=room;revision=house.lightRevision;
        }else{lastRoom=-400;recent[slot].revision=-1;}
    }
    void Configure()
    {
        aux.CopyFrom(view);
        aux.enabled=false;aux.allowMSAA=false;aux.allowHDR=true;
        aux.useOcclusionCulling=false;aux.depthTextureMode=DepthTextureMode.None;
        aux.targetTexture=null;
        aux.ResetCullingMatrix();
    }
    void Floor(float y)
    {
        int w=Mathf.Clamp((view.pixelWidth+1)/2,320,1248),h=Mathf.Clamp((view.pixelHeight+1)/2,180,864);
        if(!floor||floor.width!=w||floor.height!=h){Drop(ref floor);floor=Get(w,h,false);}
        Matrix4x4 reflection=Matrix4x4.identity;
        reflection.m11=-1;reflection.m13=y*2;
        Matrix4x4 world=view.worldToCameraMatrix*reflection;
        var p=reflection.MultiplyPoint(view.transform.position);
        var f=reflection.MultiplyVector(view.transform.forward);
        aux.transform.SetPositionAndRotation(p,Quaternion.LookRotation(f,-reflection.MultiplyVector(view.transform.up)));
        aux.worldToCameraMatrix=world;
        aux.targetTexture=floor;
        aux.farClipPlane=36;
        aux.cullingMask=(1<<8)|(1<<9);
        var c=world.MultiplyPoint(new Vector3(0,y+.008f,0));
        var n=world.MultiplyVector(Vector3.up);
        aux.projectionMatrix=view.CalculateObliqueMatrix(new Vector4(n.x,n.y,n.z,-Vector3.Dot(n,c)));
        bool was=GL.invertCulling;
        Shader.SetGlobalFloat(aid,1);
        try{GL.invertCulling=!was;aux.Render();}
        finally {GL.invertCulling=was;aux.targetTexture=null;}
        floor.GenerateMips();
        Shader.SetGlobalTexture("_YTFloorImage",floor);
        Shader.SetGlobalMatrix("_YTRefVP",GL.GetGPUProjectionMatrix(aux.projectionMatrix,true)*world);
        Shader.SetGlobalFloat("_YTGround",y);
        Shader.SetGlobalFloat(pid,1);
    }
    void OnPreCull()
    {
        Shader.SetGlobalFloat(pid,0);
        if(house==null||house.quality<1){Shader.SetGlobalFloat(rid,0);lastRoom=-400;return;}
        Vector3 p=view.transform.position;
        int room=Room(p,out var lo,out var hi,out float ground);
        try{
            if(lastRoom!=room||revision!=house.lightRevision||!cube||!cube.IsCreated()||cube.width!=(house.quality==2?256:128)){
                Configure();Probe(room,lo,hi);
            }
            Shader.SetGlobalFloat(rid,room==lastRoom?(room>=100?2:1):0);
            if(house.quality==2&&ground>=0&&p.y>ground+.08f&&view.transform.forward.y<.56f){
                Configure();Floor(ground);
            }
        }finally{Shader.SetGlobalFloat(aid,0);}
    }
    void OnRenderImage(RenderTexture source,RenderTexture dest)
    {
        if(!film||house==null)Graphics.Blit(source,dest);
        else {
            var w=Mathf.Max(4,source.width/3);var h=Mathf.Max(4,source.height/3);
            int tw=source.width, th=source.height;
            int sw=house.quality==2?tw:Mathf.Max(2,tw/2),sh=house.quality==2?th:Mathf.Max(2,th/2);
            var ao=RenderTexture.GetTemporary(sw,sh,0,RenderTextureFormat.RGHalf);
            var frame=RenderTexture.GetTemporary(tw,th,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
            var a=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGBHalf);
            var b=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGBHalf);
            var c=RenderTexture.GetTemporary(w/2,h/2,0,RenderTextureFormat.ARGBHalf);
            var d=RenderTexture.GetTemporary(w/2,h/2,0,RenderTextureFormat.ARGBHalf);
            try{
                float tan=Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f);
                film.SetVector("_Frustum",new Vector4(tan*view.aspect,tan,1f/tw,1f/th));
                film.SetVector("_ContactSize",new Vector4(1f/sw,1f/sh,sw,sh));
                film.SetFloat("_Strength",house.quality==0?0:4.65f);
                if(house.quality>0)Graphics.Blit(source,ao,film,3);
                film.SetTexture("_Contacts",ao);
                frame.filterMode=ao.filterMode=a.filterMode=b.filterMode=c.filterMode=d.filterMode=FilterMode.Bilinear;
                Graphics.Blit(source,a,film,0);
                film.SetVector("_Radius",new Vector4(1.32f/w,0,0,0));Graphics.Blit(a,b,film,1);
                film.SetVector("_Radius",new Vector4(0,1.32f/h,0,0));Graphics.Blit(b,a,film,1);
                film.SetVector("_Radius",new Vector4(4.82f/w,0,0,0));Graphics.Blit(a,c,film,1);
                film.SetVector("_Radius",new Vector4(0,4.82f/h,0,0));Graphics.Blit(c,d,film,1);
                film.SetTexture("_Halo",a);film.SetTexture("_Glow",d);
                film.SetFloat("_Evening",house.night);
                Graphics.Blit(source,frame,film,2);
                if(photoTarget)Graphics.Blit(frame,photoTarget,film,5);
                Graphics.Blit(frame,dest,film,4);
            }finally {
                RenderTexture.ReleaseTemporary(ao);RenderTexture.ReleaseTemporary(frame);
                RenderTexture.ReleaseTemporary(a);RenderTexture.ReleaseTemporary(b);
                RenderTexture.ReleaseTemporary(c);RenderTexture.ReleaseTemporary(d);
            }
        }
        Graphics.SetRenderTarget(dest);
        if(overlay!=null)overlay(view);
    }
}
