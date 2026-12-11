# BlackFlowSpire 本地回归测试

从仓库根目录运行以下命令。需要支持 `net9.0` 的 .NET SDK 和 .NET 9 运行时。首次还原测试依赖时需要访问 NuGet。

```powershell
dotnet run --project tests/BlackFlowSpire.Tests.csproj
```

该命令使用 xUnit 的进程内运行器。支持 Microsoft Testing Platform 的环境也可在 `tests/` 目录执行 `dotnet test`。

- 地图生成、道路校验、关卡分配和 JSON 往返。
- 探索寻路、行动力、迷雾、房间结算、密道和加工零件移动。
- 误入奇境各区域、支付与读档后传送、零行动力退场判定。
- 追猎状态和联机操作员轮换。

测试直接编译项目的玩法源码，无需安装游戏依赖或启动 Godot。Godot 场景、Harmony 补丁、RitsuLib 存档槽和实际联机传输需要在游戏环境验证。测试目录已从 Mod 打包中排除。
