using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class Tour {
    static readonly Color Umber=new Color(.102f,.117f,.12f,.93f),Rice=new Color(.973f,.966f,.937f,.985f),
        Tea=new Color(.956f,.82f,.58f),Flax=new Color(.917f,.898f,.847f),Clay=new Color(.68f,.236f,.15f),
        Spruce=new Color(.095f,.277f,.258f),Jade=new Color(.27f,.787f,.657f);
    static readonly string[] groups={"全部","坐具","桌几","床具","柜架","陈设","地毯","摆件","挂画"};
    static readonly string[] modeName={"返回漫游","家居装修","风格方案","开发者"};
    static readonly string[] copy={"胡桃木  /  青瓷  /  棉麻","象牙白  /  鎏金  /  雾蓝","烟熏木  /  岩板  /  焦糖皮"};
    static readonly Color[] colours={
        new Color(.37f,.207f,.144f),new Color(.191f,.367f,.334f),new Color(.905f,.833f,.711f),
        new Color(.858f,.788f,.642f),new Color(.652f,.474f,.23f),new Color(.38f,.504f,.59f),
        new Color(.193f,.158f,.139f),new Color(.678f,.302f,.16f),new Color(.674f,.638f,.566f)};
    readonly List<Furnishing> cataloguePage=new List<Furnishing>();
    readonly List<Placement> currentList=new List<Placement>();
    bool onlyIssues;
    bool OverPanel(Vector2 p){
        float right=tool==1?W:W-380;
        if(p.y<85||p.y<145&&p.x<565||tool!=1&&p.x>W-377)return true;
        if(selection==null)return tool==1&&p.y>H-199;
        return (p.y>H-112&&p.x<Mathf.Min(768,right-6))||
               (p.x>right-143&&p.x<right&&Mathf.Abs(p.y-H*.5f)<141);
    }
    void SelectedHUD(float right){
        float x=right-136,y=H*.5f-135;
        var f=D.Spec[selection.key];
        bool valid=problem.Length==0;
        Block(x,y,116,270,Umber,13);
        bool Action(int row,string label,string key,bool enabled=true){
            float top=y+8+row*64;
            bool hot=R(x+7,top,102,60).Contains(pointer);
            if(hitTest)return hot&&enabled;
            bool primary=row==0&&enabled;
            if(primary||hot&&enabled)Block(x+7,top,102,60,primary?(hot?Jade:Tea):new Color(1,1,1,.13f),9);
            Color text=primary?Ink:enabled?Paper:new Color(.7f,.69f,.64f);
            C(x+7,top+2,102,33,label,19,text,true);
            C(x+7,top+32,102,23,key,14,primary?Spruce:enabled?Tea:text);
            return false;
        }
        if(Action(0,"确认","Enter",valid)){Accept();return;}
        if(Action(1,"取消","Esc")){CancelPlacement();return;}
        if(Action(2,"旋转",f.Wall?"自动贴墙":"R   45°",!f.Wall)){Turn(Reversed?-45:45);return;}
        if(Action(3,"收纳","Del")){StoreItem();return;}
        float w=Mathf.Min(736,right-36),b=H-109;
        Block(18,b,w,91,Umber,12);
        Text(37,b+4,w-372,42,D.Title(selection)+"    "+Mathf.Repeat(selection.yaw,360).ToString("F0")+"°",19,Paper,true);
        if(InteriorDesign.Varies(f)&&Chip(w-295,b+7,116,35,selection.style<0?"随房间":InteriorDesign.Names[selection.style])){AdjustLook();return;}
        if(!f.Wall&&Chip(w-176,b+7,91,35,UseGrid?"吸附  G":"自由  G")){ToggleGrid();return;}
        if(!f.Wall&&Chip(w-82,b+7,92,35,"找空位")){Repair();return;}
        string tip=f.Wall?"拖动画框贴墙":twisting?"拖动圆环旋转，松开后确认":f.Small?"拖到桌面或柜面    拖圆环旋转":UseGrid?"拖家具移动    拖圆环旋转    按住 Alt 自由微调":"拖家具移动    拖圆环旋转    按 G 开启吸附";
        Text(37,b+45,w-40,34,valid?tip:problem,16,valid?Tea:new Color(1,.59f,.413f),true);
    }
    bool Chip(float x,float y,float w,float h,string label,bool current=false,int size=16){
        bool active=R(x,y,w,h).Contains(pointer);
        if(hitTest)return active;
        if(current||active)Block(x,y,w,h,current?Tea:new Color(1,1,1,.12f),7);
        C(x,y,w,h,label,size,current?Ink:Paper,current);return false;
    }
    void DesignPanel(){
        float right=tool==1?W:W-380;
        Block(18,16,W-36,60,Umber,12);Seal(33,25);
        Text(89,18,155,56,"云 庭",24,Paper,true,TextAnchor.MiddleLeft,true);
        float mid=Mathf.Max(149,Mathf.Min(W*.5f-243,W-852));
        for(int t=0;t<4;t++)if(Chip(mid+t*121,25,116,42,modeName[t],t==tool,18)){
            if(t==0)ExitDesign();else EnterDesign(t);return;
        }
        if(Chip(W-349,25,105,42,TimeName+"   L")){ToggleTime();return;}
        if(Chip(W-236,25,96,42,"撤销")){DesignHistory(false);return;}
        if(Chip(W-135,25,94,42,"重做")){DesignHistory(true);return;}
        Block(18,91,405,49,Umber,9);
        if(Chip(24,96,45,39,"‹",false,29)){VisitDesign(designRoom-1);return;}
        C(68,94,158,42,InteriorDesign.Rooms[designRoom],17,Paper,true);
        if(Chip(226,96,45,39,"›",false,29)){VisitDesign(designRoom+1);return;}
        Block(279,102,1,26,new Color(.8f,.83f,.76f,.42f));
        if(Chip(288,96,128,39,topView?"透视   V":"俯视   V",topView)){Overhead();return;}
        Block(431,91,128,49,Umber,9);
        if(Chip(436,96,118,39,"在这里走")){WalkFromRoom();return;}
        if(!hitTest&&selection!=null&&D.Spec[selection.key].Wall)Outline(selection);
        if(tool==2)SchemePanel();
        if(tool==1&&selection==null)Shelf();
        if(tool==3)AuditPanel();
        float b=H-(tool==1&&selection==null?200:18);
        if(selection!=null){
            SelectedHUD(right);
        }else if(right>600){
            Block(18,b-46,Mathf.Min(643,right-34),43,Umber,8);
            Text(36,b-46,Mathf.Min(610,right-70),43,"拖空白转向    WASD 移动    Q / E 升降    滚轮变焦    Tab 返回漫游",16,Paper);
        }
        if(!hitTest&&feedbackUntil>Now){
            float w=Mathf.Min(500,feedback.Length*19+55);
            Block((right-w)*.5f,160,w,46,Umber,22);C((right-w)*.5f,160,w,46,feedback,17,Paper,true);
        }
    }
    void Outline(Placement p){
        var f=D.Spec[p.key];var rot=Quaternion.Euler(0,p.yaw,0);
        var c=problem!=""?new Color(1,.313f,.146f):pending!=null?Jade:Tea;
        Vector2 previous=Vector2.zero;
        int n=f.round?36:4;
        for(int i=0;i<=n;i++){
            float a=i*Mathf.PI*2/n;
            Vector3 local=f.round?new Vector3(Mathf.Cos(a)*f.w*.5f,.012f,Mathf.Sin(a)*f.d*.5f):
                        new Vector3((i%4<2?-.5f:.5f)*f.w,.012f,(i%4==1||i%4==2?.5f:-.5f)*f.d);
            var q=cam.WorldToScreenPoint(p.P+rot*local);if(q.z<=.12f)return;
            Vector2 now=new Vector2(q.x/scale,H-q.y/scale);
            if(i>0)Line(previous,now,c,2.5f);previous=now;
        }
    }
    void SchemePanel(){
        float x=W-359,y=92;
        Block(x-9,y,350,742,Rice,12);
        Text(x+14,y+13,241,40,"风格与存档",24,Ink,true,TextAnchor.MiddleLeft,true);
        Text(x+14,y+54,305,24,"保留家具位置，单件指定的风格不变",15,Muted);
        if(Button(x+14,y+93,144,39,"整栋住宅",allRooms))allRooms=true;
        if(Button(x+166,y+93,150,39,"仅当前区域",!allRooms))allRooms=false;
        for(int s=0;s<3;s++){
            float b=y+149+86*s;
            bool active=allRooms?D.Plan.styles.All(v=>v==s):D.Plan.styles[designRoom]==s;
            bool hover=R(x+12,b,305,76).Contains(pointer);
            if(hitTest&&hover){SwitchLook(s);return;}
            Block(x+12,b,305,76,active?Spruce:hover?Flax:Soft,8);
            for(int k=0;k<3;k++)Block(x+24+16*k,b+12,16,52,colours[s*3+k],2);
            Text(x+88,b+6,182,34,InteriorDesign.Names[s],19,active?White:Ink,true);
            Text(x+88,b+39,218,26,copy[s],14,active?Paper:Muted);
            if(active)C(x+269,b+5,42,34,"已选",13,Tea,true);
        }
        if(Button(x+14,y+417,144,39,"上套对比")){if(compare!=null)LoadDesign(compare);else Say("先切换一套风格");return;}
        if(Button(x+166,y+417,150,39,"恢复初始")){LoadDesign(D.Factory);return;}
        Block(x+14,y+479,302,1,Flax);
        Text(x+14,y+490,310,35,"本地方案",19,Ink,true);
        for(int i=0;i<3;i++){
            float a=y+535+56*i;
            string path=SaveFile(i);
            bool exists=File.Exists(path);
            Text(x+14,a,151,36,(i+1).ToString("00")+"   "+(exists?File.GetLastWriteTime(path).ToString("MM/dd  HH:mm"):"空白"),15,Ink);
            if(Button(x+169,a,69,36,confirmSlot==i?"覆盖":"保存",confirmSlot==i,15)){SaveDesign(i);return;}
            if(Button(x+245,a,70,36,"载入",false,15)){ReadDesign(i);return;}
        }
    }
    void Symbol(float x,float y,Furnishing f){
        if(hitTest)return;
        if(samples.TryGetValue(f.id+":"+ShelfLook,out var tex)&&tex){
            var r=R(x-5,y-10,56,56);
            draw.mainTexture=tex;draw.SetVector("_Round",new Vector4(0,0,0,3));draw.SetPass(0);
            Quad(r.min,new Vector2(r.xMax,r.yMin),r.max,new Vector2(r.xMin,r.yMax),White);return;
        }
        Color wood=Spruce,fill=new Color(.773f,.604f,.397f);
        void Tile(float l,float h,float w,float d,Color colour,float rad=1)=>Block(x+l,y+h,w,d,colour,rad);
        if(f.Rug||f.Wall){
            Tile(2,3,39,32,wood,3);Tile(5,6,33,26,Paper,1);Tile(10,11,23,16,fill,f.Wall?8:2);
            Tile(14,14,15,10,wood,4);
        }else if(f.category=="坐具"||f.category=="床具"){
            Tile(4,1,35,19,wood,7);Tile(7,4,29,16,fill,6);
            Tile(4,21,35,5,wood);Tile(7,25,3,10,wood);Tile(33,25,3,10,wood);
            Tile(0,14,6,12,wood,2);Tile(37,14,6,12,wood,2);
        }else if(f.category=="桌几"){
            Tile(2,11,39,6,wood,3);Tile(6,18,31,2,fill);
            Tile(7,20,3,14,wood);Tile(33,20,3,14,wood);Tile(16,3,10,7,fill,3);
        }else if(f.category=="柜架"){
            Tile(5,1,33,35,wood,3);Tile(8,4,12,28,Flax);Tile(23,4,12,28,Flax);
            Tile(16,14,2,7,fill);Tile(25,14,2,7,fill);
        }else{
            Tile(10,15,23,20,wood,9);Tile(16,10,11,9,wood);
            Tile(13,10,17,3,fill,1);Tile(5,0,13,8,wood,4);
            Tile(20,1,12,9,fill,5);
        }
    }
    void Shelf(){
        float y=H-181;
        Block(18,y,W-36,164,Rice,12);
        float gw=Mathf.Min(82,(W-376)/groups.Length);
        for(int i=0;i<groups.Length;i++){
            if(Button(32+i*gw,y+11,gw-5,35,groups[i],i==category,16,true)){category=i;listPage=0;return;}
        }
        if(Button(W-335,y+11,169,35,forcedLook<0?"款式  ·  跟随房间":"款式  ·  "+InteriorDesign.Names[forcedLook],false,15)){
            forcedLook=forcedLook==2?-1:forcedLook+1;return;
        }
        if(Button(W-157,y+11,120,35,snap?"吸附  10 cm":"自由摆放",snap,15)){ToggleGrid();return;}
        cataloguePage.Clear();
        foreach(var f in D.library)if(category==0||groups[category]==f.Group)cataloguePage.Add(f);
        int num=VisibleCount;
        float width=(W-143)/num;
        int pages=Mathf.Max(1,(cataloguePage.Count+num-1)/num);
        listPage=(listPage+pages)%pages;
        if(Button(29,y+61,36,85,"‹",false,25,true)){listPage=(listPage+pages-1)%pages;return;}
        if(Button(W-65,y+61,36,85,"›",false,25,true)){listPage=(listPage+1)%pages;return;}
        for(int i=0;i<num;i++){
            int ix=listPage*num+i;if(ix>=cataloguePage.Count)break;
            var f=cataloguePage[ix];float x=72+width*i;
            bool hot=R(x,y+56,width-6,93).Contains(pointer);
            if(hitTest&&hot){Begin(f);return;}
            Block(x,y+56,width-6,95,hot?Flax:Soft,7);
            Symbol(x+13,y+70,f);
            Text(x+70,y+77,width-79,24,"余 "+(f.cap-D.Count(f)),14,Muted);
            string label=InteriorDesign.Title(f,ShelfLook);
            Text(x+13,y+110,width-24,33,label,16,Ink,true);
        }
        for(int i=0;i<pages;i++)Block(W*.5f+(i-pages*.5f)*17,y+155,13,3,i==listPage?Green:Flax,1);
    }
    string Audit(Placement p)=>D.Conflict(p);
    void FocusItem(Placement p){
        if(pending!=null&&p!=selection){Say("先确认摆放或按 Esc 取消");return;}
        StopReplay();topView=true;
        if(pending==null){
            string id=p.id;VisitDesign(InteriorDesign.Room(p.P));
            var found=D.Get(id);if(found==null)return;
            PickItem(found);
        }else{chosenFloor=p.Floor;workPitch=90;workYaw=0;}
        editorEye=p.P+new Vector3(.44f,0,0);editorEye.y=InteriorDesign.Bases[p.Floor]+4.8f;
        workZoom=50;RefreshEye();Validate();
    }
    void AuditPanel(){
        float x=W-359,y=92;
        Block(x-9,y,350,776,Rice,12);
        Text(x+13,y+10,290,43,"场景检查",24,Ink,true,TextAnchor.MiddleLeft,true);
        Text(x+13,y+53,311,25,D.Plan.items.Count+" 件在场    /    "+home.doors.Count+" 扇门    /    "+(home.triangleCount/10000f).ToString("F0")+" 万面",15,Muted);
        if(Button(x+13,y+91,145,37,"本层物件",!onlyIssues)){onlyIssues=false;listPage=0;}
        if(Button(x+164,y+91,153,37,"全屋冲突",onlyIssues)){onlyIssues=true;listPage=0;}
        currentList.Clear();
        if(onlyIssues){
            foreach(var p in D.Plan.items)if(Audit(p)!="")currentList.Add(p);
        }else foreach(var p in D.Plan.items)if(p.Floor==chosenFloor)currentList.Add(p);
        int pages=Mathf.Max(1,(currentList.Count+7)/8);
        listPage=Mathf.Clamp(listPage,0,pages-1);
        for(int j=0;j<8;j++){
            int ix=j+listPage*8;if(ix>=currentList.Count)break;
            var p=currentList[ix];float b=y+142+j*51;
            string why=Audit(p);
            bool hot=R(x+12,b,304,47).Contains(pointer);
            if(hitTest&&hot){FocusItem(p);return;}
            if(hot||selection==p)Block(x+12,b,304,46,Flax,4);
            Text(x+19,b,242,23,D.Title(p),16,Ink,true);
            Text(x+19,b+22,277,19,why==""?string.Format("{0}层   X {1:F2}   Z {2:F2}   {3:F0}°",p.Floor+1,p.x,p.z,p.yaw):why,13,why==""?Muted:Clay);
            C(x+262,b-1,51,25,"定位",14,Spruce,true);
        }
        if(currentList.Count==0)C(x+15,y+242,295,50,"未发现布局冲突",18,Spruce,true);
        if(Button(x+13,y+555,81,36,"上一页",false,15)){listPage=Math.Max(0,listPage-1);return;}
        C(x+93,y+554,142,36,(listPage+1)+"  /  "+pages,16,Muted);
        if(Button(x+234,y+555,83,36,"下一页",false,15)){listPage=Math.Min(pages-1,listPage+1);return;}
        if(Button(x+14,y+609,148,42,"门扇回放")){PlayConflict();return;}
        if(Button(x+169,y+609,148,42,"就近移位",true)){Repair();return;}
        if(Button(x+14,y+661,303,36,pending==null?"演示  ·  边几挡住入户门":"取消摆放，恢复原布局",false,15)){
            if(pending==null)DemoConflict();else CancelPlacement();return;
        }
        Text(x+14,y+700,302,27,"红色表示冲突，可回放或就近移位。",15,Muted);
        Text(x+14,y+731,310,29,"帧耗时  "+(Time.smoothDeltaTime*1000).ToString("F1")+" ms   ·   "+Screen.width+" × "+Screen.height,15,Ink,true);
    }
}
