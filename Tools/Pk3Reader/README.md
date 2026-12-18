# Pk3Reader

读取 Gen3 `*.pk3` / `*.ek3`（80 字节 stored 或 100 字节 party 格式）的控制台小程序。
所有解析都直接复用 `PKHeX.Core` 里已有的 `PK3` 类，不再自己实现一份解析逻辑。

已加入 `PKHeX.sln`（位于 `Tools` 解决方案文件夹下），可直接在 Visual Studio / Rider 中把它设为启动项目后 F5 调试：

- Visual Studio：解决方案资源管理器右键 `Pk3Reader` → “设为启动项目” → F5。
- Rider：右上角运行配置选择 `Pk3Reader` → Run / Debug。
- 不传参数启动时程序会在控制台提示输入 PK3 路径；也可以在项目“调试/运行”属性里配置命令行参数。

## 运行

在仓库根目录执行：

```powershell
dotnet run --project Tools/Pk3Reader -- path\to\your.pk3
```

或者先构建，然后把文件拖到生成的 exe 上：

```powershell
dotnet build Tools/Pk3Reader -c Release
.\Tools\Pk3Reader\bin\Release\net10.0\Pk3Reader.exe path\to\your.pk3
```

可以一次传多个文件：

```powershell
dotnet run --project Tools/Pk3Reader -- a.pk3 b.pk3 c.ek3
```

## 能显示什么

- 文件大小、80/100 字节格式、输入是否加密、checksum 是否有效
- 物种（全国图鉴 ID + 内部物种 ID）、形态、PID、TID/SID、闪光、性格、性别、特性、昵称、OT、语言、版本、球种、道具
- 等级 / EXP、蛋状态、Fateful、Pokerus、捕获地/捕获等级、标记
- 六维 IV / EV、觉醒力量类型与威力
- 4 个招式、PP、PP Ups
- 华丽大赛数值、G3 缎带
- 队伍附加数据（0x50..0x63）
- 解密后的 80 字节 hex dump（100 字节文件还会显示队伍区 20 字节）

## 实现要点

- `EntityFormat.GetFormat(raw) == EntityFormatDetected.FormatPK3` 确认文件是 PK3 尺寸（80 或 100）。
- `PokeCrypto.IsEncrypted3(raw)` 先判断方向（checksum 是否匹配）。
- `new PK3(raw.AsMemory())` 在构造函数里会自动：数据加密时解密、80 字节时补零到 100 字节。
- 后续全部通过 `PKM` / `PK3` 的属性读取字段，字符串由 `StringConverter3` 按文件里的语言解码，物种由 `SpeciesConverter` 从内部 ID 映射到全国图鉴 ID。
