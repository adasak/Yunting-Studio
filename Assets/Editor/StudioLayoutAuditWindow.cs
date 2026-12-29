using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Audit = InteriorDesign.Audit;
using Finding = InteriorDesign.Audit.Finding;

/// <summary>Read-only inspection of v2 files. No scene or active layout is mutated.</summary>
public sealed class StudioLayoutAuditWindow : EditorWindow
{
    sealed class Row
    {
        public string path, file;
        public Arrangement plan;
        public Finding finding;
        public string Kind=>finding?.kind??"通过";
        public string Detail=>finding?.text??("已检查 "+plan.items.Count+" 件物品");
        public Placement Item=>finding?.subject;
        public string Other=>finding?.door?.id??finding?.other?.id??"";
        public int Floor=>Audit.ValidPose(Item)?Item.Floor+1:0;
    }
    const int RowHeight=43;
    static readonly string[] Filters={"全部结果","门扇干涉","家具重叠","支撑异常","高度异常","库存不足","数据异常","通过"};
    static readonly Color Main=new Color(.96f,.66f,.32f), Related=new Color(.93f,.36f,.3f);
    readonly List<Row> rows=new List<Row>(),visible=new List<Row>();
    Audit checker;
    string folder="",search="",note="";
    int filter,complete,passed,total;
    Row selected;
    Vector2 scroll;
    Queue<string> pending;

    [MenuItem("云庭/批量检查布局",false,44)]
    public static void Open()=>GetWindow<StudioLayoutAuditWindow>("云庭 · 布局检查").Show();
    void OnEnable(){minSize=new Vector2(865,455);note="可检查初始方案，或选择包含 v2 布局 JSON 的文件夹。";}

    bool StartBatch(string source)
    {
        try{
            checker=Audit.Load(Application.streamingAssetsPath);
            pending=null;rows.Clear();visible.Clear();selected=null;
            complete=passed=total=0;scroll=Vector2.zero;filter=0;search="";
            if(string.IsNullOrEmpty(source)){
                total=1;Check(null);note="已检查当前工程的初始布置。";
            }else{
                folder=source;
                var files=Directory.GetFiles(folder,"*.json",SearchOption.TopDirectoryOnly);
                Array.Sort(files,StringComparer.OrdinalIgnoreCase);
                total=files.Length;
                if(total==0)note="该目录下没有布局 JSON 文件。";
                else{pending=new Queue<string>(files);note=folder;}
            }
            return true;
        }catch(Exception e){note="读取失败。"+e.Message;return false;}
    }
    void Update()
    {
        if(pending==null)return;
        double limit=EditorApplication.timeSinceStartup+.009;
        do{
            Check(pending.Dequeue());
            if(pending.Count==0){pending=null;note="检查完成。"+folder;break;}
        }while(EditorApplication.timeSinceStartup<limit);
        Repaint();
    }
    static Arrangement Parse(string path)
    {
        using(var file=File.OpenRead(path)){
            if(file.Length>4*1024*1024)throw new InvalidDataException("单个布局文件超过 4 MiB");
            using(var reader=new StreamReader(file,new UTF8Encoding(false,true)))
                return JsonUtility.FromJson<Arrangement>(reader.ReadToEnd());
        }
    }
    void Check(string path)
    {
        string file=path==null?"初始方案":Path.GetFileName(path);
        try{
            var plan=path==null?checker.Original():Parse(path);
            var issues=checker.Check(plan);
            if(issues.Count==0){passed++;Add(new Row{file=file,path=path,plan=plan});}
            else foreach(var issue in issues)Add(new Row{file=file,path=path,plan=plan,finding=issue});
        }catch(Exception e){
            Add(new Row{file=file,path=path,finding=new Finding{kind="数据异常",
                text=path==null?e.Message:e.Message.Replace(path,file)}});
        }
        complete++;
    }
    void Add(Row row)
    {
        rows.Add(row);
        if(!Matches(row))return;
        visible.Add(row);
        if(selected==null)selected=row;
    }
    string Label(Placement p) => p==null?"":(checker.Model(p)?.name??p.key)+"  "+p.id;
    bool Matches(Row r)
    {
        if(filter!=0 && Filters[filter]!=r.Kind)return false;
        if(string.IsNullOrWhiteSpace(search))return true;
        string text=r.file+" "+r.Kind+" "+r.Detail+" "+Label(r.Item)+" "+r.Other;
        return text.IndexOf(search.Trim(),StringComparison.OrdinalIgnoreCase)>=0;
    }
    void Filter()
    {
        visible.Clear();
        foreach(var row in rows)if(Matches(row))visible.Add(row);
        selected=visible.FirstOrDefault();scroll=Vector2.zero;
    }

    void OnGUI()
    {
        float w=Mathf.Max(minSize.x,position.width),h=Mathf.Max(minSize.y,position.height);
        using(new EditorGUI.DisabledScope(pending!=null)){
            if(GUI.Button(new Rect(12,10,108,25),"检查初始方案"))StartBatch(null);
            if(GUI.Button(new Rect(126,10,110,25),"选择文件夹")){
                string path=EditorUtility.OpenFolderPanel("选择 v2 布局文件夹",
                    Directory.Exists(folder)?folder:Application.persistentDataPath,"");
                if(!string.IsNullOrEmpty(path))StartBatch(path);
            }
            using(new EditorGUI.DisabledScope(!Directory.Exists(folder)))
                if(GUI.Button(new Rect(242,10,90,25),"重新扫描"))StartBatch(folder);
        }
        if(pending!=null && GUI.Button(new Rect(338,10,65,25),"停止")){
            pending=null;note="已停止，结果仅包含已检查的文件。";
        }
        GUI.Label(new Rect(420,12,w-551,21),complete+" / "+total+" 份方案     通过 "+passed+
            "     问题 "+(rows.Count-passed),EditorStyles.boldLabel);
        using(new EditorGUI.DisabledScope(pending!=null||visible.Count==0))
            if(GUI.Button(new Rect(w-123,10,111,25),"导出结果 CSV"))Export();
        float split=w-344;
        EditorGUI.BeginChangeCheck();
        filter=EditorGUI.Popup(new Rect(12,48,108,21),filter,Filters);
        search=EditorGUI.TextField(new Rect(130,48,split-155,21),search,EditorStyles.toolbarSearchField);
        if(EditorGUI.EndChangeCheck())Filter();
        GUI.Label(new Rect(14,78,split-24,21),"检查结果  ·  "+visible.Count+" 条",EditorStyles.boldLabel);
        GUI.Label(new Rect(split-201,78,181,21),"选择一行查看冲突位置",EditorStyles.miniLabel);
        float height=h-157;
        scroll=GUI.BeginScrollView(new Rect(10,103,split-21,height),scroll,
                                   new Rect(0,0,split-43,Mathf.Max(height-2,visible.Count*RowHeight)));
        int begin=Mathf.Max(0,(int)(scroll.y/RowHeight)-1);
        int end=Math.Min(visible.Count,begin+Mathf.CeilToInt(height/RowHeight)+3);
        for(int i=begin;i<end;i++){
            var r=visible[i];float y=i*RowHeight;
            var line=new Rect(0,y,split-44,RowHeight-1);
            if(r==selected)EditorGUI.DrawRect(line,new Color(.21f,.56f,.72f,.23f));
            EditorGUI.DrawRect(new Rect(0,y+3,3,36),r.finding==null?new Color(.23f,.74f,.55f):Related);
            GUI.Label(new Rect(10,y+2,90,19),r.Kind,EditorStyles.boldLabel);
            GUI.Label(new Rect(100,y+2,split-170,19),new GUIContent(r.file,r.path),EditorStyles.boldLabel);
            GUI.Label(new Rect(10,y+22,split-77,18),
               new GUIContent((r.Floor>0?r.Floor+"F   ":"")+Label(r.Item)+"    "+r.Detail,r.Detail),EditorStyles.miniLabel);
            if(GUI.Button(line,GUIContent.none,GUIStyle.none))selected=r;
        }
        GUI.EndScrollView();
        if(selected!=null)Inspect(split,h);
        else EditorGUI.HelpBox(new Rect(split,50,330,56),"选择结果后可查看楼层、物品编号及门扇碰撞姿态。",MessageType.Info);
        EditorGUI.HelpBox(new Rect(10,h-45,w-20,37),note,MessageType.Info);
    }

    void Inspect(float x,float h)
    {
        var row=selected;
        var p=row.Item;
        GUI.Label(new Rect(x,47,301,20),row.Kind+"  ·  "+row.file,EditorStyles.boldLabel);
        GUI.Label(new Rect(x,72,316,43),new GUIContent(row.Detail,row.Detail),EditorStyles.wordWrappedLabel);
        if(row.plan!=null && (p==null || Audit.ValidPose(p))){
            float mh=Mathf.Min(247,h-304);
            DrawPlan(new Rect(x,114,327,mh),row);
            float yy=120+mh;
            string label=p==null?"一层总览":row.Floor+"F   "+Label(p);
            GUI.Label(new Rect(x,yy,324,20),new GUIContent(label,label),EditorStyles.boldLabel);
            if(p!=null){
                GUI.Label(new Rect(x,yy+21,326,20),string.Format(CultureInfo.InvariantCulture,
                    "X {0:0.000}    Y {1:0.000}    Z {2:0.000}    {3:0.#}°",p.x,p.y,p.z,p.yaw));
                GUI.Label(new Rect(x,yy+43,320,18),"金色为当前物件    红色为关联物件或门扇",EditorStyles.miniLabel);
            }
        }
        if(!string.IsNullOrEmpty(row.path) && GUI.Button(new Rect(x,h-83,106,24),"定位源文件"))
            EditorUtility.RevealInFinder(row.path);
        if(Audit.ValidPose(p) && GUI.Button(new Rect(x+113,h-83,103,24),"复制坐标"))
            EditorGUIUtility.systemCopyBuffer=p.P.ToString("F4");
    }
    // True object dimensions in plan. Only metadata is needed, including when
    // the review project is closed or the editor is outside Play mode.
    void DrawPlan(Rect rect,Row row)
    {
        var focus=row.Item;
        Vector3 center=focus==null?new Vector3(7.25f,0,4.4f):focus.P;
        float scale=focus==null?Mathf.Min(rect.width/16,rect.height/14):Mathf.Min(rect.width/6,rect.height/5);
        int floor=focus?.Floor??0;
        GUI.BeginGroup(rect);
        EditorGUI.DrawRect(new Rect(0,0,rect.width,rect.height),new Color(.085f,.115f,.15f));
        var mid=new Vector2(rect.width*.5f,rect.height*.5f);
        for(float x=mid.x%scale;x<rect.width;x+=scale)
            EditorGUI.DrawRect(new Rect(x,0,1,rect.height),new Color(1,1,1,.065f));
        for(float z=mid.y%scale;z<rect.height;z+=scale)
            EditorGUI.DrawRect(new Rect(0,z,rect.width,1),new Color(1,1,1,.065f));
        foreach(var obj in row.plan.items){
            if(!Audit.ValidPose(obj)||obj.Floor!=floor || obj==focus || obj==row.finding?.other)continue;
            DrawItem(obj,center,scale,mid,new Color(.52f,.7f,.77f,.36f));
        }
        if(row.finding?.other!=null)DrawItem(row.finding.other,center,scale,mid,Related);
        if(focus!=null)DrawItem(focus,center,scale,mid,Main);
        foreach(var door in checker.doors){
            if(door.floor!=floor+1)continue;
            bool hit=door==row.finding?.door;
            float t=hit?row.finding.phase:0;
            Shape(Audit.DoorCenter(door,t)-center,door.yaw+t*door.angle,door.w,door.d,scale,mid,
                  hit?Related:new Color(.62f,.76f,.76f,.72f),false);
        }
        GUI.EndGroup();
    }
    void DrawItem(Placement item,Vector3 center,float scale,Vector2 mid,Color color)
    {
        var f=checker.Model(item);
        if(f!=null)Shape(item.P-center,item.yaw,f.w,f.d,scale,mid,color,f.round&&Mathf.Abs(f.w-f.d)<.08f);
    }
    static void Shape(Vector3 rel,float yaw,float w,float d,float scale,Vector2 mid,Color color,bool round)
    {
        var pt=mid+new Vector2(rel.x,-rel.z)*scale;
        if(Mathf.Abs(rel.x)*scale>mid.x+(w+d)*scale || Mathf.Abs(rel.z)*scale>mid.y+(w+d)*scale)return;
        if(round){
            var old=Handles.color;
            Handles.color=color;Handles.DrawSolidDisc(pt,Vector3.forward,w*.5f*scale);Handles.color=old;
        }else{
            var saved=GUI.matrix;
            GUIUtility.RotateAroundPivot(yaw,pt);
            EditorGUI.DrawRect(new Rect(pt.x-w*scale*.5f,pt.y-d*scale*.5f,Mathf.Max(2,w*scale),Mathf.Max(2,d*scale)),color);
            GUI.matrix=saved;
        }
    }
    static string Safe(string text)
    {
        string value=text??"";
        string trim=value.TrimStart();
        if(trim.Length!=0 && "=+-@".Contains(trim[0].ToString()))value="'"+value;
        return "\"" + value.Replace("\"","\"\"") + "\"";
    }
    static string N(float f)=>f.ToString("0.#####",CultureInfo.InvariantCulture);
    void Export()
    {
        string path=EditorUtility.SaveFilePanel("导出筛选结果",folder,"云庭-布局检查","csv");
        if(string.IsNullOrEmpty(path))return;
        try{
            using(var w=new StreamWriter(path,false,new UTF8Encoding(true))){
                w.WriteLine("方案,检查结果,楼层,实例,原型,关联对象,开度比例,X,Y,Z,偏航角,说明");
                foreach(var r in visible){
                    var p=r.Item;bool ok=Audit.ValidPose(p);
                    w.WriteLine(string.Join(",",Safe(r.file),Safe(r.Kind),ok?r.Floor.ToString():"",
                        Safe(p?.id),Safe(p?.key),Safe(r.Other),r.finding?.door!=null?N(r.finding.phase):"",
                        ok?N(p.x):"",ok?N(p.y):"",ok?N(p.z):"",ok?N(p.yaw):"",Safe(r.Detail)));
                }
            }
            note="导出 "+visible.Count+" 条记录到 "+path;
        }catch(Exception e){note="导出失败。"+e.Message;}
    }

    // Executable smoke checks, no file generation or player scene load.
    public static void VerifyAudit()
    {
        StudioCatalogueWindow.CheckCatalogue();
        var audit=Audit.Load(Application.streamingAssetsPath);
        var plan=audit.Original();
        var issues=audit.Check(JsonUtility.FromJson<Arrangement>(JsonUtility.ToJson(plan)));
        if(issues.Count>0)throw new InvalidDataException("初始方案存在冲突  "+issues[0].text);
        plan.items.Add(plan.items[0].Copy());
        plan.items.Add(new Placement{id="blocked",key="@i32",x=6.79f,z=1.23f});
        plan.items.Add(new Placement{id="twice",key="@i32",x=6.79f,z=1.23f});
        plan.items.Add(new Placement{id="floating",key="@vase",parent="missing",x=3,y=1.2f,z=1.2f});
        var slide=audit.doors.First(d=>d.angle==0 && (d.dx!=0||d.dz!=0));
        plan.items.Add(new Placement{id="sliding",key="@i32",P=Audit.DoorCenter(slide,.5f)});
        issues=audit.Check(plan);
        if(!issues.Any(i=>i.kind=="门扇干涉"&&i.subject.id=="blocked"&&i.phase>.1f&&i.phase<.9f) ||
           !issues.Any(i=>i.kind=="门扇干涉"&&i.door==slide) ||
           !issues.Any(i=>i.kind=="家具重叠")||!issues.Any(i=>i.kind=="数据异常")||
           !issues.Any(i=>i.kind=="支撑异常"))
            throw new InvalidDataException("布局校验自检未通过");
        Debug.Log("云庭布局自检通过 · 初始方案、平开门、推拉门、编号、支撑、重叠");
    }
}
