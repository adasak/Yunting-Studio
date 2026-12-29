using System;
using UnityEngine;

// All controls are drawn in a virtual 900-high design and rasterised at the actual screen's DPI.
public sealed partial class Tour
{
    const string Pref="walk.v1.";
    int grade=2;
    bool prefRoof;
    Font sans,title;
    Material draw;
    bool hitTest; Vector2 pointer;
    static readonly Color Paper=new Color(.972f,.965f,.93f),Ink=new Color(.09f,.19f,.19f),Green=new Color(.08f,.316f,.29f),
        Soft=new Color(.903f,.91f,.871f),Muted=new Color(.34f,.40f,.38f),Gold=new Color(.99f,.83f,.56f),
        Fog=new Color(.88f,.905f,.88f),Shade=new Color(.025f,.086f,.095f,.82f),White=Color.white;
    float scale,H,W;
    void ReadPrefs(){
        prefRoof=PlayerPrefs.GetInt(Pref+"roof",0)!=0;
        grade=Mathf.Clamp(PlayerPrefs.GetInt(Pref+"detail",SystemInfo.graphicsMemorySize>=6000?2:1),0,2);
        automatic=PlayerPrefs.GetInt(Pref+"auto",1)>0;
        sensitivity=Mathf.Clamp(PlayerPrefs.GetFloat(Pref+"turn",1.45f),.5f,3.2f);
        height=Mathf.Clamp(PlayerPrefs.GetFloat(Pref+"eye",1.62f),1.32f,1.9f);
        wallpaper=PlayerPrefs.GetInt(Pref+"wall",0);tiles=PlayerPrefs.GetInt(Pref+"floor",0);
        timber=PlayerPrefs.GetInt(Pref+"wood",0);fabric=PlayerPrefs.GetInt(Pref+"cloth",0);
    }
    void SavePrefs(){
        if(diagnostic)return;
        PlayerPrefs.SetInt(Pref+"roof",home.covered?1:0);
        PlayerPrefs.SetInt(Pref+"detail",grade);PlayerPrefs.SetInt(Pref+"auto",automatic?1:0);
        PlayerPrefs.SetFloat(Pref+"turn",sensitivity);PlayerPrefs.SetFloat(Pref+"eye",height);
        PlayerPrefs.SetInt(Pref+"wall",wallpaper);PlayerPrefs.SetInt(Pref+"floor",tiles);
        PlayerPrefs.SetInt(Pref+"wood",timber);PlayerPrefs.SetInt(Pref+"cloth",fabric);
        PlayerPrefs.Save();
    }
    void SetupGraphics(){
        sans=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Microsoft YaHei UI","SimHei","SimSun","Arial"},22);
        title=Font.CreateDynamicFontFromOSFont(new[]{"STZhongsong","SimSun","Microsoft YaHei"},52);
        draw=new Material(Resources.Load<Shader>("YT/Overlay"));
        cam.gameObject.AddComponent<InteriorLens>().overlay=Composite;
    }
    // Same pixel-space renderer on the monitor and in off-screen player checks.
    void Composite(Camera view)
    {
        if(view!=cam || forceView || draw==null)return;
        var srgb=GL.sRGBWrite;
        GL.PushMatrix();
        try {
            GL.sRGBWrite=true;
            GL.LoadPixelMatrix(0,view.pixelWidth,view.pixelHeight,0);
            DrawFrame(view.pixelWidth,view.pixelHeight);
        }finally{GL.PopMatrix();GL.sRGBWrite=srgb;}
    }
    void ActionAt(Vector2 at)
    {
        if(!menu)return;
        hitTest=true;pointer=at;
        try{Menu();}finally{hitTest=false;}
    }
    Rect R(float x,float y,float w,float h){return new Rect(Mathf.Round(x*scale),Mathf.Round(y*scale),Mathf.Round(w*scale),Mathf.Round(h*scale));}
    static void V(float x,float y,Vector2 uv){GL.TexCoord2(uv.x,uv.y);GL.Vertex3(x,y,0);}
    static void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color){
        GL.Begin(GL.QUADS);GL.Color(color);
        V(a.x,a.y,Vector2.zero);V(b.x,b.y,Vector2.right);V(c.x,c.y,Vector2.one);V(d.x,d.y,Vector2.up);GL.End();
    }
    void Block(float x,float y,float w,float h,Color c,float radius=0){
        if(hitTest||w<=0||h<=0)return;
        var r=R(x,y,w,h);
        draw.SetVector("_Round",new Vector4(r.width,r.height,radius*scale,radius<0?2:0));
        draw.SetPass(0);
        Quad(r.min,new Vector2(r.xMax,r.yMin),r.max,new Vector2(r.xMin,r.yMax),c);
    }
    void Text(float x,float y,float w,float h,string s,int size,Color c,bool bold=false,TextAnchor a=TextAnchor.MiddleLeft,bool serif=false){
        if(hitTest||String.IsNullOrEmpty(s))return;
        var r=R(x,y,w,h);
        Font f=serif?title:sans;
        int px=Mathf.Max(10,Mathf.RoundToInt(size*scale));
        var style=bold?FontStyle.Bold:FontStyle.Normal;
        f.RequestCharactersInTexture(s,px,style);
        int length=0;
        for(int i=0;i<s.Length;i++)if(f.GetCharacterInfo(s[i],out var g,px,style))length+=g.advance;
        if(length>r.width&&size>12){
            Text(x,y,w,h,s,size-1,c,bold,a,serif);return;
        }
        float tx=r.x+(a==TextAnchor.MiddleCenter?Mathf.Round((r.width-length)*.5f):0);
        float baseLine=Mathf.Round(r.center.y+px*.36f);
        draw.mainTexture=f.material.mainTexture;
        draw.SetVector("_Round",new Vector4(0,0,0,1));draw.SetPass(0);GL.Begin(GL.QUADS);GL.Color(c);
        for(int i=0;i<s.Length;i++){
            CharacterInfo info;
            if(!f.GetCharacterInfo(s[i],out info,px,style))continue;
            float l=tx+info.minX,ri=tx+info.maxX,t=baseLine-info.maxY,b=baseLine-info.minY;
            V(l,t,info.uvTopLeft);V(ri,t,info.uvTopRight);V(ri,b,info.uvBottomRight);V(l,b,info.uvBottomLeft);
            tx+=info.advance;
        }
        GL.End();
    }
    void C(float x,float y,float w,float h,string s,int size,Color c,bool bold=false){Text(x,y,w,h,s,size,c,bold,TextAnchor.MiddleCenter);}
    void Line(Vector2 a,Vector2 b,Color c,float thick=2){
        if(hitTest)return;
        var v=(b-a).normalized;var p=new Vector2(-v.y,v.x)*thick*.5f;
        draw.SetVector("_Round",Vector4.zero);draw.SetPass(0);
        Quad((a+p)*scale,(b+p)*scale,(b-p)*scale,(a-p)*scale,c);
    }
    bool Button(float x,float y,float w,float h,string s,bool on=false,int size=17,bool bare=false){
        bool hot=R(x,y,w,h).Contains(pointer);
        if(hitTest)return hot;
        if(!bare||hot||on)Block(x,y,w,h,on?(hot?new Color(.1f,.41f,.38f):Green):hot?new Color(.812f,.86f,.815f):Soft,6);
        C(x,y,w,h,s,size,on?White:Ink,on);
        return false;
    }
    void Badge(float x,float y,float w,string text){
        Block(x,y,w,34,new Color(.94f,.94f,.87f,.96f),5);
        C(x,y,w,33,text,16,Ink,true);
    }
    void Seal(float x,float y){
        Block(x,y,41,41,new Color(.62f,.25f,.16f),6);
        var c=new Color(1f,.92f,.75f);
        Line(new Vector2(x+6,y+19),new Vector2(x+20,y+9),c,2.5f);
        Line(new Vector2(x+20,y+9),new Vector2(x+35,y+19),c,2.5f);
        Block(x+6,y+21,29,2,c);Block(x+12,y+23,2,9,c);Block(x+27,y+23,2,9,c);Block(x+7,y+31,27,2,c);
    }
    void DrawFrame(float wide,float high)
    {
        scale=Mathf.Min(high/900f,wide/1080f);
        W=wide/scale;H=high/scale;
        if(menu)pointer=new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y);
        if(!ready){
            Block(0,0,W,H,new Color(.034f,.108f,.117f));
            Seal(W*.5f-20.5f,H*.5f-115);
            Text(0,H*.5f-66,W,78,"云 庭",55,Paper,true,TextAnchor.MiddleCenter,true);
            C(0,H*.5f+24,W,34,"山 居 漫 游",17,Gold);
            Block(W*.5f-132,H*.5f+99,264,2,new Color(1,1,1,.18f));
            Block(W*.5f-132,H*.5f+99,264*Mathf.Clamp01(.04f+loading),2,Gold);
            C(0,H*.5f+123,W,75,failure==""?"正在准备庭院和房间":"场景载入失败，请解压整个文件夹后重试",16,Fog);return;
        }
        if(tool!=0){
            pointer=new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y);
            DesignPanel();return;
        }
        if(menu){Menu();return;}
        if(!hidden||measuring)HUD();
        if(toastUntil>Now && !hidden){
            float w=Mathf.Clamp(toast.Length*18+62,205,620);
            Block((W-w)/2,45,w,46,Shade,22);C((W-w)/2,45,w,46,toast,17,White);
        }
    }
    void HUD()
    {
        string place=Location();
        float topWidth=place.Length>6?232:201;
        Block(28,26,topWidth,70,Shade,9);
        Seal(42,40);
        Text(98,33,topWidth-82,30,place,19,White,true);
        Text(98,61,topWidth-72,25,TimeName+"    /    "+(home.covered?"全盖门厅":"开敞露台"),14,Gold);
        Block(W-195,26,168,49,Shade,9);Badge(W-183,33.5f,48,"Tab");C(W-128,26,88,49,"漫游菜单",17,White,true);
        if(!guiding&&!measuring&&Now<firstHints){
            Block(W-195,83,168,42,Shade,8);
            C(W-195,83,168,42,"B  装修    P  方案",16,White);
        }
        if(guiding){
            Block(W/2-187,H-100,374,63,Shade,9);
            C(W/2-187,H-95,374,42,"自动参观中     ·     按 G 或方向键接手",17,White);
            Block(W/2-158,H-52,316,3,new Color(.9f,.84f,.64f,.24f),1);
            Block(W/2-158,H-52,316*corner/Mathf.Max(1,path.Count),3,Gold,1);return;
        }
        float cx=W*.5f,cy=H*.5f;
        Block(cx-4,cy-4,8,8,new Color(.015f,.06f,.055f,.76f),4);
        Block(cx-2.4f,cy-2.4f,4.8f,4.8f,White,3);
        if(measuring){
            TapeUI();
            return;
        }
        string action="";
        if(seated)action="起身";
        else if(hoverSeat>=0)action="坐下  ·  "+home.decor.Title(home.decor.Get(SeatId(hoverSeat)));
        else if(doorIndex>=0){
            var d=home.doors[doorIndex];
            action=(d.target>.5f?"关门":"开门")+"  ·  "+(doorIndex<2?"入户双门":d.leaf.name);
        }
        if(action.Length>0){
            float w=action.Length*18+89;
            Block(cx-w/2,cy+50,w,49,Shade,9);Badge(cx-w/2+9,cy+57,37,"E");
            Text(cx-w/2+58,cy+50,w-63,49,action,17,White,true);
        }
        string help=fly?"WASD 飞行     Q 下降     E 上升     Shift 加速     空格落地":
            Now<firstHints?"WASD 行走     鼠标转头     E 互动     G 自动参观     空格飞行     L 时段     H 隐藏界面":"";
        if(help.Length>0){
            float w=fly?494:760;
            Block(cx-w/2,H-79,w,47,Shade,8);C(cx-w/2,H-79,w,47,help,17,White);
        }
    }
    void TapeUI(){
        if(tapePoints>0){
            var va=cam.WorldToScreenPoint(tapeA);
            var vb=cam.WorldToScreenPoint(tapeB);
            Vector2 a=new Vector2(va.x/scale,H-va.y/scale),b=new Vector2(vb.x/scale,H-vb.y/scale);
            if(va.z>0){Block(a.x-5,a.y-5,10,10,Gold,5);
                if(tapePoints==1)Line(a,new Vector2(W/2,H/2),Gold);
                if(tapePoints==2&&vb.z>0){Line(a,b,Gold,3);Block(b.x-5,b.y-5,10,10,Gold,5);}
            }
        }
        string tip=tapePoints==2?"两点直线距离    "+Vector3.Distance(tapeA,tapeB).ToString("F3")+" 米     ·     左键重测":"左键选择"+(tapePoints==0?"起点":"终点");
        Block(W/2-248,H-126,496,90,Shade,9);
        C(W/2-248,H-122,496,47,tip,20,White,true);
        C(W/2-248,H-79,496,30,"模型参考尺寸     /     右键清除     M 退出测量",15,Gold);
    }
    static readonly string[] tabs={"去哪里","外观与灯光","操作与设置"};
    static readonly string[] sections={"庭院","一层","二层","三层","室外","飞行"};
    static readonly int[] map={0,1,2,4,5,6,7,8,9,10,11,13,3,12,14,15,16,17};
    void Menu(){
        float p=W-572,y=(H-900)*.5f,x=p+35;
        Block(0,H-340,p,341,new Color(.015f,.045f,.046f,.86f),-1);
        Block(p-1,0,574,H,Paper);
        float chip=Mathf.Min(154,(p-100)/3);
        if(Button(44,H-229,chip,47,"B    家居装修",false,17)){EnterDesign(1);return;}
        if(Button(54+chip,H-229,chip,47,"P    风格方案",true,17)){EnterDesign(2);return;}
        if(Button(64+chip*2,H-229,chip,47,"F2    开发者",false,17)){EnterDesign(3);return;}
        Seal(44,H-158);
        Text(99,H-174,360,70,"云 庭",44,White,true,TextAnchor.MiddleLeft,true);
        Text(46,H-95,p-62,46,Location()+"    /    "+TimeName+"    /    "+(home.covered?"B  全盖门厅":"A  开敞露台"),19,White);
        Text(x,y+22,333,46,"山居漫游",29,Ink,true,TextAnchor.MiddleLeft,true);
        if(Button(x+389,y+25,112,38,"继续  Esc",false,16,true)){Pause(false);return;}
        for(int i=0;i<3;i++){
            float xx=x+i*170;
            if(Button(xx,y+87,161,44,tabs[i],i==tab,18))tab=i;
        }
        if(tab==0){
            Text(x,y+151,495,32,pausedByFocus?"漫游已暂停，选择地点或继续行走":"选择地点可直接到达",17,Muted);
            for(int row=0;row<6;row++){
                float yy=y+197+row*68;
                Text(x,yy,61,53,sections[row],16,Muted,true);
                for(int i=0;i<3;i++){
                    int k=map[row*3+i];
                    if(Button(x+64+148*i,yy,140,53,points[k].name)){
                        Go(k);Pause(false);return;
                    }
                }
            }
            Block(x,y+618,500,1,new Color(.78f,.81f,.78f));
            Text(x,y+634,490,37,"自动参观",20,Ink,true);
            Text(x,y+672,500,29,"沿楼梯走到三层露台，随时按方向键接手。",16,Muted);
            if(Button(x,y+722,246,53,"从院坝出发",true,18)){StartGuide(0);Pause(false);return;}
            if(Button(x+255,y+722,246,53,"从公路岔口出发",false,18)){StartGuide(1);Pause(false);return;}
        }else if(tab==1)Looks(x,y);else Options(x,y);
        Block(x,y+800,500,1,new Color(.78f,.81f,.78f));
        if(Button(x,y+822,142,49,"退出程序",false,17)){SavePrefs();Application.Quit();}
        if(Button(x+152,y+822,144,49,"回到院坝",false,17)){Go(0);Pause(false);return;}
        if(Button(x+306,y+822,195,49,"继续漫游",true,18)){Pause(false);return;}
    }
    void Looks(float x,float y){
        Text(x,y+149,420,34,"门厅屋顶",19,Ink,true);
        if(Button(x,y+197,246,48,"A    露台开敞",!home.covered)){home.Roof(false);SavePrefs();}
        if(Button(x+255,y+197,246,48,"B    屋顶盖到前柱",home.covered)){home.Roof(true);SavePrefs();}
        if(Button(x,y+255,501,44,"从空中看屋顶    ·    按 R 对比",false,17)){Go(15);Pause(false);return;}
        Text(x,y+316,420,34,"时间与照明",19,Ink,true);
        if(Button(x,y+360,161,46,"白天",nightGoal==0f)&&nightGoal!=0f)ChooseTime(0f);
        if(Button(x+170,y+360,161,46,"斜阳",nightGoal==.5f)&&nightGoal!=.5f)ChooseTime(.5f);
        if(Button(x+340,y+360,161,46,"夜间",nightGoal==1f)&&nightGoal!=1f)ChooseTime(1f);
        for(int i=0;i<4;i++){
            if(Button(x+127*i,y+418,120,41,(i==3?"院灯":num[i])+(lamps[i]>.5f?"  亮":"  灭"),lamps[i]>.5f,16)){
                lamps[i]=1-lamps[i];home.SetLighting(home.night,lamps);
            }
        }
        Text(x,y+479,290,38,"材质试色",19,Ink,true);
        if(Button(x+353,y+481,148,36,"恢复原配色",false,15,true)){tiles=wallpaper=fabric=timber=0;ApplyFinish();SavePrefs();}
        Palette(x,y+532,"墙面",ref wallpaper,"原色","暖杏","雾灰");
        Palette(x,y+591,"地面",ref tiles,"原砖","木地板","深灰砖");
        Palette(x,y+650,"木作",ref timber,"原木","浅橡木","深胡桃");
        Palette(x,y+709,"软装",ref fabric,"原色","青竹","赭石");
    }
    void Palette(float x,float y,string name,ref int option,string a,string b,string c){
        Text(x,y,68,46,name,17,Muted);
        for(int i=0;i<3;i++)if(Button(x+70+i*146,y,139,46,i==0?a:i==1?b:c,option==i)){
            option=i;ApplyFinish();SavePrefs();
        }
    }
    void Options(float x,float y){
        Text(x,y+150,500,38,"画面质量",19,Ink,true);
        for(int i=0;i<3;i++){
            if(Button(x+i*170,y+198,161,46,i==0?"流畅":i==1?"均衡":"精细",grade==i)){
                grade=i;home.Quality(grade);SavePrefs();
            }
        }
        Text(x,y+258,194,46,"靠近时自动开门",17,Muted);
        if(Button(x+287,y+259,214,44,automatic?"已开启":"已关闭",automatic)){automatic=!automatic;SavePrefs();}
        Text(x,y+312,125,46,"视线高度",17,Muted);
        if(Button(x+188,y+314,70,42,"−",false,21)){height=Mathf.Max(1.32f,height-.05f);eyeY=feet.y+height;Aim();SavePrefs();}
        C(x+259,y+312,170,46,height.ToString("F2")+" 米",18,Ink,true);
        if(Button(x+431,y+314,70,42,"+",false,21)){height=Mathf.Min(1.90f,height+.05f);eyeY=feet.y+height;Aim();SavePrefs();}
        Text(x,y+367,164,46,"鼠标灵敏度",17,Muted);
        if(Button(x+188,y+369,70,42,"−",false,21)){sensitivity=Mathf.Max(.5f,sensitivity-.15f);SavePrefs();}
        C(x+259,y+367,170,46,sensitivity.ToString("F2"),18,Ink,true);
        if(Button(x+431,y+369,70,42,"+",false,21)){sensitivity=Mathf.Min(3.2f,sensitivity+.15f);SavePrefs();}
        Block(x,y+437,500,1,new Color(.78f,.81f,.78f));
        Text(x,y+448,448,46,"操作速查",19,Ink,true);
        Keys(x,y+498,"W A S D  /  方向键","行走，按住 Shift 加速");
        Keys(x,y+530,"鼠标  /  滚轮","转头，滚轮变焦，右键复位");
        Keys(x,y+562,"E  /  鼠标左键","开关门、坐下或起身");
        Keys(x,y+594,"空格  /  Q  E","切换飞行，下降或上升");
        Keys(x,y+626,"F  /  L  /  R","开关灯、切换时段、切换屋顶");
        Keys(x,y+658,"1  2  3  /  Home","直达楼层、回到院坝");
        Keys(x,y+690,"G  /  M","自动参观、两点测距");
        Keys(x,y+722,"F8  /  H","拍照到「图片 / 云庭」、隐藏提示");
        Keys(x,y+754,"P  /  F11  /  Tab","风格方案、全屏切换、打开菜单");
    }
    void Keys(float x,float y,string a,string b){Text(x,y,186,32,a,16,Green,true);Text(x+190,y,322,32,b,16,Ink);}
}
