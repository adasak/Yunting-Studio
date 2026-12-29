using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Catalogue = InteriorDesign.Catalogue;
using Stock = InteriorDesign.Stock;
using Entry = InteriorDesign.Override;

/// <summary>Read-only scene index + standalone stock overrides, shared by both players.</summary>
public sealed class StudioCatalogueWindow : EditorWindow
{
    const string DirectoryName = "Assets/StreamingAssets/";
    const string Design = DirectoryName + "design.yt", StockFile = DirectoryName + "stock.yt",
                 Mesh = DirectoryName + "home.yt", Staging = "BuildTemp/mobiles.json";
    const int Row = 45;
    static readonly string[] Styles = { "跟随房间", "新中式", "法式轻奢", "现代意式" };
    static readonly string[] Scope = { "全部来源", "初始布置", "额外款式", "可承托", "挂画", "待处理" };
    [SerializeField] string query = "", designText, stockText, draftText, meshStamp;
    [SerializeField] int filter;
    [SerializeField] Vector2 scroll;
    [SerializeField] bool initialized;
    Furnishing[] specs;
    Stock stock;
    string failure, notice, baseline, block, firstIssue;
    string[] errors;
    int issueCount;
    bool changed;
    Dictionary<string,int> batches;
    Dictionary<string,int> byId;

    [MenuItem("云庭/家具目录与库存", false, 41)]
    public static void Open() => GetWindow<StudioCatalogueWindow>("云庭 · 家具目录").Show();

    // Validate without loading the demo, opening a window or writing the draft.
    [MenuItem("云庭/校验家具目录与网格", false, 42)]
    public static void CheckCatalogue()
    {
        var window=CreateInstance<StudioCatalogueWindow>();
        try {
            string problem=window.failure??window.block??window.firstIssue;
            if(!string.IsNullOrEmpty(problem))throw new InvalidDataException(problem);
            Debug.Log("云庭家具检查通过  "+window.specs.Length+" 个物件  "+
                window.specs.Count(f=>f.Wall)+" 幅挂画  "+window.specs.Count(f=>f.Small)+" 件摆件");
        }finally{DestroyImmediate(window);}
    }

    void OnEnable()
    {
        minSize = new Vector2(805, 365);
        saveChangesMessage = "家具设置尚未写入 stock.yt。";
        Read(false);
    }

    static Entry Default(Furnishing f)
    {
        return new Entry {id=f.id,category=f.category,style=-1,capacity=12,support=f.support};
    }

    // The payload may have either encoding. Only read headers, never load large
    // meshes into the editor or create a scene to inspect a catalogue.
    static Dictionary<string,int> Scan()
    {
        var result = new Dictionary<string,int>(StringComparer.Ordinal);
        using (var r=new BinaryReader(File.OpenRead(Mesh))) {
            Stream file=r.BaseStream;
            if (r.ReadInt32()!=0x57593131) throw new InvalidDataException("无法识别 home.yt 版本");
            int length=r.ReadInt32();
            if (length<=0 || length>=file.Length-file.Position) throw new InvalidDataException("场景清单长度无效");
            file.Seek(length,SeekOrigin.Current);
            for (int index=0;;index++) {
                int n=r.ReadByte();
                if(n==0)break;
                int glass=r.ReadByte(), v=r.ReadInt32(), i=r.ReadInt32(), size=r.ReadInt32();
                if (index>=1600 || glass>1 || v<=0 || v>65535 || i<=0 || i>60000 || i%3!=0 ||
                    size<=0 || size>2500000 || n+size>=file.Length-file.Position)
                    throw new InvalidDataException("第 "+(index+1)+" 批网格数据无效");
                string key=Encoding.ASCII.GetString(r.ReadBytes(n));
                file.Seek(size, SeekOrigin.Current);
                result.TryGetValue(key,out int count);
                result[key]=count+1;
            }
            if (file.Position!=file.Length) throw new InvalidDataException("网格批次结束位置异常");
        }
        return result;
    }

    static string Revision()
    {
        var file=new FileInfo(Mesh);
        return file.Exists?file.LastWriteTimeUtc.Ticks+"/"+file.Length:"";
    }
    static string ReadStock() => File.Exists(StockFile)?File.ReadAllText(StockFile):"";
    void Read(bool reset)
    {
        failure=block=notice=null;
        changed=false;
        try {
            bool preview=!File.Exists(Design);
            if (preview && !File.Exists(Staging)) throw new FileNotFoundException(
                "未找到 design.yt。请先完成住宅场景和家具目录的构建。");
            string design=File.ReadAllText(preview?Staging:Design);
            string saved=ReadStock();
            if (File.Exists(StockFile) && string.IsNullOrWhiteSpace(saved))
                throw new InvalidDataException("stock.yt 为空，已停用覆盖写入。");
            if(reset || !initialized) {
                designText=design;stockText=saved;meshStamp=Revision();draftText="";
            }
            specs=JsonUtility.FromJson<Catalogue>(designText)?.items;
            if(specs==null || specs.Length==0)throw new InvalidDataException("目录不含物件");
            byId=new Dictionary<string,int>();
            for(int i=0;i<specs.Length;i++){
                var f=specs[i];
                if(f==null || string.IsNullOrWhiteSpace(f.id) || !f.id.StartsWith("@") || byId.ContainsKey(f.id))
                    throw new InvalidDataException("目录第 "+(i+1)+" 项编号为空、无效或重复");
                byId.Add(f.id,i);
            }
            stock=new Stock {items=specs.Select(Default).ToArray()};
            if (!string.IsNullOrEmpty(stockText)){
                var existing=JsonUtility.FromJson<Stock>(stockText)?.items;
                if(existing==null) throw new InvalidDataException("stock.yt 缺少 items，请检查原配置。");
                var visited=new HashSet<string>();
                foreach(var row in existing) {
                    if(row==null || string.IsNullOrEmpty(row.id) || !byId.TryGetValue(row.id,out int index) ||
                        !visited.Add(row.id))
                        throw new InvalidDataException("stock.yt 包含重复或过期编号 "+row?.id+"，已停用覆盖写入。");
                    if(string.IsNullOrEmpty(row.category))row.category=specs[index].category;
                    stock.items[index]=row;
                }
            }
            baseline=JsonUtility.ToJson(stock);
            if(!string.IsNullOrEmpty(draftText))stock=JsonUtility.FromJson<Stock>(draftText);
            errors=new string[specs.Length];
            if (preview) {
                block="仅预览 BuildTemp/mobiles.json。正式目录生成后请重新读取。";
                batches=null;
            }else{
                batches=Scan();
                foreach(string prefix in new[]{"@C/","@F/","@I/"})
                    if(!batches.ContainsKey(prefix+"fixed"))block="缺少餐厅固定批次 "+prefix+"fixed";
            }
            initialized=true;
            Validate();
            CheckFiles();
        }catch(Exception e){
            failure="目录读取失败。"+e.Message;
        }
    }

    void Validate()
    {
        draftText=JsonUtility.ToJson(stock);
        hasUnsavedChanges=draftText!=baseline;
        issueCount=0;
        firstIssue=null;
        for(int i=0;i<specs.Length;i++){
            var f=specs[i]; var e=stock.items[i];
            string error=null;
            if (e.id!=f.id)error="草稿编号不一致";
            else if (string.IsNullOrWhiteSpace(f.name)||string.IsNullOrEmpty(f.model)||
                     !(f.w>0&&f.d>0&&f.h>0) || f.floor<1 || f.floor>3)error="目录尺寸、名称或楼层异常";
            else if (batches!=null && !batches.ContainsKey(f.id))error=(f.Wall?"挂画":"物件")+"网格缺失";
            else if (batches!=null && f.id.StartsWith("@C/") &&
                    (!batches.ContainsKey("@F/"+f.id.Substring(3))||!batches.ContainsKey("@I/"+f.id.Substring(3))))
                error="缺少餐厅风格网格";
            else if (string.IsNullOrWhiteSpace(e.category) || e.category.Length>12 ||
                     e.category!=e.category.Trim() || e.category.Any(char.IsControl))error="分类需为 1–12 个字符";
            else if (e.capacity<1 || e.capacity>99)error="库存应为 1–99";
            else if (e.style< -1 || e.style>2)error="无效的默认风格";
            else if (!(e.support>=0 && e.support<=f.h+.05f))error="支撑面超出模型高度";
            else if (e.support!=0 && (f.Wall||f.Small||f.Rug))error="此类物件不宜承托";
            else if (!string.IsNullOrEmpty(f.parent)){
                if(!byId.TryGetValue(f.parent,out var p)||p==i || specs[p].library ||
                   !string.IsNullOrEmpty(specs[p].parent) || specs[p].floor!=f.floor)
                    error="支撑物编号或楼层不匹配";
                else if(!(stock.items[p].support>0))error=f.parent+" 未配置支撑面";
            }else if(f.Small&&!f.library)error="初始摆件缺少支撑物";
            errors[i]=error;
            if(error!=null){
                issueCount++;
                if(firstIssue==null)firstIssue=f.name+" "+f.id+"  "+error;
            }
        }
    }

    void OnFocus(){ CheckFiles(); }
    void OnProjectChange(){ CheckFiles(); }
    void CheckFiles()
    {
        if (failure!=null || !initialized) return;
        try {
            string path=File.Exists(Design)?Design:Staging;
            changed=!File.Exists(path)||File.ReadAllText(path)!=designText ||
                    ReadStock()!=stockText||meshStamp!=Revision()||File.Exists(StockFile)!=(stockText.Length>0);
        } catch(IOException){ changed=true; }
          catch(UnauthorizedAccessException){ changed=true; }
        Repaint();
    }
    bool CanWrite => failure==null&&initialized&&!changed&&block==null&&issueCount==0&&
                     !EditorApplication.isCompiling&&!EditorApplication.isPlayingOrWillChangePlaymode&&
                     File.Exists(Design)&&batches!=null;

    public override void SaveChanges()
    {
        if(failure!=null||!initialized)return;
        CheckFiles();Validate();
        if(!CanWrite)return;
        if(!EditorUtility.DisplayDialog("写入家具设置",
            "将 "+specs.Length+" 条设置写入 "+StockFile+"。重新进入播放模式后生效。","确认保存","取消"))return;
        string tmp=StockFile+"."+Guid.NewGuid().ToString("N")+"~";
        try {
            string json=JsonUtility.ToJson(stock,true)+"\n";
            File.WriteAllText(tmp,json,new UTF8Encoding(false));
            CheckFiles();
            if (!CanWrite)return;
            if(File.Exists(StockFile))File.Replace(tmp,StockFile,null);
            else File.Move(tmp,StockFile);
            baseline=draftText;stockText=json;
            base.SaveChanges();
            AssetDatabase.ImportAsset(StockFile,ImportAssetOptions.ForceUpdate);
            notice="已保存。独立客户端需要重新构建。";
        } catch(Exception e){notice="写入失败。"+e.Message;}
        finally {if(File.Exists(tmp))File.Delete(tmp);}
    }

    bool Match(int i)
    {
        var s=specs[i];var row=stock.items[i];
        if(filter==1&&s.library || filter==2&&!s.library || filter==3&&row.support<=0 ||
           filter==4&&!s.Wall || filter==5&&errors[i]==null)return false;
        if(string.IsNullOrWhiteSpace(query))return true;
        string value=s.name+" "+s.id+" "+s.model+" "+s.category+" "+row.category+" "+s.parent;
        return value.IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)>=0;
    }

    void OnGUI()
    {
        float w=Mathf.Max(position.width,805),h=Mathf.Max(position.height,365);
        if(GUI.Button(new Rect(w-222,10,98,25),"重新读取")&&
           (!hasUnsavedChanges||EditorUtility.DisplayDialog("重新读取","放弃未保存的修改？","放弃修改","取消"))){
            GUI.FocusControl(null);scroll=Vector2.zero;Read(true);
        }
        if(failure!=null || !initialized) {
            EditorGUI.HelpBox(new Rect(12,48,w-24,62),failure??"未读取家具目录",MessageType.Error);
            return;
        }
        using(new EditorGUI.DisabledScope(!CanWrite || (!hasUnsavedChanges && stockText.Length>0)))
            if(GUI.Button(new Rect(w-115,10,102,25),"保存配置")){GUI.FocusControl(null);SaveChanges();}
        EditorGUI.BeginChangeCheck();
        filter=EditorGUI.Popup(new Rect(12,13,105,20),filter,Scope);
        query=EditorGUI.TextField(new Rect(126,13,w-463,20),query,EditorStyles.toolbarSearchField);
        if(EditorGUI.EndChangeCheck())scroll.y=0;
        if(GUI.Button(new Rect(w-325,10,95,25),"检查引用")){
            CheckFiles();
            if(!changed && File.Exists(Design)){
                Read(false);
                if(failure!=null)return;
                if(issueCount==0 && block==null)notice="批次、挂画、支撑物及配置检查通过。";
            }
            if(issueCount>0){filter=5;query="";scroll.y=0;}
        }
        int count=0;
        for(int i=0;i<specs.Length;i++)if(Match(i))count++;
        GUI.Label(new Rect(13,43,w-26,20),count+" / "+specs.Length+
            " 项     分类仅用于菜单。默认风格用于新增物件。支撑高度相对物件底部，填 0 关闭承托。",EditorStyles.miniLabel);
        float x=w-555;
        GUI.Label(new Rect(13,67,x-17,22),"名称  /  网格编号",EditorStyles.boldLabel);
        GUI.Label(new Rect(x,67,87,22),"菜单分类",EditorStyles.boldLabel);
        GUI.Label(new Rect(x+98,67,66,22),"库存",EditorStyles.boldLabel);
        GUI.Label(new Rect(x+161,67,111,22),"默认风格",EditorStyles.boldLabel);
        GUI.Label(new Rect(x+271,67,104,22),"支撑高 (m)",EditorStyles.boldLabel);
        GUI.Label(new Rect(x+370,67,100,22),"网格批次",EditorStyles.boldLabel);
        scroll=GUI.BeginScrollView(new Rect(0,92,w,h-143),scroll,
                        new Rect(0,0,w-21,Mathf.Max(count,1)*Row));
        if(count==0)GUI.Label(new Rect(14,6,w-42,21),"未找到匹配的物件");
        float y=0;
        bool reset=false;
        EditorGUI.BeginChangeCheck();
        using(new EditorGUI.DisabledScope(changed || block!=null)){
            for(int i=0;i<specs.Length;i++){
                if(!Match(i))continue;
                var f=specs[i];var e=stock.items[i];
                if(errors[i]!=null)EditorGUI.DrawRect(new Rect(0,y,w-20,Row),new Color(.98f,.30f,.13f,.15f));
                GUI.Label(new Rect(13,y+2,x-22,20),f.name+"  ·  "+(f.library?"家具库":f.floor+"F"));
                GUI.Label(new Rect(13,y+21,x-20,20),f.id+"    "+(errors[i]??(f.category+"   高 "+f.h.ToString("0.###")+" m")),EditorStyles.miniLabel);
                float line=y+12;
                e.category=EditorGUI.TextField(new Rect(x,line,88,19),e.category);
                e.capacity=EditorGUI.IntField(new Rect(x+98,line,53,19),e.capacity);
                int style=EditorGUI.Popup(new Rect(x+161,line,100,19),
                      e.style>=-1&&e.style<=2?e.style+1:-1,Styles);
                if(style>=0)e.style=style-1;
                using(new EditorGUI.DisabledScope(f.Wall||f.Small||f.Rug))
                    e.support=EditorGUI.FloatField(new Rect(x+271,line,82,19),e.support);
                string info=batches==null?"—":batches.TryGetValue(f.id,out int n)?n+" 批":"缺失";
                GUI.Label(new Rect(x+372,line,75,20),info);
                if(GUI.Button(new Rect(x+443,line,70,20),"还原")){
                    GUI.FocusControl(null);stock.items[i]=Default(f);reset=true;
                }
                y+=Row;
                EditorGUI.DrawRect(new Rect(12,y-1,w-45,1),new Color(.5f,.5f,.5f,.22f));
            }
        }
        bool modified=EditorGUI.EndChangeCheck();
        GUI.EndScrollView();
        if(modified||reset){notice=null;Validate();}
        string msg=changed?"目录、模型或配置在外部已更改。请重新读取。":
            block??(issueCount>0?issueCount+" 项待处理。"+firstIssue:
            notice??(hasUnsavedChanges?"草稿尚未保存。":"输入家具名称、网格编号、分类或型号即可搜索。"));
        EditorGUI.HelpBox(new Rect(10,h-44,w-20,38),msg,
           changed||block!=null||issueCount>0?MessageType.Warning:MessageType.Info);
    }
}
