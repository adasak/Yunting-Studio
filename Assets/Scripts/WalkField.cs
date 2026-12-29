using System;
using System.IO;
using UnityEngine;

// Ground sampled at 2 cm indoors, 4 cm on the mountain road. Layers overlap at stair landings.
// Select the closest reachable elevation, so a walk under the upper flight cannot jump to the gallery.
public sealed class WalkField
{
    sealed class Sheet
    {
        readonly float x,z,inv;
        readonly int width,height;
        readonly ushort[] ground;
        public Sheet(BinaryReader r)
        {
            x=r.ReadSingle();z=r.ReadSingle();inv=1/r.ReadSingle();
            width=r.ReadInt32();height=r.ReadInt32();
            if(width<1||height<1||width>4096||height>4096)throw new IOException("地形尺寸无效");
            var bytes=Residence.Unzip(r.ReadBytes(r.ReadInt32()),width*height*2);
            ground=new ushort[width*height];Buffer.BlockCopy(bytes,0,ground,0,bytes.Length);
        }
        public float Sample(float px,float pz)
        {
            int a=Mathf.RoundToInt((px-x)*inv), b=Mathf.RoundToInt((pz-z)*inv);
            if((uint)a>=width||(uint)b>=height)return -999;
            int v=ground[a+b*width];
            return v==0?-999:v*.001f-1;
        }
    }
    readonly Sheet[] sheets=new Sheet[7];
    public WalkField(string file)
    {
        using(var r=new BinaryReader(File.OpenRead(file)))for(int i=0;i<sheets.Length;i++)sheets[i]=new Sheet(r);
    }
    public bool Fits(Vector3 p,int floor)=>Mathf.Abs(sheets[4+floor].Sample(p.x,p.z)-p.y)<.04f;
    public bool Project(ref Vector3 p,float tolerance=.075f)
    {
        float best=tolerance,y=-999;
        for(int i=0;i<4;i++){
            float h=sheets[i].Sample(p.x,p.z);
            if(h<-5)continue;
            float d=Mathf.Abs(p.y-h);
            if(d<=best){best=d;y=h;}
        }
        if(y<-5)return false;
        p.y=y;return true;
    }
    public bool Land(Vector3 p,float radius,out Vector3 result)
    {
        // Snap only to actual floor surfaces with free space at the destination.
        result=p;float best=100000;
        int n=Mathf.CeilToInt(radius*16);
        for(int k=-n;k<=n;k++)for(int j=-n;j<=n;j++){
            Vector3 v=p+new Vector3(k,0,j)/16f;
            if(!Project(ref v,40))continue;
            float cost=(v-p).sqrMagnitude;
            if(cost<best){best=cost;result=v;}
        }
        return best<100000;
    }
}
