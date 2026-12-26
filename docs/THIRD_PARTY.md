# 第三方来源与许可

本插件是 [waterways-net](https://github.com/Tshmofen/waterways-net)（作者 Tshmofen / Timofey Ivanov）的 Godot 4.8 .NET 分支，原始河道工具由 Kasper Arnklit Frandsen 的 [Waterways](https://github.com/Arnklit/Waterways) 移植而来。

- 代码与随插件分发的贴图、图标沿用上游 MIT License，见仓库根目录 [LICENSE](../LICENSE)。
- `shaders/river.gdshader`、`textures/*.png`、`icons/*.svg` 来自上游仓库。
- Terrain3D 为可选集成，插件只通过 `ClassDB` 动态访问，不打包也不依赖 [Terrain3D](https://github.com/TokisanGames/Terrain3D) 的 GDExtension。
