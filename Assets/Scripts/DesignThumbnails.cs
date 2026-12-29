using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class Tour {
    readonly Dictionary<string,Texture2D> samples=new Dictionary<string,Texture2D>();
    Camera previewCamera;
    Material previewMaterial;
    int ShelfLook=>forcedLook>=0?forcedLook:D.Plan.styles[designRoom];
    int VisibleCount=>Mathf.Clamp((int)((W-140)/161),5,12);
    void UpdateSamples(int limit=1){
        if(tool!=1||D==null)return;
        int count=VisibleCount,index=-1;
        foreach(var f in D.library){
            if(category!=0&&groups[category]!=f.Group)continue;
            if(++index<listPage*count)continue;
            if(index>=(listPage+1)*count)break;
            int look=ShelfLook;
            string key=f.id+":"+look;
            if(samples.ContainsKey(key))continue;
            samples.Add(key,Sample(f,look));
            if(--limit==0)return;
        }
    }
    Texture2D Sample(Furnishing f,int look){
        if(!previewCamera){
            var go=new GameObject("家具目录 / 预览相机");
            previewCamera=go.AddComponent<Camera>();
            previewCamera.enabled=false;previewCamera.cullingMask=0;
            previewCamera.orthographic=true;previewCamera.aspect=1;previewCamera.clearFlags=CameraClearFlags.SolidColor;
            previewCamera.backgroundColor=Color.clear;previewCamera.allowHDR=false;
            previewCamera.nearClipPlane=.02f;previewCamera.farClipPlane=50;
            previewCamera.renderingPath=RenderingPath.Forward;
            previewMaterial=new Material(Resources.Load<Shader>("YT/Swatch"));
        }
        var t=previewCamera.transform;
        var spin=Quaternion.Euler(0,-f.yaw,0);
        t.rotation=Quaternion.Euler(f.Rug?53:f.Wall?4:21,f.Wall?170:151,0);
        string suffix=f.id.StartsWith("@C/")?f.id.Substring(3):f.id.Substring(1);
        var alt=look>0?home.Part(InteriorDesign.Prefix(look)+suffix):null;
        var basePart=alt?alt:home.Part(f.id);
        var extra=home.Part(InteriorDesign.Prefix(look)+"+"+suffix);
        Bounds b=default;bool first=true;
        var commands=new CommandBuffer{name="Catalogue"};
        var rt=RenderTexture.GetTemporary(144,144,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);
        var old=RenderTexture.active;
        try{
            void Submit(Transform parent,bool special){
                if(!parent)return;
                var style=new MaterialPropertyBlock();
                style.SetFloat("_YTLook",special?-2:look);
                foreach(var filter in parent.GetComponentsInChildren<MeshFilter>(true)){
                    Mesh m=filter.sharedMesh;
                    var model=Matrix4x4.Rotate(spin)*Matrix4x4.Translate(-f.Origin)*filter.transform.localToWorldMatrix;
                    commands.DrawMesh(m,model,previewMaterial,0,0,style);
                    var bounds=m.bounds;
                    for(int j=0;j<8;j++){
                        var p=bounds.center+Vector3.Scale(bounds.extents,new Vector3((j&1)==0?-1:1,(j&2)==0?-1:1,(j&4)==0?-1:1));
                        var pt=Quaternion.Inverse(t.rotation)*model.MultiplyPoint3x4(p);
                        if(first){b=new Bounds(pt,Vector3.zero);first=false;}else b.Encapsulate(pt);
                    }
                }
            }
            Submit(basePart,alt!=null);Submit(extra,true);
            t.position=t.rotation*(b.center-Vector3.forward*14);
            previewCamera.orthographicSize=Mathf.Max(.03f,Mathf.Max(b.extents.x,b.extents.y))*1.045f;
            previewCamera.targetTexture=rt;previewCamera.aspect=1;
            previewCamera.AddCommandBuffer(CameraEvent.BeforeForwardOpaque,commands);
            previewCamera.Render();
            RenderTexture.active=rt;
            var tex=new Texture2D(144,144,TextureFormat.RGBA32,true,false);
            tex.ReadPixels(new Rect(0,0,144,144),0,0);tex.Apply(true,true);
            return tex;
        }finally{
            previewCamera.RemoveAllCommandBuffers();commands.Release();
            previewCamera.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
        }
    }
    void ClearSamples(){
        foreach(var sample in samples.Values)if(sample)Destroy(sample);
        samples.Clear();if(previewCamera)Destroy(previewCamera.gameObject);if(previewMaterial)Destroy(previewMaterial);
    }
}
