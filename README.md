# Godot Waterways

一个**完全自包含、与具体游戏工程解耦**的 Godot 4.8 mono（C#）河道插件：用贝塞尔曲线生成带流向的河面网格，提供水面高度与流向查询，并可选对接 Terrain3D。

插件仓库根目录即插件目录（含 `plugin.cfg`），不包含 `project.godot` 或 `.csproj`，可直接作为 Git Submodule 挂进任意 Godot 4.8 .NET 工程。

## 核心特点

- **拿来即用，不挑目录名**：插件内部脚本、着色器、贴图、图标与场景资源全部通过 `ScriptPathAttribute` 和相对路径解析，不写死 `addons/` 下的文件夹名。
- **无外部工程依赖**：代码不引用任何业务项目的类、Autoload、主题或场景；Terrain3D 通过 `ClassDB` 动态访问，没有编译期依赖，未安装 Terrain3D 时照常编译运行。
- **独立的示例场景**：`example/river_example.tscn` 自带地面、相机、灯光、弯曲河道、浮力查询与漂浮方块，可直接运行；`example/smoke_test.tscn` 是无头冒烟测试。
- **可选的 Terrain3D 贴合**：`RiverManager.SnapCurveToTerrain3D()` 与编辑器 `River → Fit Curve to Terrain3D` 可把曲线点贴到 Terrain3D 表面；未安装时安全返回 0。

## 目录结构

```
plugin.cfg                   插件清单（仓库根即插件目录）
WaterwaysPlugin.cs           编辑器插件入口：注册 RiverManager / RiverFloatSystem 自定义类型与 River 工具条
common/                      共享数据与路径解析
  WaterwaysPaths.cs          由编译期 ScriptPath 推导插件根目录，支持任意挂载目录名
  ConstraintConstants.cs     River 工具条约束常量
  ConstraintType.cs          曲线点约束类型
  MaterialConstant.cs        默认材质常量
  RiverShaderSettings.cs     河面材质参数资源（[GlobalClass]）
  ShaderType.cs              内置 / 自定义着色器类型
river/                       运行时节点
  BaseMeshGenerator.cs       河道网格生成基类（曲线采样、网格构建、复制处理）
  RiverManager.cs            可摆入场景的河道节点（曲线、宽度、材质）
  RiverManager.Terrain3D.cs  可选的 Terrain3D 表面高度贴合
  RiverFloatSystem.cs        水面高度与流向查询（带 trimesh 碰撞）
ui/                          编辑器界面与 Gizmo
  RiverControl.cs            选中 RiverManager 时显示的 River 工具条
  river_control.tscn         River 工具条场景
  RiverGizmo.cs              曲线控制点、宽度手柄与约束编辑
  GizmoMaterials.cs / HandleState.cs / HandleType.cs / RiverEditMode.cs / RiverMenuActionType.cs
util/                        内部辅助
  HandlesHelper.cs / MeshGeneratorHelper.cs / PropertyGenerator.cs
  RiverCurveHelper.cs / RiverShaderHelper.cs / Terrain3DCompat.cs
shaders/river.gdshader       默认河面着色器
textures/                    默认法线、泡沫与流动噪声贴图
icons/                       自定义类型与工具条图标
example/                     自包含示例与冒烟测试
  river_example.tscn         可运行示例：弯曲河道、漂浮方块与水面查询
  smoke_test.tscn            无头冒烟测试场景
  WaterwaysSmokeTest.cs      冒烟测试脚本
  floating_cube.tscn / FloatingCube.cs / FloatSpawner.cs / ObjectDestroyer.cs  浮力示例组件
docs/THIRD_PARTY.md          上游来源与许可说明
tools/run_example.ps1        在隔离临时宿主工程里运行示例场景
```

## 安装方式

### 方式 A：Git Submodule 挂载（推荐）

在宿主 Godot C# 工程根目录执行：

```bash
git submodule add -b main https://github.com/bakneko/godot-waterways.git addons/godot-waterways
```

宿主工程编译时会自动把 `addons/godot-waterways/**/*.cs` 一起编译（Godot .NET SDK 默认编译项目目录下所有 `.cs`）。更新插件：

```bash
git submodule update --remote addons/godot-waterways
```

### 方式 B：直接复制目录

把仓库内容复制到宿主工程的 `addons/任意名字/` 目录下（去掉 `.git` 即可），运行一次带窗口的 `godot --path . --import` 生成导入缓存。

## 启用与配置

1. 在编辑器「项目 → 插件」中勾选 **Godot Waterways**。插件会注册 `RiverManager` 与 `RiverFloatSystem` 两个自定义类型，并在选中 `RiverManager` 时显示 River 工具条。插件也可以不启用，直接在场景里挂脚本使用。
2. 在 3D 场景中新建 `RiverManager` 节点，在检查器里编辑 `Curve`（贝塞尔曲线）与 `PointWidths`（每个控制点对应的半宽），必要时调整 `ShapeStepLengthDivs`、`ShapeStepWidthDivs`、`ShapeSmoothness`。
3. 选中 `RiverManager` 后通过工具条增删点、拖动手柄或约束到碰撞体 / 坐标轴 / 平面；`River` 菜单提供：
   - `Generate MeshInstance3D Sibling`：把当前河面网格复制为独立 `MeshInstance3D`；
   - `Re-center River (Clears Undo)`：把曲线中心移到节点原点并清空撤销历史；
   - `Fit Curve to Terrain3D`：把曲线点 Y 贴合到 Terrain3D 表面（可撤销）。
4. 需要查询水面高度与流向时，在 `RiverManager` 下添加 `RiverFloatSystem` 子节点。它会在网格更新后生成碰撞体（默认物理层 256），对外提供：
   ```csharp
   var floatSystem = GetNode<RiverFloatSystem>("RiverManager/RiverFloatSystem");
   float height = floatSystem.GetWaterHeight(worldPosition);       // 未命中返回 DefaultHeight
   Vector3 flow = floatSystem.GetWaterFlowDirection(worldPosition); // 归一化流向
   ```
5. `RiverManager.ShaderSettings` 管理河面材质：`MatShaderType` 可选内置 `Water`、空 `None` 或自定义 `Custom` 着色器；内置着色器的参数会按前缀自动分组到检查器。

### 常用参数

| 节点 | 属性 | 默认 | 说明 |
|---|---|---|---:|
| `RiverManager` | `Curve` | 两点直线 | 河道中心线 |
| `RiverManager` | `PointWidths` | `[1, 1]` | 各控制点半宽 |
| `RiverManager` | `ShapeStepLengthDivs` | `3` | 沿河长度方向细分 |
| `RiverManager` | `ShapeStepWidthDivs` | `5` | 沿河宽度方向细分 |
| `RiverManager` | `ShapeSmoothness` | `0.5` | 转角平滑程度 |
| `RiverManager` | `Terrain3DPath` | 空 | 可选 Terrain3D 节点路径；留空时在当前/编辑场景中查找第一个 Terrain3D |
| `RiverManager` | `Terrain3DSurfaceOffset` | `0.05` | 贴合 Terrain3D 表面时附加的高度 |
| `RiverFloatSystem` | `MaxDepth` | `25` | 向下探测水面的最大深度 |
| `RiverFloatSystem` | `DefaultHeight` | `0` | 未命中水面时的返回值 |
| `RiverFloatSystem` | `FlowBakeInterval` | `5` | 流向采样曲线的烘焙间隔 |
| `RiverFloatSystem` | `FloatLayer` | `256` | 水面碰撞体使用的物理层 |

## 运行自带示例

### 方式 1：隔离环境脚本（不污染插件目录）

```powershell
powershell -ExecutionPolicy Bypass -File tools/run_example.ps1
# 无头冒烟测试：
powershell -ExecutionPolicy Bypass -File tools/run_example.ps1 -Headless -Scene example/smoke_test.tscn -QuitAfter 120
```

脚本会在系统临时目录创建宿主工程，把插件镜像到 `addons/godot-waterways/`，编译并启动 Godot，退出后自动把临时目录移入回收站（加 `-KeepTemp` 可保留排查）。

### 方式 2：挂进宿主工程后直接运行

```bash
dotnet build
godot --path . res://addons/godot-waterways/example/river_example.tscn
godot --headless --path . res://addons/godot-waterways/example/smoke_test.tscn
```

`example/river_example.tscn` 运行后按空格/回车（`ui_select`）会在河道上游生成一个漂浮方块，可观察它随水流漂动与水面高度查询；`smoke_test.tscn` 跑完会打印 `WATERWAYS_SMOKE_PASS` 并退出。

## 许可证与致谢

MIT License（见 [LICENSE](LICENSE)）。来源与第三方说明见 [docs/THIRD_PARTY.md](docs/THIRD_PARTY.md)。
