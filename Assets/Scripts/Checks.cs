using UnityEngine;
using System;
using System.IO;
using System.Collections;
public sealed partial class Tour
{
    void RenderSample(string folder,string name,int w=1024,int h=576,bool photograph=false)
    {
        var before=RenderTexture.active;
        var previous=cam.targetTexture;
        var rig=cam.GetComponent<InteriorLens>();
        bool supersample=photograph && home.quality==2 && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf);
        var output=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,home.quality==2?4:home.quality==1?2:1);
        RenderTexture sum=null,resolved=null;
        Texture2D shot=null;
        try{
            cam.targetTexture=output;
            if(supersample){
                sum=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
                resolved=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                RenderTexture.active=sum;
                GL.Clear(false,true,Color.clear);
                RenderTexture.active=before;
                rig.photoTarget=sum;
                // Symmetric 8-rook pattern. No change in simulation time between rays.
                var projection=cam.projectionMatrix;
                for(int i=0;i<8;i++){
                    var p=projection;
                    p.m02+=((i-3.5f)*.25f)/w;
                    p.m12+=(((i*3+1)%8-3.5f)*.25f)/h;
                    cam.projectionMatrix=p;
                    cam.Render();
                }
                Graphics.Blit(sum,resolved);
                RenderTexture.active=resolved;
            }else{
                cam.Render();RenderTexture.active=output;
            }
            shot=new Texture2D(w,h,TextureFormat.RGB24,false);
            shot.ReadPixels(new Rect(0,0,w,h),0,0,false);
            if(diagnostic){
                int low=255,high=0;
                for(int y=10;y<h;y+=16)for(int x=10;x<w;x+=16){
                    int gray=(int)(shot.GetPixel(x,y).grayscale*255);
                    if(gray<low)low=gray;
                    if(gray>high)high=gray;
                }
                if(high-low<45)throw new Exception("Low picture contrast "+name+" range="+low+".."+high);
            }
            File.WriteAllBytes(Path.Combine(folder,name+".png"),shot.EncodeToPNG());
        }finally{
            if(shot)Destroy(shot);
            rig.photoTarget=null;
            cam.targetTexture=previous;
            if(supersample)cam.ResetProjectionMatrix();
            RenderTexture.active=before;
            if(resolved)RenderTexture.ReleaseTemporary(resolved);
            if(sum)RenderTexture.ReleaseTemporary(sum);
            RenderTexture.ReleaseTemporary(output);
        }
    }
    int CheckDoorways()
    {
        foreach(var d in home.doors){d.Set(1);d.target=1;}
        int ok=0;
        foreach(var d in home.doors){
            bool found=false;
            var right=Quaternion.Euler(0,d.leaf.yaw,0)*Vector3.right;
            var axis=Vector3.Cross(right,Vector3.up);
            Vector3 center=d.ClosedMid-1.12f*Vector3.up;
            for(int j=0;j<17&&!found;j++){
                int k=(j%2==1?1:-1)*((j+1)/2);
                var start=center+right*(k*.03f);
                bool able=true;
                for(int i=-18;i<=18;i++){
                    var p=start+axis*(i*.02f);
                    if(!home.field.Project(ref p)||Blocked(p)){able=false;break;}
                }
                if(able){found=true;ok++;}
            }
            if(!found)Debug.LogWarning("PASSAGE "+d.leaf.id+" "+d.leaf.name+" "+center.ToString("F3"));
        }
        Debug.Log("WALK passable door panels "+ok+"/"+home.doors.Count);
        foreach(var d in home.doors){d.Set(0);d.target=0;}
        return 22-ok;
    }
    // Walk around the pulled-out chairs with the same collision field and door
    // selection as a person using WASD and E. Check both directions, without flying.
    void CheckDiningPath()
    {
        void Reach(float x,float z){
            Vector2 remaining=new Vector2(x-feet.x,z-feet.z);
            for(int j=0;j<300&&remaining.magnitude>.008f;j++){
                Walk(Vector2.ClampMagnitude(remaining,.017f));
                remaining=new Vector2(x-feet.x,z-feet.z);
            }
            if(remaining.magnitude>.018f)throw new Exception("Dining route blocked "+feet.ToString("F3")+" heading for "+x+", "+z);
        }
        Go(6,false);
        Reach(7.15f,6.63f);
        Reach(8.73f,6.63f);
        Reach(8.73f,8.135f);
        Reach(9.07f,8.135f);
        Reach(9.07f,9.247f);
        heading=90;tilt=14;Aim();FindActions();
        if(doorIndex<0||home.doors[doorIndex].leaf.id!="d07")throw new Exception("Dining door missed");
        var leaf=home.doors[doorIndex];
        Interact();
        for(int i=0;i<41;i++)TickDoors(1f/60);
        if(leaf.t<.999f)throw new Exception("Dining door did not slide open");
        Reach(10.61f,9.247f);
        Reach(9.07f,9.247f);
        Interact();
        for(int i=0;i<41;i++)TickDoors(1f/60);
        if(leaf.t>.001f)throw new Exception("Dining door did not close");
        Reach(9.07f,8.135f);Reach(8.73f,8.135f);
        Reach(8.73f,6.63f);Reach(7.15f,6.63f);
        Reach(7.15f,5.54f);
        Debug.Log("WALK dining aisle - kitchen slider - return OK");
    }
    // Optional off-screen rendering timing. No file encoding or simulation time in the measurements.
    IEnumerator ProfileView()
    {
        bool enabledBefore=cam.enabled;
        cam.enabled=false;
        int cap=Application.targetFrameRate;
        var old=RenderTexture.active;
        var read=new Texture2D(1,1,TextureFormat.RGB24,false);
        try{
            foreach(int q in new[]{2,1}){
                home.Quality(q);
                Application.targetFrameRate=-1;
                var output=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,q==2?4:2);
                try{
                    foreach(int mark in new[]{6,5,0,15}){
                        Go(mark,false);
                        cam.targetTexture=output;
                        var watch=new System.Diagnostics.Stopwatch();
                        for(int j=-15;j<120;j++){
                            cam.transform.rotation=Quaternion.Euler(tilt,heading+9.5f*Mathf.Sin(j*.0264f),0);
                            cam.Render();
                            if(j==-1||j==119){
                                RenderTexture.active=output;
                                read.ReadPixels(new Rect(0,0,1,1),0,0,false);
                                RenderTexture.active=old;
                                if(j==-1)watch.Start();else watch.Stop();
                            }
                            if(j%3==2)yield return null;
                        }
                        Debug.Log("WALK frame 1080p quality="+q+" mark="+mark+" 120 avg="+(watch.Elapsed.TotalMilliseconds/120).ToString("F2")+" ms");
                    }
                }finally{
                    cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(output);
                }
            }
        }finally{
            Destroy(read);cam.enabled=enabledBefore;home.Quality(grade);Application.targetFrameRate=cap;
        }
    }
    // Optional real-time pass through the dining room using the normal window,
    // camera, HUD and frame limiter. Excludes loading and saving stills.
    IEnumerator DiningFramePace()
    {
        const int frames=450;
        var sampleMs=new double[frames];
        bool restoreView=forceView;
        try{
            forceView=false;
            home.Quality(2);
            Go(6,false);
            Vector3 start=feet;
            for(int i=0;i<60;i++){Aim();FindActions();yield return null;}
            double begin=Time.realtimeSinceStartupAsDouble,last=begin;
            for(int i=0;i<frames;i++){
                float u=(i+1f)/frames;
                float arc=1f-Mathf.Abs(2f*u-1f);
                Vector2 dest=new Vector2(start.x+1.58f*Mathf.Clamp01(2*arc-1),
                                         Mathf.Lerp(start.z,6.63f,Mathf.Min(1f,2*arc)));
                Walk(dest-new Vector2(feet.x,feet.z));
                heading=-32f*arc+13f*Mathf.Sin(2*Mathf.PI*u);
                tilt=3f+10f*arc;
                TickDoors(Time.unscaledDeltaTime);Aim();FindActions();
                yield return null;
                double now=Time.realtimeSinceStartupAsDouble;
                sampleMs[i]=(now-last)*1000;
                last=now;
            }
            Array.Sort(sampleMs);
            Debug.Log("WALK dining window "+Screen.width+"x"+Screen.height+" quality="+home.quality+
                      " cap="+Application.targetFrameRate+" frames="+frames+" avgFPS="+
                      (frames/(last-begin)).ToString("F2")+" p95ms="+sampleMs[427].ToString("F2"));
        }finally{forceView=restoreView;home.Quality(grade);Go(6,false);}
    }
    IEnumerator Verify()
    {
        string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Logs"));
        Directory.CreateDirectory(folder);
        yield return null;
        forceView=true;
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--dining-pace")>=0)yield return DiningFramePace();
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--time-views")>=0)yield return ProfileView();
        int problems=0;
        try{
            Debug.Log("WALK hardware: "+SystemInfo.graphicsDeviceName);
            problems+=CheckDoorways();
            CheckDiningPath();
            foreach(float sec in new[]{1f/20,1f/60,1f/90})
            foreach(int from in new[]{0,1}){
                StartGuide(from);int ticks=0;
                int last=-1;
                while(guiding&&ticks++<15000){
                    if(corner!=last){last=corner;}
                    GuideTick(sec);TickDoors(sec);
                }
                Debug.Log("WALK guided "+from+" complete="+routeComplete+" feet="+feet.ToString("F3")+" time="+guideDuration);
                if(!routeComplete)problems++;
                if(routeComplete){
                    for(int k=path.Count-2;k>=0;k--){
                        int j=0;Vector2 d;
                        while((d=path[k].pos-new Vector2(feet.x,feet.z)).magnitude>.025f&&j++<990)Walk(Vector2.ClampMagnitude(d,.024f));
                        if(j>=990){Debug.LogError("WALK reverse stalled "+k+" "+feet);problems++;break;}
                    }
                    Debug.Log("WALK reverse arrival "+feet.ToString("F2"));
                }
            }
            foreach(var d in home.doors){d.Set(0);d.target=0;}
            Go(0,false);
            Walk(new Vector2(0,14f)); Debug.Log("WALK closed entrance stop "+feet.ToString("F3"));
            if(feet.z>.41)problems++;
            var hit=home.Hit(new Ray(new Vector3(6.75f,1.65f,-.6f),Vector3.forward),out var pt);
            Debug.Log("WALK measure door "+hit+" "+pt.ToString("F3"));
            if(!hit||pt.z>1.3)problems++;
            foreach(var d in home.doors){d.Set(0);d.target=0;}
        }catch(Exception e){Fail(e);yield break;}
        for(int i=0;i<points.Length;i++){
            try{
                Go(i,false);Debug.Log("WALK bookmark "+i+" "+points[i].name+" "+feet.ToString("F2"));
                RenderSample(folder,"view"+i);
            }catch(Exception e){Debug.LogException(e);problems++;}
            yield return null;
        }
        try{
            Go(6,false);
            home.Quality(0);RenderSample(folder,"low");
            home.Quality(1);RenderSample(folder,"medium");
            home.Quality(2);
            cam.transform.SetPositionAndRotation(new Vector3(10.192f,1.491f,7.898f),Quaternion.Euler(6,69,0));
            cam.fieldOfView=75;RenderSample(folder,"kitchen",1280,720);
            cam.transform.SetPositionAndRotation(new Vector3(2.207f,1.46f,3.842f),Quaternion.Euler(6,133,0));
            cam.fieldOfView=77;RenderSample(folder,"sofa",1280,720);
            cam.transform.SetPositionAndRotation(new Vector3(7.15f,1.52f,5.534f),Quaternion.Euler(1.0f,0,0));
            cam.fieldOfView=64;RenderSample(folder,"dining",1920,1080);
            RenderSample(folder,"dining_photo",1920,1080,true);
            cam.transform.SetPositionAndRotation(new Vector3(2.27f,1.41f,.47f),Quaternion.Euler(-1,6,0));
            cam.fieldOfView=78;RenderSample(folder,"salon",1920,1080);
            cam.transform.SetPositionAndRotation(new Vector3(2.32f,1.225f,1.26f),Quaternion.Euler(1.7f,3,0));
            cam.fieldOfView=66;RenderSample(folder,"cabinet",1920,1080);
            cam.transform.SetPositionAndRotation(new Vector3(2.203f,1.079f,2.355f),Quaternion.Euler(12,99,0));
            cam.fieldOfView=56;RenderSample(folder,"textile",1440,810);
            cam.transform.SetPositionAndRotation(new Vector3(6.65f,1.371f,7.24f),Quaternion.Euler(12,15,0));
            cam.fieldOfView=52;RenderSample(folder,"porcelain",1600,900);
            DiningPhotos(folder);
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--style-shots")>=0)StyleShots(folder);
            cam.transform.SetPositionAndRotation(new Vector3(3.27f,.754f,-3.88f),Quaternion.Euler(6,-29,0));
            cam.fieldOfView=55;RenderSample(folder,"planter",1600,900);
            cam.transform.SetPositionAndRotation(new Vector3(9.31f,1.43f,-8.09f),Quaternion.Euler(-6,-13,0));
            cam.fieldOfView=59;RenderSample(folder,"gate",1600,900);
            cam.transform.SetPositionAndRotation(new Vector3(7.57f,1.46f,-15.5f),Quaternion.Euler(-16,-1,0));
            cam.fieldOfView=55;RenderSample(folder,"facade",1920,1080);
            home.Roof(true);Go(15,false);RenderSample(folder,"full");
            home.Roof(false);home.SetLighting(.5f,Vector4.one);
            Go(0,false);RenderSample(folder,"amber",1920,1080);
            Go(7,false);RenderSample(folder,"stairlight",1600,900);
            Go(13,false);RenderSample(folder,"dusk",1600,900);
            cam.transform.SetPositionAndRotation(new Vector3(2.15f,1.29f,.47f),Quaternion.Euler(-.5f,8,0));
            cam.fieldOfView=73;RenderSample(folder,"lamplight",1920,1080);
            RenderSample(folder,"salon_photo",1920,1080,true);
            cam.transform.SetPositionAndRotation(new Vector3(10.348f,1.395f,1.052f),Quaternion.Euler(1,29,0));
            cam.fieldOfView=64;RenderSample(folder,"ginkgo",1600,900);
            cam.transform.SetPositionAndRotation(new Vector3(8.05f,8.299f,-.642f),Quaternion.Euler(13,205,0));
            cam.fieldOfView=61;RenderSample(folder,"flowers",1600,900,true);
            cam.transform.SetPositionAndRotation(new Vector3(1.06f,1.92f,-15.63f),Quaternion.Euler(-13,21,0));
            cam.fieldOfView=56;RenderSample(folder,"house_photo",1920,1080,true);
            cam.transform.SetPositionAndRotation(new Vector3(7.25f,5.76f,-11.72f),Quaternion.Euler(28,0,0));
            cam.fieldOfView=57;RenderSample(folder,"inlay",1600,900);
            cam.transform.SetPositionAndRotation(new Vector3(4.27f,1.48f,3.98f),Quaternion.Euler(3,211,0));
            cam.fieldOfView=73;RenderSample(folder,"daybed",1600,900);
            home.SetLighting(1,Vector4.one);Go(0,false);RenderSample(folder,"evening",1920,1080);
            Go(10,false);RenderSample(folder,"tea");
            Go(6,false);RenderSample(folder,"late",1600,900);
            Go(5,false);RenderSample(folder,"lamp");
            Go(5,false);home.Finish(1,1,1,2);RenderSample(folder,"finish");
            Go(0,false);home.SetLighting(0,Vector4.zero);home.Finish(0,0,0,0);
            foreach(var d in home.doors)d.Set(1);
            RenderSample(folder,"open");
        }catch(Exception e){Debug.LogException(e);problems++;}
        forceView=false;toastUntil=0;firstHints=Now+14;
        foreach(var d in home.doors){d.Set(0);d.target=0;}
        for(int i=0;i<4;i++){
            menu=i>0;tab=i-1;
            RenderSample(folder,"ui"+i,1280,720);
            yield return null;
        }
        // Exercise menu hit testing through the same path as a click at 1280 x 720.
        try{
            menu=true;tab=0;
            float px=W-572+35, py=(H-900)*.5f;
            ActionAt(new Vector2(px+415,py+495)*scale);
            if(menu||Location()!="三层  /  东阳台")throw new Exception("阳台按钮 "+Location());
            Pause(true,1);
            ActionAt(new Vector2(px+235,py+378)*scale);
            if(nightGoal!=.5f||TimeName!="斜阳")throw new Exception("斜阳按钮");
            ToggleTime();
            if(nightGoal!=1f||TimeName!="夜间")throw new Exception("斜阳切换至夜间");
            ToggleTime();
            if(nightGoal!=0f||TimeName!="白天")throw new Exception("夜间切换至白天");
            Debug.Log("WALK day, sunset, night OK");
            ActionAt(new Vector2(px+340,py+216)*scale);
            if(!home.covered)throw new Exception("屋顶选择");
            ActionAt(new Vector2(px+320,py+270)*scale);
            if(!fly||menu)throw new Exception("飞行机位");
            ToggleRoof();SwitchFly();
            if(fly||home.covered||Blocked(feet))throw new Exception("着地失败");
            Go(0,false);
            SwitchFly();SwitchFly();
            if((feet-points[0].where).magnitude>.12f)throw new Exception("原地切换飞行");
            Go(4,false);heading=180;Aim();FindActions();Interact();
            for(int j=0;j<100;j++)TickDoors(.016f);
            Debug.Log("WALK controls dual entrance "+home.doors[0].t+" "+home.doors[1].t);
            if(home.doors[0].t<.99f||home.doors[1].t<.99f)throw new Exception("双扇门");
            Pause(true);ActionAt(new Vector2(px+362,py+737)*scale);
            if(!guiding||menu||feet.x<40)throw new Exception("自动参观按钮");
            StopGuide();
            Debug.Log("WALK menu, roof, flight, interaction OK");
        }catch(Exception ex){problems++;Debug.LogException(ex);}
        try{
            DesignChecks(folder);
        }catch(Exception ex){Debug.LogException(ex);problems++;}
        Debug.Log("WALK done issues="+problems);Application.Quit(problems==0?0:2);
    }
    // Shot list uses the same lighting and geometry as the interactive walkthrough.
    void DiningPhotos(string folder)
    {
        void View(string tag, Vector3 eye, Vector3 target,float fov,int w=1920,int h=1080){
            cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye,Vector3.up));
            cam.fieldOfView=fov;
            RenderSample(folder,"dine_"+tag,w,h,true);
        }
        var front=new Vector3(7.15f,1.311f,5.111f);
        var focus=new Vector3(7.15f,1.311f,8.87f);
        View("front",front,focus,62,2880,1620);
        View("table",new Vector3(6.284f,1.306f,7.122f),new Vector3(7.15f,1.02f,8.901f),43);
        View("chairs",new Vector3(5.458f,1.02f,7.139f),new Vector3(6.978f,.795f,8.8f),43);
        View("cabinet",new Vector3(7.563f,1.444f,9.841f),new Vector3(9.48f,1.693f,8.894f),75);
        View("lantern",new Vector3(6.514f,1.42f,7.166f),new Vector3(7.15f,2.266f,8.9f),39);
        View("west",new Vector3(8.557f,1.389f,6.286f),new Vector3(6.935f,1.35f,8.911f),66);
        home.SetLighting(.5f,Vector4.one);
        View("dusk",new Vector3(5.37f,1.377f,5.724f),new Vector3(7.324f,1.352f,8.67f),64,2560,1440);
        home.SetLighting(1,Vector4.one);
        View("evening",front,focus,62,2560,1440);
        home.SetLighting(0,Vector4.one);
    }
}
