using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
public sealed partial class InteriorDesign{
    sealed class Shape{
        public int w,h;public byte[] distances;
        public bool Contains(float x,float z,float yaw,float radius){
            float c=Mathf.Cos(yaw*Mathf.Deg2Rad),s=Mathf.Sin(yaw*Mathf.Deg2Rad);
            int i=Mathf.RoundToInt((x*c-z*s)*50)+w/2;
            int j=Mathf.RoundToInt((z*c+x*s)*50)+h/2;
            return (uint)i<w&&(uint)j<h&&distances[i+j*w]<radius*1000;
        }
    }
    readonly Dictionary<string,Shape> masks=new Dictionary<string,Shape>(),sourceMasks=new Dictionary<string,Shape>();
    void ReadContours(){
        using(var stream=new BinaryReader(File.OpenRead(Path.Combine(Application.streamingAssetsPath,"contours.yt")))){
            int count=stream.ReadInt32();
            if(count<1||count>1024)throw new InvalidDataException();
            for(int j=0;j<count;j++){
                string key=Encoding.ASCII.GetString(stream.ReadBytes(stream.ReadByte()));
                int w=stream.ReadInt32(),h=stream.ReadInt32(),n=stream.ReadInt32();
                if(w<1||h<1||w>1024||h>1024||n<1||n>2000000)throw new InvalidDataException();
                sourceMasks.Add(key,new Shape{w=w,h=h,distances=Residence.Unzip(stream.ReadBytes(n),w*h)});
            }
        }
    }
}
