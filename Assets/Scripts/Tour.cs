using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class Tour : MonoBehaviour
{
    Residence home;
    Camera cam;
    bool ready,menu,fly,hidden,measuring,seated,automatic=true,diagnostic,pausedByFocus;
    bool forceView;
    float heading,tilt,sensitivity=1.45f,height=1.62f,eyeY,nightGoal,toastUntil,firstHints,zoom=66;
    float nextAuto,interactCooldown,noLookUntil;
    Vector3 feet,previousGround,sitEye,seatExit;
    Vector2 velocity;
    Vector4 lamps=new Vector4(1,1,1,0);
    int wallpaper,tiles,timber,fabric,tab,hoverSeat=-1;
    volatile float loading;
    string failure="",toast="";
    int doorIndex=-1;
    float startTime;
    const float BaseSpeed=2.22f;
    static float Now{get{return Time.unscaledTime;}}
    struct Point
    {
        public string name;
        public Vector3 where;
        public float yaw,pitch;
        public bool air;
        public Point(string n,float x,float y,float z,float horizontal,float vertical=0,bool flying=false){
            name=n;where=new Vector3(x,y,z);yaw=horizontal;pitch=vertical;air=flying;
        }
    }
    // Eye heights are relative to the actual floor, except for the aerial cameras.
    readonly Point[] points={
        new Point("院坝正面",7.25f,-.30f,-11.36f,0,-21),
        new Point("后山岔口",57.9f,9.6f,6.5f,-104,12),
        new Point("庭院与双车",20.02f,-.30f,-5.23f,-104,-7),
        new Point("楼后堡坎",.14f,-.30f,12.46f,82,-5),
        new Point("一层门厅",7.25f,0,1.37f,15,3),
        new Point("挑空客厅",2.67f,0,.59f,0,2),
        new Point("餐厅与厨房",7.15f,0,5.54f,0,3),
        new Point("弧形楼梯",8.44f,0,1.85f,83,-9),
        new Point("二层回廊",1.69f,3.6f,3.86f,135,45),
        new Point("二层主卧",2.72f,3.6f,7.18f,-21,12),
        new Point("三层茶厅",7.25f,6.9f,5.84f,180,9),
        new Point("东南卧室",11.47f,6.9f,4.04f,120,8),
        new Point("西侧阳台",1.54f,6.9f,.77f,148,22),
        new Point("门厅露台",7.71f,6.9f,-1.14f,170,24),
        new Point("东侧阳台",11.03f,6.9f,.70f,127,23),
        new Point("屋面俯瞰",18.4f,18.1f,-13.5f,-34,25,true),
        new Point("门厅檐口",1.3f,11.9f,-10.6f,29,8,true),
        new Point("全院鸟瞰",26.3f,18.9f,-26.8f,-34,24,true)
    };
    readonly Point[] seats={
        new Point("客厅沙发",3.71f,1.17f,2.48f,-90,1),
        new Point("茶厅圈椅",5.85f,8.07f,2.54f,90,15),
        new Point("茶厅圈椅",8.65f,8.07f,2.54f,-90,15),
        new Point("露台藤椅",5.31f,8.10f,-.34f,165,10),
        new Point("露台藤椅",5.31f,8.10f,-1.76f,4,12)
    };
    IEnumerator Start()
    {
        startTime=Now;
        diagnostic=Array.IndexOf(Environment.GetCommandLineArgs(),"--test-walk")>=0;
        Application.runInBackground=diagnostic;
        if(!diagnostic) ReadPrefs();
        var go=new GameObject("视线");
        cam=go.AddComponent<Camera>();go.tag="MainCamera";
        cam.fieldOfView=66;cam.nearClipPlane=.038f;cam.farClipPlane=165;
        cam.renderingPath=RenderingPath.Forward;cam.allowHDR=true;cam.allowMSAA=true;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.048f,.09f,.096f);
        SetupGraphics();
        var folder=Application.streamingAssetsPath;
        var task=Task.Run(()=>Residence.Read(folder,f=>loading=.61f*f));
        while(!task.IsCompleted)yield return null;
        if(task.IsFaulted){Fail(task.Exception);yield break;}
        var data=task.Result;
        try{
            home=new Residence(data);
            for(int i=0;i<data.batches.Count;i++)home.Add(data.batches[i]);
            loading=.92f;
            home.decor=new InteriorDesign(home,data.design);
            home.Quality(grade);home.Roof(prefRoof);ApplyFinish();
            nightGoal=0;home.SetLighting(0f,lamps);
            cam.GetComponent<InteriorLens>().house=home;
            cam.clearFlags=CameraClearFlags.Skybox;
            Go(0,false);
        }catch(Exception ex){Fail(ex);yield break;}
        yield return null;
        ready=true;firstHints=Now+14;toastUntil=0;
        Debug.Log("WALK loaded "+home.triangleCount+" triangles, "+home.doors.Count+" leaves in "+(Now-startTime).ToString("0.00")+"s");
        if(diagnostic) StartCoroutine(Verify());
        else{Go(6,false);EnterDesign(2,false);}
    }
    bool InStudio => tool!=0;
    void Fail(Exception ex)
    {
        Debug.LogException(ex);
        failure="场景载入失败，请完整解压后重试。\n"+ex.GetBaseException().Message;
        if(diagnostic) Application.Quit(2);
    }
    void Capture(bool on)
    {
        if(diagnostic)return;
        Cursor.lockState=on?CursorLockMode.Locked:CursorLockMode.None;
        Cursor.visible=!on;
        noLookUntil=Now+.085f;
    }
    void Pause(bool open,int pane=0)
    {
        menu=open;tab=pane;velocity=Vector2.zero;pausedByFocus=false;Capture(!open);
    }
    void OnApplicationFocus(bool focus)
    {
        if(!focus&&ready&&!diagnostic&&!menu&&!InStudio){Pause(true);pausedByFocus=true;}
    }
    void OnDestroy()
    {
        if(cam)cam.GetComponent<InteriorLens>().overlay=null;
        rotationGuide?.Dispose();ClearSamples();
        if(draw)Destroy(draw);
        if(home!=null)home.Dispose();
        if(!diagnostic)Capture(false);
    }
    void Notify(string message,float seconds=2.2f){toast=message;toastUntil=Now+seconds;}
    void Go(int index,bool say=true)
    {
        StopGuide();
        var pt=points[index];
        seated=false;fly=pt.air;velocity=Vector2.zero;ClearTape();
        if(!fly){
            if(!home.field.Land(pt.where,.6f,out feet))throw new Exception("地点不可达 "+pt.name);
            previousGround=feet;
        }else feet=pt.where-Vector3.up*height;
        heading=pt.yaw;tilt=pt.pitch;zoom=66;
        eyeY=feet.y+height;
        foreach(var panel in home.doors)
            if(!fly&&panel.InWay(feet,panel.t,.155f)){panel.target=0;panel.Set(0);}
        Aim();FindActions();
        if(say)Notify(pt.name,1.65f);
    }
    void Aim()
    {
        cam.transform.SetPositionAndRotation(seated?sitEye:new Vector3(feet.x,eyeY,feet.z),Quaternion.Euler(tilt,heading,0));
        cam.fieldOfView=zoom;
    }
    void SwitchFly()
    {
        StopGuide();Stand();ClearTape();velocity=Vector2.zero;
        if(!fly){
            previousGround=feet;fly=true;Notify("自由飞行   ·   Q 下降   E 上升   空格落地");
        }else{
            Vector3 hit;bool ok=home.field.Land(feet,1.15f,out hit);
            if(!ok||Blocked(hit))hit=previousGround;
            if(Blocked(hit))hit=points[0].where;
            feet=hit;fly=false;eyeY=feet.y+height;
            Notify(ok?"已落地":"已回到起飞处");
        }
        Aim();
    }
    void ToggleRoof()
    {
        home.Roof(!home.covered);SavePrefs();
        Notify(home.covered?"B  ·  屋顶盖到门厅前柱":"A  ·  前露台开敞");
    }
    string TimeName => nightGoal==.5f?"斜阳":nightGoal>.5f?"夜间":"白天";
    void ToggleTime(){ChooseTime(nightGoal>=1f?0f:nightGoal+.5f);}
    void ChooseTime(float time)
    {
        nightGoal=time;
        lamps=new Vector4(1,1,1,time>0f?1f:0f);
        Notify(time==.5f?"斜阳  ·  庭院暮色":time>.5f?"夜景  ·  已点亮全宅":"日景  ·  室内暖光");
    }
    int Level {get{return feet.y>=6.16f?2:feet.y>=3.38f?1:0;}}
    bool Outside {get{return fly||feet.x<-.1f||feet.x>14.6f||feet.z<-.08f||feet.z>11.2f;}}
    string Location()
    {
        float x=feet.x,z=feet.z;
        if(fly)return "空中视角";
        if(x>20.9f||z>15)return z>=2.5f||feet.y>=9.1f?"后山公路":"入院坡道";
        if(z<-.08f&&feet.y>6&&x>4.2f&&x<10.3f)return "三层  /  前露台";
        if(z<.4f&&x>4.2f&&x<10.3f&&z>-2.78f&&feet.y<1)return "门廊";
        if(z>11.2f)return "后院  /  堡坎";
        if(Outside)return z<-.1?"前院  /  院坝":"侧院";
        if(x>11.3f&&z<4.71f&&feet.y<4)return "弧形楼梯";
        if(x>=9.8f&&x<12&&z>7.38f&&feet.y>3.4f)return "折返楼梯";
        int f=Level;
        if(f==0 && z>5.37f && z<=6.78f && x>5.55f && x<8.89f && cam.transform.forward.z>.71f)return "一层  /  餐厅";
        if(z>6.78f){
            if(x<4.8f)return num[f]+(x>3.13f&&z>8.61f?"  /  卫生间":"  /  西北卧室");
            if(x<9.7f)return f==0?"一层  /  餐厅":num[f]+(z>9.16f&&x<6.45f?"  /  卫生间":z>=7.9f?"  /  北卧室":"  /  过厅");
            if(f==0)return "一层  /  厨房";
            if(x>12.04f)return f==1?"二层  /  储物间":z>8.83f?"三层  /  卫生间":"三层  /  衣帽间";
        }
        if(z<4.75f&&f==2)return x<4.3f?z<1.43f?"三层  /  西阳台":"三层  /  西南卧室":x>10.2f?z<1.43f?"三层  /  东阳台":"三层  /  东南卧室":"三层  /  茶厅";
        if(f==0)return x<4.8f?"一层  /  客厅":z>4.75f?x>11.2f?"一层  /  公卫":"一层  /  过道":"一层  /  门厅";
        if(f==2&&x<2)return "三层  /  卫生间";
        return num[f]+(z<4.85f?"  /  挑空回廊":"  /  过厅");
    }
    static readonly string[] num={"一层","二层","三层"};
    void ToggleLights()
    {
        int i=Outside?3:Level;lamps[i]=1-lamps[i];
        home.SetLighting(home.night,lamps);
        Notify((i==3?"室外":num[i])+(lamps[i]>.5?"  ·  灯已开启":"  ·  灯已关闭"));
    }
    void ApplyFinish(){home.Finish(wallpaper,tiles,timber,fabric);}
    void Update()
    {
        if(!ready){
            if(Input.GetKeyDown(KeyCode.Escape))Application.Quit();
            return;
        }
        if(diagnostic)return;
        float dt=Mathf.Min(.066f,Time.unscaledDeltaTime);
        if(Input.GetKeyDown(KeyCode.F11))Screen.fullScreen=!Screen.fullScreen;
        if(Input.GetKeyDown(KeyCode.F8))StartCoroutine(Photo());
        if(tool!=0){
            if(!Mathf.Approximately(home.night,nightGoal))home.SetLighting(Mathf.MoveTowards(home.night,nightGoal,dt*1.5f),lamps);
            if(Application.isFocused){ProcessDesign(dt);StepGizmo();UpdateSamples();}
            return;
        }
        if(Application.isFocused&&(Input.GetKeyDown(KeyCode.B)||Input.GetKeyDown(KeyCode.P)||Input.GetKeyDown(KeyCode.F2))){
            EnterDesign(Input.GetKeyDown(KeyCode.P)?2:Input.GetKeyDown(KeyCode.F2)?3:1);return;
        }
        if(Input.GetKeyDown(KeyCode.Tab)||Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.F1)){
            if(!menu&&measuring){ClearTape();return;}
            if(!menu&&guiding){StopGuide();Notify("自由行走");return;}
            if(!menu&&seated){Stand();return;}
            Pause(!menu,Input.GetKeyDown(KeyCode.F1)?2:0);return;
        }
        if(!Mathf.Approximately(home.night,nightGoal))home.SetLighting(Mathf.MoveTowards(home.night,nightGoal,dt*1.5f),lamps);
        if(!Application.isFocused)return;
        if(menu){if(Input.GetMouseButtonDown(0))ActionAt(new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y));return;}
        if(Cursor.lockState!=CursorLockMode.Locked&&!Application.isEditor){Pause(true);return;}
        if(Input.GetKeyDown(KeyCode.H))hidden=!hidden;
        if(Input.GetKeyDown(KeyCode.L))ToggleTime();
        if(Input.GetKeyDown(KeyCode.F))ToggleLights();
        if(Input.GetKeyDown(KeyCode.R))ToggleRoof();
        if(Input.GetKeyDown(KeyCode.Home))Go(0);
        if(Input.GetKeyDown(KeyCode.Alpha1))Go(4);
        if(Input.GetKeyDown(KeyCode.Alpha2))Go(8);
        if(Input.GetKeyDown(KeyCode.Alpha3))Go(10);
        if(Input.GetKeyDown(KeyCode.Space))SwitchFly();
        if(Input.GetKeyDown(KeyCode.G)){if(guiding)StopGuide();else StartGuide(0);}
        if(Input.GetKeyDown(KeyCode.M)){if(measuring)ClearTape();else{StopGuide();measuring=true;tapePoints=0;Notify("用准星对准物体，左键选取两点",2.5f);}}
        Vector2 input=new Vector2(Key(KeyCode.D,KeyCode.RightArrow)-Key(KeyCode.A,KeyCode.LeftArrow),Key(KeyCode.W,KeyCode.UpArrow)-Key(KeyCode.S,KeyCode.DownArrow));
        if(input.sqrMagnitude>.1f){StopGuide();Stand();}
        if(guiding){GuideTick(dt);TickDoors(dt);Aim();return;}
        if(Now>noLookUntil){
            heading+=sensitivity*Input.GetAxisRaw("Mouse X");
            tilt=Mathf.Clamp(tilt-sensitivity*Input.GetAxisRaw("Mouse Y"),-86,86);
        }
        float zoomStep=Input.mouseScrollDelta.y*4;
        if(zoomStep!=0)zoom=Mathf.Clamp(zoom-zoomStep,26,86);
        if(Input.GetMouseButtonDown(2))zoom=66;
        if(Input.GetMouseButtonDown(1)){if(measuring)tapePoints=0;else zoom=66;}
        Aim();FindActions();
        bool fast=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
        if(measuring && Input.GetMouseButtonDown(0))Pick();
        else if(!fly && (Input.GetKeyDown(KeyCode.E)||(!measuring&&Input.GetMouseButtonDown(0))))Interact();
        if(fly){
            var move=cam.transform.forward*input.y+cam.transform.right*input.x+Vector3.up*(Key(KeyCode.E,KeyCode.PageUp)-Key(KeyCode.Q,KeyCode.PageDown));
            feet+=Vector3.ClampMagnitude(move,1)*dt*(fast?13:4.4f);
            feet.x=Mathf.Clamp(feet.x,-14,66);feet.z=Mathf.Clamp(feet.z,-29,47);feet.y=Mathf.Clamp(feet.y,-1.1f,41);
            eyeY=feet.y+height;
        }else if(!seated){
            input=Vector2.ClampMagnitude(input,1);
            Vector3 direction=Quaternion.Euler(0,heading,0)*new Vector3(input.x,0,input.y);
            float pace=fast?4.25f:BaseSpeed;
            if(OnSteps(feet))pace*=.76f;
            velocity=Vector2.MoveTowards(velocity,new Vector2(direction.x,direction.z)*pace,dt*21);
            if(automatic&&input.sqrMagnitude>.1f&&Now>nextAuto)Approach(direction);
            Walk(velocity*dt);
            eyeY=Mathf.Lerp(eyeY,feet.y+height,1-Mathf.Exp(-dt*22));
        }
        TickDoors(dt);Aim();
    }
    static bool OnSteps(Vector3 p){return p.x>11.25&&p.z>.05&&p.z<4.77&&p.y<=3.61||p.x>9.8&&p.x<12&&p.z>7.3&&p.y>3.5;}
    static float Key(KeyCode a,KeyCode b){return Input.GetKey(a)||Input.GetKey(b)?1:0;}
    bool Blocked(Vector3 p)
    {
        if(home.decor!=null&&home.decor.Occupied(p))return true;
        foreach(var d in home.doors)if(d.InWay(p,d.t,.158f))return true;
        return false;
    }
    bool Try(float dx,float dz)
    {
        Vector3 p=feet+new Vector3(dx,0,dz);
        if(!home.field.Project(ref p)||Blocked(p))return false;
        feet=p;return true;
    }
    void Walk(Vector2 delta)
    {
        if(delta.sqrMagnitude<.00000001f)return;
        int n=Mathf.CeilToInt(delta.magnitude/.022f);
        delta/=n;
        for(int i=0;i<n;i++){
            if(Try(delta.x,delta.y))continue;
            if(Mathf.Abs(delta.x)>.00002f&&Try(delta.x,0))continue;
            if(Mathf.Abs(delta.y)>.00002f)Try(0,delta.y);
        }
    }
    void Approach(Vector3 intent)
    {
        foreach(var d in home.doors){
            if(d.target>.5f)continue;
            Vector3 to=d.ClosedMid-feet;to.y=0;
            if(Mathf.Abs(d.Level-feet.y)<.48f&&to.sqrMagnitude<2.1f&&Vector3.Dot(to.normalized,intent)>.72f&&d.InWay(feet+intent*Mathf.Min(1.26f,to.magnitude),0,.33f)){
                MoveLeaf(d,1);
            }
        }
    }
    void MoveLeaf(Residence.Panel d,float goal)
    {
        if(d.leaf.id=="d01"||d.leaf.id=="d02")home.doors[0].target=home.doors[1].target=goal;
        else d.target=goal;
    }
    void TickDoors(float dt)
    {
        for(int i=0;i<home.doors.Count;i++){
            var d=home.doors[i];
            if(d.t==d.target)continue;
            float t=Mathf.MoveTowards(d.t,d.target,dt*(i<2?1.55f:2.04f));
            if(!fly&&!seated&&d.InWay(feet,t,.171f)){
                if(d.target<.5f)MoveLeaf(d,1);
                if(Now>interactCooldown){Notify("请稍退一步，给门留出空间",1.5f);interactCooldown=Now+2;}
                continue;
            }
            d.Set(t);
            if(t==d.target)home.lightRevision++;
        }
    }
    void FindActions()
    {
        doorIndex=hoverSeat=-1;if(fly||seated)return;
        float best=-99f;
        Vector3 eye=cam.transform.position,fwd=cam.transform.forward;
        for(int i=0;i<home.doors.Count;i++){
            var d=home.doors[i];if(Mathf.Abs(d.Level-feet.y)>.66f)continue;
            for(int j=0;j<=1;j++){
                Vector3 to=(j==0?d.Mid:d.ClosedMid)-eye;
                float dot=Vector3.Dot(fwd,to.normalized);
                if(dot<.50f||to.sqrMagnitude>6.8f)continue;
                float score=dot*3-to.magnitude*.67f-(j==1?.18f:0);
                if(score>best){best=score;doorIndex=i;}
            }
        }
        for(int i=0;i<seats.Length;i++){
            var original=home.decor.Get(SeatId(i));
            if(original==null)continue;
            var pt=home.decor.Point(original,seats[i].where);pt.y-=.50f;
            Vector3 to=pt-eye;
            if(to.sqrMagnitude>5.8f)continue;
            float dot=Vector3.Dot(fwd,to.normalized),score=dot*3-to.magnitude*.67f;
            if(dot>.61f&&score>best){best=score;hoverSeat=i;doorIndex=-1;}
        }
    }
    static string SeatId(int i)=>i==0?"@i01":i==1?"@i04":i==2?"@i05":i==3?"@i07":"@i08";
    void Interact()
    {
        if(seated){Stand();return;}
        if(doorIndex>=0){
            var d=home.doors[doorIndex];MoveLeaf(d,1-d.target);
            nextAuto=Now+1.4f;
        }else if(hoverSeat>=0){
            var s=seats[hoverSeat];var seat=home.decor.Get(SeatId(hoverSeat));if(seat==null)return;
            sitEye=home.decor.Point(seat,s.where);seatExit=feet;seated=true;heading=s.yaw+seat.yaw-home.decor.Spec[seat.key].yaw;tilt=s.pitch;velocity=Vector2.zero;
        }else Notify("面向门或座椅，靠近后按 E",1.55f);
    }
    void Stand(){if(seated){seated=false;feet=seatExit;eyeY=feet.y+height;}}
    IEnumerator Photo()
    {
        if(forceView)yield break;
        forceView=true; yield return null;
        try{
            var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),"云庭");
            Directory.CreateDirectory(folder);
            float ratio=home.quality==2?Mathf.Max(1f,Mathf.Min(1920f/Screen.width,1080f/Screen.height)):1f;
            RenderSample(folder,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"),Mathf.RoundToInt(Screen.width*ratio),Mathf.RoundToInt(Screen.height*ratio),true);
            Notify("已保存到「图片 / 云庭」");
        }catch(Exception){Notify("无法写入图片文件夹");}
        finally{forceView=false;}
    }
    int tapePoints;Vector3 tapeA,tapeB;
    void ClearTape(){tapePoints=0;measuring=false;}
    void Pick()
    {
        if(!home.Hit(new Ray(cam.transform.position,cam.transform.forward),out var p)){Notify("请对准物体表面");return;}
        if(tapePoints==1){tapeB=p;tapePoints=2;}
        else{tapeA=p;tapePoints=1;}
    }
}
