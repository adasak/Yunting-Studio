using System.Collections.Generic;

// The model id is stable in saves and inventory. Labels describe the effective
// finish at the point of use, including individual overrides in a mixed room.
public sealed partial class InteriorDesign {
    static readonly Dictionary<string,string[]> editionNames=new Dictionary<string,string[]>{
        {"sofa",new[]{"云纹长榻","鎏金拉扣沙发","焦糖皮组合沙发"}},
        {"armchair",new[]{"弧背书椅","浅木软包书椅","烟木弧背书椅"}},
        {"teaWest",new[]{"西席圈椅","西席椭背椅","西席鞍皮椅"}},
        {"teaEast",new[]{"东席圈椅","东席椭背椅","东席鞍皮椅"}},
        {"teaHost",new[]{"主位圈椅","主位椭背椅","主位鞍皮椅"}},
        {"coffee",new[]{"青瓷茶几","描金曲腿茶几","深色细框茶几"}},
        {"dining",new[]{"胡桃木圆桌","鎏金雕花圆桌","岩板圆桌"}},
        {"walnutSeat",new[]{"如意圈椅","雾蓝椭背餐椅","焦糖鞍皮餐椅"}},
        {"writing",new[]{"临窗书案","浅木临窗书桌","烟木临窗书桌"}},
        {"tea",new[]{"独板茶案","描金茶桌","格栅长茶桌"}},
        {"apricot",new[]{"杏林微雨床","杏色弧冠床","栗棕拼接床"}},
        {"bamboo",new[]{"烟竹流云床","典藏花冠床","烟棕软包床"}},
        {"walnut",new[]{"胡桃木卧榻","珍珠白雕花床","深木软靠床"}},
        {"bedNorth",new[]{"绢屏双人床","描金双人床","烟木双人床"}},
        {"bedReading",new[]{"铜灯阅读床","金边阅读床","皮靠阅读床"}},
        {"bedSW",new[]{"西窗绢灯床","西窗拱背床","西窗皮靠床"}},
        {"bedSE",new[]{"东窗绢灯床","东窗拱背床","东窗皮靠床"}},
        {"wardrobe",new[]{"木格陈列衣橱","描金陈列衣橱","烟木陈列衣橱"}},
        {"wardrobeWide",new[]{"回纹长衣橱","浮雕长衣橱","深木长衣橱"}},
        {"wardrobeOak",new[]{"木饰衣橱","浅色嵌线衣橱","深色嵌线衣橱"}},
        {"wardrobeSW",new[]{"窄边衣橱","金边窄衣橱","烟木窄衣橱"}},
        {"wardrobeSE",new[]{"转角衣橱","描金转角衣橱","深木转角衣橱"}},
        {"wicker",new[]{"青枕休闲藤椅","雾蓝软垫藤椅","焦糖靠枕藤椅"}},
        {"wickerB",new[]{"青枕藤编对椅","雾蓝藤编对椅","焦糖藤编对椅"}},
        {"bistro",new[]{"露台洞石小几","露台花器小几","露台岩色小几"}},
        {"wool",new[]{"空山羊毛毯","暖象牙绒毯","岩灰绒毯"}},
        {"teaRug",new[]{"茶席细绒毯","浅杏茶席毯","灰褐茶席毯"}},
        {"bedRug",new[]{"烟青床毯","浅杏床毯","岩灰床毯"}},
        {"northRug",new[]{"月白脚毯","米白脚毯","深灰脚毯"}},
        {"westRug",new[]{"西窗长毯","西窗米色毯","西窗烟灰毯"}},
        {"eastRug",new[]{"东篱长毯","东窗米色毯","东窗烟灰毯"}},
        {"painting893",new[]{"玄关山河","湖岸远景","暮色构成"}},
        {"painting904",new[]{"云山圆光","蓝釉花饰圆屏","铜嵌石艺圆屏"}},
        {"painting994",new[]{"江岸远岫","湖滨暮色","落日横幅"}},
        {"painting1032",new[]{"墨色条幅","松林竖幅","铜色构成"}},
        {"painting1036",new[]{"溪山行旅","远岸秋色","弧线构成"}},
        {"painting1173",new[]{"花鸟小景","柏树湖光","暖阳与拱门"}}
    };
    public static string Title(Furnishing f,int style)=>editionNames.TryGetValue(f.model,out var labels)?labels[style]:f.name;
    public static bool Varies(Furnishing f)=>editionNames.ContainsKey(f.model);
    public string Title(Placement p)=>Title(Spec[p.key],Look(p));
}
