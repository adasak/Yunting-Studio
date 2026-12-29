# 从一把餐椅看云庭的编辑流程

以一楼餐厅为例。用鼠标抓住餐椅一角，把椅子拖离桌面，拖圆环旋转，再按 Enter 放下。切回漫游后，刚才放置的餐椅仍然留在原地，人物需要绕过它。这个过程由一份布局数据、两种相机和同一套空间规则衔接。

![家具目录与餐厅](../Showcase/catalogue.png)

## 1　场景与状态

```mermaid
flowchart LR
  A["预烘焙场景与目录"] --> B["Residence.Read 后台解包"]
  B --> C["Unity 主线程装配"]
  C --> D["InteriorDesign 布局状态"]
  E["编辑相机与手势"] --> D
  D --> F["摆放约束"]
  D --> G["漫游与交互"]
  D <--> H["本地 JSON 方案"]
  H --> I["Editor 批量检查"]
  F --> J["几何与门扇扫掠"]
  I --> J
```

- [Tour](../Assets/Scripts/Tour.cs) 后台读取数据，再在主线程创建网格和材质。[Residence](../Assets/Scripts/Residence.cs) 按分组装配房屋、活动门扇、可替换屋顶和家具。
- [InteriorDesign](../Assets/Scripts/InteriorDesign.cs) 将网格资源与实例状态分开。方案记录实例编号、样式、变换和支撑关系。一次连续拖动在确认时提交，取消时恢复快照，撤销栈最多保留 100 步。
- [DesignInput](../Assets/Scripts/DesignInput.cs) 管理三套手动存档，先写临时文件再替换原文件。Windows 默认目录为 `%USERPROFILE%\AppData\LocalLow\Yunting Studio\云庭 Studio\Studio`。
- [WalkField](../Assets/Scripts/WalkField.cs) 在楼梯平台等高度重叠区域选择接近当前脚底的可达表面。自动参观和键盘漫游使用相同的移动与开门逻辑。

## 2　连续手势与空间约束

[PlacementGesture](../Assets/Scripts/PlacementGesture.cs) 保留初始抓取点到物件中心的偏移，拖动时避免物件突然跳到光标中心。拖动旋转环时，把光标方向换算为平面角，累积相邻帧的最短角差。越过 ±180° 时仍沿原方向转动。自由模式按 1 厘米、1° 调整，打开吸附后按 10 厘米、15° 调整，按住 Alt 暂时解除吸附。

[PlacementRules](../Assets/Scripts/PlacementRules.cs) 检查支撑、可放置地面、家具间重叠和门扇干涉。挂画、桌面摆件与落地家具遵循不同约束。移动桌几时同步检查附着物，避免只验证底座。

### 门的两个端点都没碰到，为什么仍会挡门？

[Geometry.cs](../Assets/Scripts/Geometry.cs) 的 `DoorSweep` 以 0 到 1 表示门的开度，用门扇和物件的平面投影求解碰撞。旋转矩形测试基于分离轴定理，容差约 5 毫米。

- **推拉门**沿各条分离轴裁切重叠时间区间，求所有区间的交集。
- **平开门**先按转轴的最大可达半径排除远处物件，再求顶点经过投影边界的角度。排序候选开度，分段检验重叠并返回一个实际干涉姿态。
- **回放与修复**使用返回的开度复现冲突。就近移位逐圈搜索候选位置，给出可行位置，由用户确认。此搜索有范围和步长限制，不保证全局最优。

运行时和 [Editor 批量检查](../Assets/Scripts/StudioLayoutAudit.cs) 复用门扇几何与主要约束。运行时还依赖行走场、场景拾取与具体支撑面。批量检查可读取布局文件并导出 CSV，覆盖编号、家具重叠、支撑和门扇干涉。几何近似用于交互预览，不作为建筑施工依据。

## 3　资源与体积

仓库已包含用于构建的 [StreamingAssets](../Assets/StreamingAssets)。各数据文件仅使用场景局部坐标。路网、地表与行走场为演示版本，远处的林带与山脊由贴片和全景图表现。

| 文件 | 作用 |
| --- | --- |
| `home.yt` | 长度前缀的 JSON 和 544 个网格批次，包含不同风格及备选构件，合计 4,820,905 个三角形。该值为资源合计，单帧可见量随视角和方案变化。 |
| `design.yt`、`contours.yt` | 家具目录与放置轮廓。目录窗口保存时可另生成 `stock.yt` 覆盖库存参数。 |
| `paths.yt` | 分层的可行走高度和可放置区域。 |
| `illumination.yt` | 预计算光照，按通道拆分并在每行差分。 |
| `grove.yt`、`ridge.yt` | 植被图集和远山背景。 |

网格位置按批次定原点和步长，量化为每轴 16 位。坐标和索引经过差分、ZigZag 编码及高低字节分流，再使用 DEFLATE 压缩。[CompactCodec](../Assets/Scripts/CompactCodec.cs) 将它们解成 28 字节顶点和 16 位索引。贴图按用途使用 BC6H、BC7 或 DXT1。[导入配置](../Assets/Editor/CompactBuild.cs) 会在打包前复核。

![住宅前院的漫游画面](../Showcase/courtyard.png)

## 4　可复现的验证

在仓库根目录运行以下 PowerShell 命令。Unity 编辑器需先激活许可，并关闭同目录中已打开的工程。`$unity` 指向已安装的 Unity 2022.3.62f3c1 编辑器。

```powershell
# 独立 .NET Framework 测试
powershell -NoProfile -File .\Tests\Run.ps1

# 设置环境变量 UNITY_EDITOR 为本机 Unity.exe 路径
$unity = $env:UNITY_EDITOR
$proc = Start-Process -FilePath $unity -Wait -PassThru -WindowStyle Hidden -ArgumentList "-batchmode -quit -projectPath `"$PWD`" -executeMethod CompactBuild.Windows -logFile `"$PWD\build.log`""
if ($proc.ExitCode -ne 0) { throw "Unity build failed" }

# 需要支持 Direct3D 11 的图形环境
$proc = Start-Process -FilePath .\Player\Yunting.exe -PassThru -Wait -WindowStyle Hidden -ArgumentList "-batchmode -force-d3d11 -screen-width 1280 -screen-height 720 -screen-fullscreen 0 --test-walk -logFile `"$PWD\walk.log`""
if ($proc.ExitCode -ne 0) { throw "Walk failed" }
Select-String -Path .\walk.log -Pattern 'WALK done|STUDIO PASS'

# 可选，使用 Python 3.10+ 标准库生成 Dist 下的 ZIP
python .\Tools\package.py
```

| 入口 | 检查内容 |
| --- | --- |
| [SweepTests](../Tests/SweepTests.cs) | 4 组中途相交的确定性用例，800 组固定种子随机用例。命中时独立投影矩形顶点验证碰撞姿态，未命中时对 301 个开度逐点反查。抽样反查不能证明所有输入均无漏判。 |
| [CodecTests](../Tests/CodecTests.cs) | 调用客户端同一解码器检查批次、缓冲长度、顶点范围、索引和终止标记。 |
| [VerifyAudit](../Assets/Editor/StudioLayoutAuditWindow.cs) | 检查初始方案，再主动注入重复编号、支撑丢失、重叠和平开门、推拉门冲突。 |
| [Checks](../Assets/Scripts/Checks.cs) · [DesignChecks](../Assets/Scripts/DesignChecks.cs) | 两条路线分别以 20、60、90 Hz 模拟步进并验证返程。覆盖 22 扇门、13 个房间视点、三种风格、抓取与旋转、附着、存取、撤销、回放和修复。 |

`--test-walk` 在程序旁的 `Logs` 生成诊断截图和样例布局，需目录可写。测试成功时进程退出码为 0，日志包含 `WALK done issues=0`。模拟步进频率并非实测帧率。

### 可选的 Blender 端验证

[export_mesh.py](../Tools/export_mesh.py) 展示如何读取应用修改器后的网格、交换坐标轴、修正三角形绕序、保留硬边、去重并输出 GCM1 网格。以下示例在 Blender 5.3.1 下以默认立方体运行，生成 1 个批次、12 个三角形。输出路径需尚不存在。

```powershell
blender -b --factory-startup --disable-autoexec --python-exit-code 1 --python .\Tools\export_mesh.py -- .\cube.ytmesh
powershell -NoProfile -File .\Tests\Run.ps1 -Mesh .\cube.ytmesh
```

导出示例只处理选中的网格与基础色，不会重建整套住宅的材质、导航和光照。完整住宅以烘焙数据提供。源码可重新构建客户端，原始建模工程不随仓库分发。
