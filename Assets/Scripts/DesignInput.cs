using System;
using System.IO;
using System.Linq;
using UnityEngine;

public sealed partial class Tour
{
    // The camera in the workbench is independent from the walker's feet.
    // Returning to the tour always checks the avatar still has room to stand.
    int tool,designRoom,chosenFloor,listPage,category,forcedLook=-1;
    bool topView,drag,hasDragged,snap,allRooms=true;
    float workPitch,workYaw,workZoom,cutHeight=999;
    Vector3 editorEye,mouseAnchor;
    string pending,problem="",feedback="",candidate="",compare;
    float feedbackUntil;
    int confirmSlot=-1;
    Placement selection;
    InteriorDesign D=>home.decor;
    static readonly Vector3[] pivots={
        new Vector3(7.15f,0,8.9f),new Vector3(2.43f,0,2.38f),new Vector3(1.9f,0,8.65f),
        new Vector3(7.25f,0,2.9f),new Vector3(1.91f,3.6f,8.65f),new Vector3(7.85f,3.6f,9.17f),
        new Vector3(7.24f,3.6f,5.88f),new Vector3(7.25f,6.9f,2.57f),
        new Vector3(1.98f,6.9f,3.19f),new Vector3(12.59f,6.9f,3.2f),new Vector3(1.91f,6.9f,8.91f),
        new Vector3(7.85f,6.9f,9.17f),new Vector3(7.24f,6.9f,5.88f)
    };
    static readonly int[] levels={0,0,0,0,1,1,1,2,2,2,2,2,2};
    static readonly Vector3[] eyes={
        new Vector3(7.15f,1.34f,5.18f),new Vector3(2.21f,1.43f,.48f),new Vector3(2.88f,1.51f,5.83f),
        new Vector3(7.25f,1.58f,1.08f),new Vector3(2.88f,5.11f,5.83f),new Vector3(9.31f,5.01f,7.86f),
        new Vector3(4.86f,5.12f,5.61f),new Vector3(7.25f,8.38f,5.93f),new Vector3(3.49f,8.36f,4.86f),
        new Vector3(11.3f,8.36f,4.86f),new Vector3(2.88f,8.41f,7.52f),new Vector3(9.31f,8.31f,7.86f),
        new Vector3(4.86f,8.42f,5.61f)
    };
    void Say(string m){feedback=m;feedbackUntil=Now+3f;}
    void ClearSelection(){
        ResetGesture();D.Tint(selection,Color.clear);selection=null;drag=hasDragged=false;pending=null;problem="";candidate="";
    }
    void CancelPlacement(){
        StopReplay();string rollback=pending;
        ClearSelection();
        if(rollback!=null)D.Restore(rollback);
    }
    void EnterDesign(int mode,bool here=true){
        if(tool==0){
            StopGuide();Stand();ClearTape();
            designRoom=Outside?0:Location().EndsWith("餐厅")?0:InteriorDesign.Room(feet);
            chosenFloor=levels[designRoom];
            editorEye=cam.transform.position;workPitch=tilt;workYaw=heading;workZoom=zoom;
            menu=false;hidden=false;Capture(false);
            if(Outside)here=false;
        }
        StopReplay();
        if(mode==2)CancelPlacement();
        tool=mode;confirmSlot=-1;listPage=0;
        if(!here)VisitDesign(0);else RefreshEye();
    }
    void ExitDesign(){
        CancelPlacement();StopReplay();
        tool=0;topView=false;cutHeight=999;home.Section(999);home.lightRevision++;
        if(!fly&&Blocked(feet)){
            Vector3 old=feet;bool free=false;
            for(int r=1;r<24&&!free;r++)for(int i=0;i<16;i++){
                var q=old+Quaternion.Euler(0,i*22.5f,0)*Vector3.forward*(r*.125f);
                if(!home.field.Project(ref q)||Blocked(q))continue;
                free=true;feet=q;break;
            }
            if(!free)Go(0,false);
        }
        eyeY=feet.y+height;Aim();FindActions();Capture(true);
        Notify("已回到漫游  ·  B 装修    P 方案",2.4f);
    }
    void WalkFromRoom(){
        if(pending!=null){Say("先确认摆放或按 Esc 取消");return;}
        Vector3 origin=eyes[designRoom];origin.y=InteriorDesign.Bases[chosenFloor];
        // Prefer the nearest walkable point inside the intended space.
        Vector3 best=Vector3.zero;float score=999;
        for(int j=-16;j<=16;j++)for(int i=-16;i<=16;i++){
            var p=origin+new Vector3(i*.115f,0,j*.115f);
            if(!home.field.Project(ref p,.025f))continue;
            float d=(p-origin).sqrMagnitude+(InteriorDesign.Room(p)==designRoom?0:1.92f);
            if(d<score&&!Blocked(p)){best=p;score=d;}
        }
        if(score>20){Say("房间入口被占用，先移开附近家具");return;}
        Vector3 delta=pivots[designRoom]-best;
        fly=false;feet=previousGround=best;velocity=Vector2.zero;
        heading=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;tilt=6;zoom=66;
        ExitDesign();Notify(InteriorDesign.Rooms[designRoom]+"  ·  自由行走");
    }
    void RefreshEye(){
        cutHeight=topView?InteriorDesign.Bases[chosenFloor]+2.12f:999f;
        home.Section(cutHeight);
        cam.transform.SetPositionAndRotation(editorEye,Quaternion.Euler(workPitch,workYaw,0));
        cam.fieldOfView=workZoom;
    }
    void VisitDesign(int room){
        StopReplay();CancelPlacement();designRoom=(room+13)%13;chosenFloor=levels[designRoom];listPage=0;
        FrameDesign();
    }
    void FrameDesign(){
        var target=pivots[designRoom];
        if(topView){editorEye=target+Vector3.up*5.36f;workZoom=63;workPitch=90;workYaw=0;}
        else{
            editorEye=eyes[designRoom];Vector3 dir=target+Vector3.up*1.13f-editorEye;
            workPitch=designRoom==0?0:Mathf.Atan2(-dir.y,new Vector2(dir.x,dir.z).magnitude)*Mathf.Rad2Deg;
            workYaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;workZoom=designRoom==0?62:74;
        }
        RefreshEye();home.lightRevision++;
    }
    void SwitchLook(int look){
        StopReplay();CancelPlacement();compare=D.Snapshot();
        D.ApplyStyle(allRooms?-1:designRoom,look);
        Say((allRooms?"全屋":InteriorDesign.Rooms[designRoom])+"  ·  "+InteriorDesign.Names[look]);
    }
    void DesignHistory(bool redo){
        StopReplay();CancelPlacement();D.Back(redo);Say(redo?"已重做":"已撤销");
    }
    float nextContact;
    bool contactDirty;
    void Validate(){
        if(selection==null)return;
        if(pending!=null)contactDirty=true;
        problem=candidate!=""?candidate:D.GroupConflict(selection);
        D.Tint(selection,problem==""?new Color(.13f,.73f,.51f,.035f):new Color(.97f,.044f,.03f,.19f));
    }
    void Accept(){
        if(selection==null)return;
        if(pending==null){ClearSelection();return;}
        Validate();if(problem!=""){Say(problem);return;}
        StopReplay();D.Commit(pending);ClearSelection();Say("已放置  ·  Ctrl Z 撤销");
    }
    void PickItem(Placement p){
        CancelPlacement();selection=p;
        if(p==null)return;
        Validate();
    }
    void Begin(Furnishing f){
        StopReplay();CancelPlacement();
        var seed=CameraDropPoint();
        pending=D.Snapshot();selection=D.Spawn(f,seed,forcedLook);
        if(selection==null){pending=null;Say("这款物件已全部取出");return;}
        if(f.Small){
            Placement host=D.Plan.items.Where(v=>v.Floor==chosenFloor&&D.Spec[v.key].support>0&&String.IsNullOrEmpty(v.parent))
                .OrderBy(v=>SurfaceScore(v,seed)).FirstOrDefault();
            if(host!=null){
                selection.parent=host.id;selection.P=host.P;
                selection.y=D.PlaneHeight(host,selection.P);
            }
        }else{
            selection.y=InteriorDesign.Bases[chosenFloor]+Mathf.Clamp(f.y-InteriorDesign.Bases[f.floor-1],.002f,.04f);
            if(!f.Wall)SuggestInView();
        }
        D.Show(selection);
        if(f.Wall)candidate="请将画移到竖直墙面";
        else if(f.Small&&D.Conflict(selection)!="")D.Nearest(selection);
        Validate();fromShelf=true;drag=Input.GetMouseButton(0);hasDragged=false;mouseAnchor=Input.mousePosition;
    }
    void Turn(float angle){
        if(selection==null||D.Spec[selection.key].Wall)return;
        if(pending==null)pending=D.Snapshot();
        D.Move(selection,selection.P,selection.yaw+angle);Validate();
    }
    void Place(Ray ray){
        if(selection==null)return;
        if(replay!=null)StopReplay();
        var f=D.Spec[selection.key];if(pending==null)pending=D.Snapshot();
        float angle=selection.yaw;
        Vector3 dest=selection.P;candidate="";
        if(f.Wall){
            if(!home.Structure(ray,out var pt,out var n,26f,cutHeight,true)||Mathf.Abs(n.y)>.09f||pt.y<InteriorDesign.Bases[chosenFloor]||pt.y>InteriorDesign.Bases[chosenFloor]+3.32f)
                candidate="请对准同一层的竖直墙面";
            else{
                angle=Mathf.Atan2(n.x,n.z)*Mathf.Rad2Deg;
                dest=pt-Vector3.up*f.h*.5f+n*(f.d*.5f+.006f);
            }
        }else if(f.Small){
            var host=D.SurfaceBelow(ray,chosenFloor,out var pt);
            if(host==null)candidate="请对准桌面、边几或柜面";
            else{selection.parent=host.id;dest=pt;}
        }else{
            float y=InteriorDesign.Bases[chosenFloor];
            if(!new Plane(Vector3.up,new Vector3(0,anchored?grabHeight:y,0)).Raycast(ray,out float d)||d>25)candidate="请对准本层地面";
            else{
                dest=ray.GetPoint(d)+(anchored?grabDelta:Vector3.zero);
                dest.y=y+Mathf.Clamp(f.y-InteriorDesign.Bases[f.floor-1],.002f,.04f);
                dest=RoundFloor(dest);
            }
        }
        D.Move(selection,dest,angle);Validate();
    }

    void ProcessDesign(float dt){
        pointer=new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y);
        bool ctrl=Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl);
        if(Input.GetKeyDown(KeyCode.Escape)){
            if(selection!=null||pending!=null){CancelPlacement();return;}
            ExitDesign();return;
        }
        if(Input.GetKeyDown(KeyCode.Tab)){ExitDesign();return;}
        if(Input.GetKeyDown(KeyCode.B))EnterDesign(1);
        if(Input.GetKeyDown(KeyCode.P))EnterDesign(2);
        if(Input.GetKeyDown(KeyCode.F2))EnterDesign(3);
        if(Input.GetKeyDown(KeyCode.L))ToggleTime();
        if(Input.GetKeyDown(KeyCode.V))Overhead();
        if(ctrl&&Input.GetKeyDown(KeyCode.Z)){DesignHistory(false);return;}
        if(ctrl&&Input.GetKeyDown(KeyCode.Y)){DesignHistory(true);return;}
        if(Input.GetKeyDown(KeyCode.Alpha1))VisitDesign(0);
        if(Input.GetKeyDown(KeyCode.Alpha2))VisitDesign(4);
        if(Input.GetKeyDown(KeyCode.Alpha3))VisitDesign(7);
        if(Input.GetKeyDown(KeyCode.R))Turn(Reversed?-45:45);
        if(Input.GetKeyDown(KeyCode.F)&&selection!=null)Repair();
        if(Input.GetKeyDown(KeyCode.G))ToggleGrid();
        if(Input.GetKeyDown(KeyCode.Delete))StoreItem();
        if(Input.GetKeyDown(KeyCode.Return))Accept();
        bool over=OverPanel(pointer/Mathf.Max(.01f,scale));
        if(Input.GetMouseButtonDown(0)&&over){
            hitTest=true;try{DesignPanel();}finally{hitTest=false;}
            return;
        }
        HandlePlacementPointer(over);
        Vector3 move=new Vector3(Key(KeyCode.D,KeyCode.RightArrow)-Key(KeyCode.A,KeyCode.LeftArrow),
                     topView?0:Key(KeyCode.E,KeyCode.PageUp)-Key(KeyCode.Q,KeyCode.PageDown),
                     Key(KeyCode.W,KeyCode.UpArrow)-Key(KeyCode.S,KeyCode.DownArrow));
        editorEye+=Quaternion.Euler(0,workYaw,0)*Vector3.ClampMagnitude(move,1)*dt*(Input.GetKey(KeyCode.LeftShift)?5.8f:2.2f);
        if(!topView)editorEye.y=Mathf.Clamp(editorEye.y,InteriorDesign.Bases[chosenFloor]+.21f,InteriorDesign.Bases[chosenFloor]+3.06f);
        if(selection==null&&tool==1&&move.sqrMagnitude>0){
            var foot=editorEye;foot.y=InteriorDesign.Bases[chosenFloor];
            if(foot.x>=0&&foot.z>=0&&foot.x<=14.5f&&foot.z<11.15f)designRoom=InteriorDesign.Room(foot);
        }
        if(contactDirty&&Now>=nextContact){D.UpdateContacts();nextContact=Now+.085f;contactDirty=false;}
        RefreshEye();StepReplay(dt);
    }
    void StoreItem(){
        if(selection==null)return;
        if(fromShelf){CancelPlacement();Say("已放回库存");return;}
        string id=selection.id;CancelPlacement();
        var target=D.Get(id);if(target==null)return;
        D.Remove(target);Say("已收纳  ·  Ctrl Z 恢复");
    }
    void Overhead(){
        topView=!topView;FrameDesign();
        if(selection!=null&&topView){
            editorEye=selection.P;
            editorEye.y=InteriorDesign.Bases[chosenFloor]+5.6f;RefreshEye();
        }
    }
    void AdjustLook(){
        if(selection==null)return;
        if(pending==null)pending=D.Snapshot();
        selection.style=selection.style==2?-1:selection.style+1;
        D.Show(selection);Validate();
    }
    void Repair(){
        if(selection==null)return;
        StopReplay();if(pending==null)pending=D.Snapshot();
        if(D.Nearest(selection)){candidate="";Say("已找到可用位置，请确认");}
        else Say("没有合适的邻近空位");
        Validate();
    }
    Residence.Panel replay;
    float doorWas,doorGoal,doorTime;
    void StopReplay(){
        if(replay==null)return;
        replay.Set(doorWas);replay.target=doorGoal;replay=null;home.lightRevision++;
    }
    void StepReplay(float dt){
        if(replay==null)return;
        doorTime+=dt;replay.Set(Mathf.PingPong(doorTime*.5f,1));
        if(doorTime>=4.02f)StopReplay();
    }
    void DemoConflict(){
        if(pending!=null){Say("先确认摆放或按 Esc 取消");return;}
        topView=true;VisitDesign(3);onlyIssues=true;
        Begin(D.Spec["@D/night"]);drag=false;if(selection==null)return;
        var panel=home.doors[0];
        var pose=Yunting.Core.DoorSweep.At(panel.leaf,.5);
        D.Move(selection,new Vector3((float)pose.C.X,.005f,(float)pose.C.Z),0);
        editorEye=selection.P+new Vector3(.76f,4.35f,.15f);
        workZoom=53;RefreshEye();Validate();PlayConflict();
    }
    void PlayConflict(){
        StopReplay();if(selection==null)return;
        D.GroupConflict(selection);var door=D.collisionDoor;
        if(door==null){Say("选中一件阻挡门扇的家具可回放");return;}
        replay=door;doorWas=door.t;doorGoal=door.target;doorTime=0;
        Say(door.leaf.name+"  ·  运动干涉 "+Mathf.RoundToInt(D.collisionPhase*100)+"%");
    }
    string SaveFile(int slot)=>Path.Combine(Application.persistentDataPath,"Studio","方案"+(slot+1)+".json");
    void SaveDesign(int i){
        try{
            var path=SaveFile(i);
            if(File.Exists(path)&&confirmSlot!=i){confirmSlot=i;Say("再次点击覆盖此方案");return;}
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path+".new",D.Snapshot());
            if(File.Exists(path))File.Replace(path+".new",path,null);else File.Move(path+".new",path);
            Say("方案 "+(i+1)+" 已保存");confirmSlot=-1;
        }catch(Exception ex){Say("无法写入方案");Debug.LogWarning(ex);}
    }
    void LoadDesign(string data){
        try{
            CancelPlacement();StopReplay();confirmSlot=-1;var tmp=D.Snapshot();D.Restore(data);D.Commit(tmp);compare=tmp;Say("已应用  ·  可撤销");
        }catch(Exception ex){Say("方案不兼容或文件已损坏");Debug.LogWarning(ex.Message);}
    }
    void ReadDesign(int i){
        try{LoadDesign(File.ReadAllText(SaveFile(i)));}
        catch(IOException){Say("这个位置还没有方案");}
        catch(UnauthorizedAccessException){Say("无法读取该方案");}
    }
}
