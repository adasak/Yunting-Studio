using UnityEngine;
using Guide=Yunting.HomeGizmo;

public sealed partial class Tour {
    Guide rotationGuide;
    bool twisting,anchored,fromShelf,panning;
    float grabHeight,turnLast,turnUnwrapped;
    Vector3 grabDelta,lastPan;
    bool Reversed=>Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
    bool UseGrid=>snap&&!Input.GetKey(KeyCode.LeftAlt)&&!Input.GetKey(KeyCode.RightAlt);
    void ToggleGrid(){
        snap=!snap;
        if(snap&&selection!=null){
            var f=D.Spec[selection.key];
            if(!f.Small&&!f.Wall){
                if(pending==null)pending=D.Snapshot();
                D.Move(selection,RoundFloor(selection.P),selection.yaw);Validate();
            }
        }
        Say(snap?"吸附    10 厘米 / 15°     Alt 暂时关闭":"自由摆放    1 厘米 / 1°");
    }
    Vector3 RoundFloor(Vector3 p){
        float n=UseGrid?10:100;
        p.x=Mathf.Round(p.x*n)/n;p.z=Mathf.Round(p.z*n)/n;return p;
    }
    Vector3 CameraDropPoint(){
        float y=InteriorDesign.Bases[chosenFloor];
        Ray ray=cam.ViewportPointToRay(new Vector3(.48f,topView?.48f:.37f,0));
        var p=pivots[designRoom];
        if(new Plane(Vector3.up,new Vector3(0,y,0)).Raycast(ray,out float depth)&&depth<(topView?28f:7.5f)){
            var hit=ray.GetPoint(depth);hit.y=y;
            if(InteriorDesign.Room(hit)==designRoom||topView)p=hit;
        }
        return RoundFloor(p);
    }
    float SurfaceScore(Placement item,Vector3 seed){
        Vector3 v=cam.WorldToViewportPoint(item.P+Vector3.up*D.Spec[item.key].support);
        float score=(seed-item.P).sqrMagnitude;
        if(v.z<.07f||v.x<.04f||v.x>.91f||v.y<.12f||v.y>.91f)score+=125;
        if(InteriorDesign.Room(item.P)!=designRoom)score+=10;
        return score;
    }
    // Search around the visible aim point only when taking a piece from stock.
    // While dragging, an invalid pose stays under the pointer until the user
    // corrects it. This keeps suggestions separate from direct manipulation.
    void SuggestInView(){
        var initial=selection.P;
        for(int i=0;i<=13;i++){
            int steps=i==0?1:i*6;
            for(int j=0;j<steps;j++){
                float theta=j*2f*Mathf.PI/steps;
                var p=RoundFloor(initial+new Vector3(Mathf.Cos(theta),0,Mathf.Sin(theta))*(.177f*i));
                var v=cam.WorldToViewportPoint(p+Vector3.up*.09f);
                if(v.z<.1f||v.x<.08f||v.x>.86f||v.y<.16f||v.y>.8f)continue;
                if(!topView&&InteriorDesign.Room(p)!=designRoom)continue;
                selection.P=p;if(D.Conflict(selection)=="")return;
            }
        }
        selection.P=initial;
    }
    void ResetGesture(){
        rotationGuide?.Hide();twisting=anchored=fromShelf=panning=drag=hasDragged=false;
    }
    Vector3 RingCenter=>selection.P+Vector3.up*(D.Spec[selection.key].Small?.012f:Guide.Lift);
    bool PointerAngle(Vector3 screen,bool onHandle,out float angle,bool occlusion=false){
        angle=0;
        if(selection==null)return false;
        var f=D.Spec[selection.key];if(f.Wall)return false;
        Vector3 center=RingCenter;
        var ray=cam.ScreenPointToRay(screen);
        if(!new Plane(Vector3.up,center).Raycast(ray,out float t)||t>36)return false;
        Vector3 v=ray.GetPoint(t)-center;
        if(v.sqrMagnitude<.003f)return false;
        if(onHandle){
            float radius=Guide.Radius(f.w,f.d);
            float error=Mathf.Abs(v.magnitude-radius);
            if(error>Mathf.Clamp(radius*.29f,.09f,.43f))return false;
            Vector3 handle=center+v.normalized*radius;
            Vector3 pixel=cam.WorldToScreenPoint(handle);
            if(pixel.z<=0||Vector2.Distance((Vector2)pixel,(Vector2)screen)>Mathf.Clamp(15*scale,12,22))return false;
            if(occlusion&&home.Structure(ray,out _,out _,t-.055f,cutHeight))return false;
        }
        angle=Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg;
        return true;
    }
    bool GrabRing(Vector3 screen){
        if(!PointerAngle(screen,true,out turnLast,true))return false;
        StopReplay();twisting=true;drag=anchored=panning=hasDragged=false;turnUnwrapped=selection.yaw;mouseAnchor=screen;
        return true;
    }
    void SpinRing(Vector3 screen){
        if(!twisting||!PointerAngle(screen,false,out float angle))return;
        if(!hasDragged&&((Vector2)(screen-mouseAnchor)).sqrMagnitude<9)return;
        hasDragged=true;turnUnwrapped+=Mathf.DeltaAngle(turnLast,angle);turnLast=angle;
        float step=UseGrid?15f:1f;
        float delta=Mathf.DeltaAngle(selection.yaw,Mathf.Round(turnUnwrapped/step)*step);
        if(Mathf.Abs(delta)>.0001f)Turn(delta);
    }
    void StepGizmo(){
        if(selection==null||tool==0||tool==2||D.Spec[selection.key].Wall){rotationGuide?.Hide();return;}
        if(rotationGuide==null)rotationGuide=new Guide(home.World);
        var f=D.Spec[selection.key];
        bool moving=drag&&hasDragged;
        bool hover=!moving&&!twisting&&PointerAngle(Input.mousePosition,true,out _);
        rotationGuide.Show(RingCenter-Vector3.up*Guide.Lift,f.w,f.d,selection.yaw,problem=="",twisting,hover,moving);
    }
    void StartMove(Vector3 screen,Vector3 point,bool hold){
        StopReplay();drag=true;anchored=hold;mouseAnchor=screen;hasDragged=false;
        if(!hold)return;
        grabHeight=Mathf.Min(point.y,cam.transform.position.y-.055f);
        var ray=cam.ScreenPointToRay(screen);
        if(!new Plane(Vector3.up,new Vector3(0,grabHeight,0)).Raycast(ray,out float d)){
            anchored=false;return;
        }
        grabDelta=selection.P-ray.GetPoint(d);
    }
    void HandlePlacementPointer(bool over){
        var mouse=Input.mousePosition;
        if(Input.GetMouseButtonDown(0)&&!over&&tool!=2&&!GrabRing(mouse)){
            var ray=cam.ScreenPointToRay(mouse);
            Placement hit=D.Pick(ray,out var depth,28f,chosenFloor);
            if(hit!=null&&home.Structure(ray,out _,out _,depth-.0025f,cutHeight))hit=null;
            if(selection!=null&&hit!=null&&hit.parent==selection.id)hit=selection;
            if(hit!=null&&(selection==null||selection==hit)){
                if(selection!=hit)PickItem(hit);
                StartMove(mouse,ray.GetPoint(depth),true);
            }else if(selection!=null){
                StartMove(mouse,Vector3.zero,false);hasDragged=true;Place(ray);
            }else {panning=true;lastPan=mouse;}
        }
        if(twisting){if(Input.GetMouseButton(0))SpinRing(mouse);else twisting=false;}
        if(drag&&!over&&selection!=null&&Input.GetMouseButton(0)){
            if(!hasDragged&&(mouse-mouseAnchor).sqrMagnitude>20)hasDragged=true;
            if(hasDragged)Place(cam.ScreenPointToRay(mouse));
        }
        if(!Input.GetMouseButton(0))drag=anchored=panning=false;
        if(Input.GetMouseButtonDown(1))lastPan=mouse;
        if(!drag&&!twisting&&(Input.GetMouseButton(1)||panning)){
            if(topView){
                float units=2*(editorEye.y-InteriorDesign.Bases[chosenFloor])*Mathf.Tan(workZoom*Mathf.Deg2Rad*.5f)/Screen.height;
                editorEye+=new Vector3(lastPan.x-mouse.x,0,lastPan.y-mouse.y)*units;
            }else{
                workYaw+=Input.GetAxisRaw("Mouse X")*sensitivity;
                workPitch=Mathf.Clamp(workPitch-Input.GetAxisRaw("Mouse Y")*sensitivity,-83,88);
            }
            lastPan=mouse;
        }
        if(!over&&!twisting&&Input.mouseScrollDelta.y!=0){
            if(selection!=null&&Reversed)Turn(Input.mouseScrollDelta.y);
            else workZoom=Mathf.Clamp(workZoom-4*Input.mouseScrollDelta.y,24,95);
        }
    }
}
