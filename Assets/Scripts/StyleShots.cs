using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public sealed partial class Tour
{
    void StyleShots(string folder){
        var decor=home.decor;
        string initial=decor.Snapshot();
        try{
            void Frame(string id,Vector3 eye,Vector3 target,float angle,bool large=false){
                cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye,Vector3.up));
                cam.fieldOfView=angle;
                RenderSample(folder,id,large?2560:1600,large?1440:900,true);
            }
            for(int look=0;look<3;look++){
                string id=new[]{"yun","paris","milan"}[look];
                decor.ApplyStyle(-1,look);
                home.SetLighting(.5f,Vector4.one);
                Frame(id+"_gold",new Vector3(5.37f,1.377f,5.724f),new Vector3(7.324f,1.352f,8.67f),64,true);
                home.SetLighting(0f,Vector4.one);
                Frame(id+"_day",new Vector3(7.15f,1.311f,5.111f),new Vector3(7.15f,1.311f,8.87f),62,true);
                Frame(id+"_table",new Vector3(6.284f,1.306f,7.122f),new Vector3(7.15f,1.02f,8.901f),43);
                Frame(id+"_pendant",new Vector3(6.22f,5.38f,4.18f),new Vector3(7.25f,4.96f,2.12f),76);
                Frame(id+"_hall",new Vector3(7.25f,1.35f,.69f),new Vector3(7.25f,3.78f,3.29f),95);
                Frame(id+"_sofa",new Vector3(1.84f,1.41f,3.82f),new Vector3(4.07f,1.01f,2.27f),70);
                Frame(id+"_balcony",new Vector3(8.38f,8.27f,-1.0f),new Vector3(5.53f,7.94f,-.89f),64);
                Frame(id+"_living",new Vector3(2.27f,1.41f,.47f),new Vector3(2.7f,1.45f,3.32f),77);
                Frame(id+"_bed",new Vector3(2.865f,5.01f,5.81f),new Vector3(1.82f,4.891f,9.59f),69);
                Frame(id+"_head",new Vector3(.67f,4.881f,8.49f),new Vector3(2.815f,4.863f,9.614f),68);
                Frame(id+"_tea",new Vector3(7.25f,8.34f,5.93f),new Vector3(7.25f,8.2f,2.65f),68);
                Frame(id+"_kitchen",new Vector3(10.192f,1.491f,7.898f),new Vector3(13.54f,1.1f,9.191f),73);
                Frame(id+"_bath",new Vector3(3.397f,1.49f,10.576f),new Vector3(4.418f,1.184f,9.223f),79);
                Frame(id+"_wc",new Vector3(11.62f,1.45f,6.15f),new Vector3(13.824f,1.14f,5.22f),76);
                Frame(id+"_foyer",new Vector3(7.25f,1.62f,1.2f),new Vector3(7.25f,3.5f,4.3f),86);
                Frame(id+"_porch",new Vector3(7.05f,8.37f,-1.3f),new Vector3(5.43f,7.52f,-1f),76);
                Frame(id+"_stairs",new Vector3(8.24f,1.64f,1.72f),new Vector3(12.13f,2.43f,3.0f),77);
                Frame(id+"_atrium",new Vector3(7.45f,5.15f,4.06f),new Vector3(7.25f,4.27f,2.13f),69);
                Frame(id+"_curve",new Vector3(9.95f,1.62f,2.53f),new Vector3(13.51f,2.86f,2.4f),78);
                Frame(id+"_landing",new Vector3(5.39f,8.51f,5.74f),new Vector3(8.48f,9.2f,5.76f),74);
                home.SetLighting(1f,Vector4.one);
                Frame(id+"_night",new Vector3(7.15f,1.311f,5.111f),new Vector3(7.15f,1.311f,8.87f),62);
                Debug.Log("STUDIO styled "+id);
            }
            foreach(var p in decor.Plan.items){
                string why=decor.Conflict(p);
                if(why!="")Debug.Log("STUDIO check "+p.id+" "+decor.Spec[p.key].name+" "+why);
            }
        }finally{decor.Restore(initial);home.SetLighting(0,Vector4.one);}
    }
}
