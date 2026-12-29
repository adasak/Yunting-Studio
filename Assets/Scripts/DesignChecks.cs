using System;
using System.IO;
using System.Linq;
using UnityEngine;

public sealed partial class Tour
{
    void DesignChecks(string folder){
        string before=D.Snapshot();
        void Must(bool ok,string reason){if(!ok)throw new Exception("STUDIO "+reason);}
        void CaptureUI(string view){
            feedbackUntil=0;toastUntil=0;forceView=false;
            UpdateSamples(12);StepGizmo();
            RenderSample(folder,"studio_"+view,1600,900);
        }
        try{
            menu=false;home.Quality(2);
            for(int s=0;s<3;s++){
                D.ApplyStyle(-1,s);
                foreach(var p in D.Plan.items)Must(D.Conflict(p)=="","initial "+p.id+" "+D.Conflict(p));
                foreach(var d in home.doors){d.Set(0);d.target=0;}
                CheckDiningPath();StartGuide(0);
                for(int tick=0;guiding&&tick<9500;tick++){GuideTick(1f/60);TickDoors(1f/60);}
                Must(routeComplete,"style gallery and stairs "+s);
                var vase=D.Get("@vase");
                var pick=D.Pick(new Ray(vase.P+Vector3.up*1.8f,Vector3.down),out _,2f,0);
                Must(pick!=null&&pick.id==vase.id,"real mesh pick "+s);
                Debug.Log("STUDIO walk, kitchen slider and pick "+InteriorDesign.Names[s]+" OK");
            }
            foreach(var d in home.doors){d.Set(0);d.target=0;}
            D.Restore(before);
            Go(6,false);EnterDesign(2,false);home.SetLighting(0,Vector4.one);
            SwitchLook(1);CaptureUI("schemes");
            Must(D.Plan.styles.All(v=>v==1),"whole style");
            allRooms=false;SwitchLook(2);Must(D.Plan.styles[0]==2&&D.Plan.styles[1]==1,"room override");
            D.Back(false);Must(D.Plan.styles[0]==1,"undo scheme");
            D.Back(true);Must(D.Plan.styles[0]==2,"redo scheme");
            EnterDesign(1);category=7;CaptureUI("editing");
            var desk=D.Get("@C/table");var tea=D.Get("@teapot");
            float old=Vector3.Distance(desk.P,tea.P);
            var origin=desk.P;var teastart=tea.P;
            D.Move(desk,origin+Vector3.right*.12f,76);
            Must(Vector3.Distance(teastart,tea.P)>.02f&&Mathf.Abs(Vector3.Distance(desk.P,tea.P)-old)<.001f,"linked movement");
            D.Move(desk,origin,0);Must((tea.P-teastart).magnitude<.001f,"local transform");
            var f=D.Spec["@D/jade"];
            Begin(f);Must(selection!=null,"spawn table");
            drag=false;D.Move(selection,new Vector3(6.36f,.005f,7.15f),0);Validate();
            if(problem!="")Repair();
            Must(problem=="","free side table "+problem);
            string key=selection.id;Accept();
            Begin(D.Spec["@D/iris"]);Must(selection!=null,"create porcelain");
            var host=D.Get(key);
            drag=false;Place(new Ray(host.P+Vector3.up*2,Vector3.down));
            Must(selection.parent==key&&problem=="","tabletop support "+problem);
            string child=selection.id;Accept();
            D.Move(host,host.P+Vector3.left*.04f,90);
            Must(D.Supported(D.Get(child),host),"child followed the table");
            D.Sync();
            string config=D.Snapshot();File.WriteAllText(Path.Combine(folder,"studio-layout.json"),config);
            D.Restore(File.ReadAllText(Path.Combine(folder,"studio-layout.json")));
            Must(D.Get(child).parent==key,"layout reload");
            D.Remove(D.Get(key));Must(D.Get(child)==null,"store as group");
            D.Back(false);Must(D.Get(child)!=null,"undo as group");
            D.Restore(before);
            VisitDesign(3);Begin(D.Spec["@D/art0"]);drag=false;
            Place(new Ray(new Vector3(7.1f,1.52f,1.52f),Vector3.down));
            Must(problem!="","floor cannot host wall art");
            foreach(var dir in new[]{Vector3.forward,Vector3.back,Vector3.right,Vector3.left}){
                for(int n=0;n<12;n++){
                    var pos=new Vector3(5.28f+n*.349f,1.567f,2.517f);
                    Place(new Ray(pos,dir));
                    if(problem=="")break;
                }
                if(problem=="")break;
            }
            Must(problem=="","wall mounting "+problem);
            Debug.Log("STUDIO placed framed artwork at "+selection.P);
            CancelPlacement();
            VisitDesign(0);EnterDesign(3);
            DemoConflict();
            Must(D.collisionDoor!=null,"door sweep");
            StepReplay(.58f);Must(replay!=null,"replay");
            onlyIssues=true;CaptureUI("conflict");StopReplay();
            Repair();Must(problem=="","repair "+problem);
            Accept();onlyIssues=false;
            D.Restore(before);
            topView=false;VisitDesign(0);Overhead();CaptureUI("plan");
            EnterDesign(1);
            var chair=D.Get("@C/c2");var original=chair.P;float was=chair.yaw;
            PickItem(chair);
            editorEye=original+Vector3.up*5.3f;workZoom=42;RefreshEye();
            var seat=D.Spec[chair.key];float radius=Yunting.HomeGizmo.Radius(seat.w,seat.d);
            Vector3 ScreenHandle(float angle)=>cam.WorldToScreenPoint(RingCenter+Quaternion.Euler(0,angle,0)*Vector3.forward*radius);
            snap=false;Must(GrabRing(ScreenHandle(170)),"ring hit, top view");
            SpinRing(ScreenHandle(-151));Must(Mathf.Abs(Mathf.DeltaAngle(was,chair.yaw)-39)<.1f&&chair.P==original,"ring wrap");
            CaptureUI("ring");CancelPlacement();
            Must(D.Get("@C/c2").P==original&&D.Get("@C/c2").yaw==was,"rollback rotation");
            topView=false;VisitDesign(3);snap=false;Begin(D.Spec["@C/c0"]);drag=false;
            Must(selection!=null,"inventory after dining chairs");
            Vector3 projected=cam.WorldToViewportPoint(selection.P);
            Must(projected.z>0&&projected.x>.05f&&projected.x<.92f&&projected.y>.09f&&projected.y<.91f,"stock in front of camera");
            var focus=new Vector3(7.25f,.003f,3.05f);
            D.Move(selection,focus,0);Validate();Must(problem=="","hall chair "+problem);
            editorEye=new Vector3(6.7f,1.53f,1.12f);workZoom=54;
            workYaw=16;workPitch=26;RefreshEye();
            Vector3 clicked=focus+new Vector3(.18f,.398f,.082f);
            Vector3 offset=new Vector3(.13f,0,-.06f);
            StartMove(cam.WorldToScreenPoint(clicked),clicked,true);
            Place(cam.ScreenPointToRay(cam.WorldToScreenPoint(clicked+offset)));
            Must(Vector2.Distance(new Vector2(selection.x,selection.z),new Vector2(focus.x+.13f,focus.z-.06f))<.004f,"dragged off centre, mouse anchor preserved");
            D.Move(selection,focus,0);Validate();drag=anchored=false;
            Must(GrabRing(ScreenHandle(123)),"ring hit, perspective");
            SpinRing(ScreenHandle(161));Must(Mathf.Abs(selection.yaw-38)<.1f&&selection.P==focus,"free rotation 38");
            twisting=false;CaptureUI("move");drag=hasDragged=true;CaptureUI("sliding");drag=false;
            snap=true;Must(GrabRing(ScreenHandle(161)),"second handle");SpinRing(ScreenHandle(168));
            Must(Mathf.Abs(selection.yaw-45)<.1f&&selection.P==focus,"angle snap 45");twisting=false;
            void Press(int slot){
                pointer=new Vector2(W-80,H*.5f-95+slot*64)*scale;
                Must(OverPanel(pointer/scale),"side bar hit "+slot);
                hitTest=true;try{DesignPanel();}finally{hitTest=false;}
            }
            string added=selection.id;
            Press(0);Must(selection==null&&D.Get(added)!=null,"confirm dragged chair");
            PickItem(D.Get(added));Press(2);
            Must(Mathf.Abs(selection.yaw-90)<.005f,"rotate action +45");Press(1);
            Must(selection==null&&D.Get(added).yaw==45,"cancel restores 45");
            PickItem(D.Get(added));Press(2);Press(3);Must(D.Get(added)==null,"store after rotation");
            D.Back(false);Must(D.Get(added)!=null&&D.Get(added).yaw==45,"undo store");
            D.Restore(before);VisitDesign(1);category=1;snap=false;
            var sofa=D.library.First(item=>item.model=="sofa");var names=new System.Collections.Generic.HashSet<string>();
            for(int s=0;s<3;s++){
                pointer=new Vector2(-1,-1);
                D.ApplyStyle(-1,s);names.Add(InteriorDesign.Title(sofa,s));CaptureUI("seat"+s);
            }
            Must(names.Count==3,"sofa name by style");
            D.Restore(before);Debug.Log("STUDIO grab offset, wrap +39, free +38, snap 45, action clicks, undo store, distinct sofa titles PASS");
            for(int i=0;i<pivots.Length;i++){
                VisitDesign(i);WalkFromRoom();
                Must(tool==0&&Level==levels[i]&&!Blocked(feet),"no standing room "+i);
                EnterDesign(1,false);
            }
            Debug.Log("STUDIO room walk 13/13 OK");
            Debug.Log("STUDIO PASS style, inventory, attachment, save/load, undo/redo, door sweep, replay, repair");
        }finally{
            allRooms=true;onlyIssues=false;ExitDesign();D.Restore(before);Go(0,false);
        }
    }
}
