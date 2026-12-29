# 云庭 Studio

**一套可以走进去验证的三维住宅编辑器** · Unity 2022.3 LTS · C# · Blender / Python

在三层住宅里更换风格、布置家具，再切回第一人称，亲自走一遍刚改过的动线。即使房门在全开和关闭时都没有碰到边几，系统也能找出开门途中发生的干涉，停在发生碰撞的角度，并给出可撤销的移位建议。

**[下载 Windows x64 演示版](https://github.com/adasak/Yunting-Studio/releases/latest/download/Yunting-Studio-Windows-x64.zip)**　·　[操作指南](Docs/QuickStart.txt)　·　[技术实现与验证](Docs/Architecture.md)　·　[版本记录](https://github.com/adasak/Yunting-Studio/releases)

![风格方案界面，餐厅切换至法式轻奢](Showcase/style.png)

## 一分钟体验

完整解压 ZIP 后运行 `Yunting.exe`。可离线体验，建议使用带中文字体的 Windows 10 / 11、键盘和鼠标。

| 入口 | 试一试 |
| --- | --- |
| **P**　风格方案 | 在餐厅选一种风格。试着只改当前区域，再切换全屋，观察已摆好的家具。 |
| **B**　家居装修 | 选中餐椅并拖动，松开后拖地面圆环原地旋转。G 切换吸附，Enter 确认，Ctrl + Z 撤销。 |
| **F2**　开发者 | 运行「边几挡住入户门」演示。回放门扇，选择「就近移位」，按 Enter 应用或 Esc 恢复。 |
| **Tab**　返回漫游 | WASD 移动，鼠标转向，E 开门或落座。Home 回前院，G 开始自动参观，L 切换光照。 |

| 拖动圆环旋转家具 | 检查门扇运动过程 |
| --- | --- |
| ![餐椅俯视与旋转手柄](Showcase/rotate.png) | ![入户门与边几干涉回放](Showcase/sweep.png) |

## 同一间客厅，三种风格

| 新中式 | 法式轻奢 | 现代意式 |
| --- | --- | --- |
| ![新中式](Showcase/chinese.png) | ![法式轻奢](Showcase/french.png) | ![现代意式](Showcase/italian.png) |

场景支持全屋、区域和单件三种修改范围。移动桌几时，放在上面的摆件会一起移动。布局保存在本地，可保存三套方案。图像均来自 Windows 客户端运行画面。

## 从代码看实现

| 关注点 | 代码入口 |
| --- | --- |
| 抓取点不跳变、跨越 ±180° 的连续旋转与吸附 | [手势](Assets/Scripts/PlacementGesture.cs) · [输入状态](Assets/Scripts/DesignInput.cs) |
| 家具相交、桌面支撑、门扇扫掠与移位 | [约束规则](Assets/Scripts/PlacementRules.cs) · [几何内核](Assets/Scripts/Geometry.cs) |
| 库存设置、多个布局文件批量校验与 CSV 导出 | [目录窗口](Assets/Editor/StudioCatalogueWindow.cs) · [校验窗口](Assets/Editor/StudioLayoutAuditWindow.cs) |
| 场景流读取、顶点解码与楼层行走 | [场景装配](Assets/Scripts/Residence.cs) · [压缩格式](Assets/Scripts/CompactCodec.cs) · [行走场](Assets/Scripts/WalkField.cs) |

![新中式餐厅的漫游画面](Showcase/dining.png)

## 从源码运行

1. 克隆仓库。建议使用 **Unity 2022.3.62f3c1** 和 Windows x64 构建支持，选择含 `Assets` 的仓库根目录。
2. 打开 [Home.unity](Assets/Scenes/Home.unity)，按 Play。启动时从 `StreamingAssets` 装载场景，编辑模式下只显示启动场景。
3. 在编辑器顶部选择「云庭 → 构建 Windows 演示版」。自动检查家具目录、网格和测试布局，通过后生成 `Player/Yunting.exe`。

```powershell
git clone https://github.com/adasak/Yunting-Studio.git
cd Yunting-Studio
# Windows 下可独立运行几何与网格测试，无需启动 Unity
powershell -NoProfile -File .\Tests\Run.ps1
```

[构建、资源格式、测试和边界](Docs/Architecture.md) · [场景原图与操作截图](Showcase/) · [资源出处与许可](THIRD_PARTY.md)

仓库包含运行所需的烘焙资源和网格导出示例。构建演示版无需 Blender。原创代码与场景保留权利，第三方资源适用各自条款。
