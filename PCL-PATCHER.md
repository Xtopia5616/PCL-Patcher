# PCL 2.99.0.x IL patcher：实现、实测与更多方式

作者：**Xtopia**（开发协助：DeepSeek）

> **2026-12-25 更新（PCL 适配 1.2.0；1.2.1 与 1.3.0 增补见 §12.5、§12.6）**：已适配上游 `2.99.2.0` 正式版（421）与快照版
> （422）。第 0–11 节保留对 2.99.0.x 的实现与实测记录，其中“RestrictMcDownload 是
> 编译器折叠的常量”“后续版本通常无需改代码”等结论只适用于当时的构建。2.99.2.0 的
> 新 IL 形状、门禁迁移、降级事故根因与修复见新增的 **§12**。

> 许可证：[LICENSE](LICENSE)（MIT；PCL 派生文件除外） ·
> 免责声明：[DISCLAIMER.md](DISCLAIMER.md)

目标文件：`D:\Minecraft\Plain Craft Launcher 2.exe`
版本：`2.99.0.1`，SHA-256 `0db34e19d9eeb6d496d20fabe786ec16bbd36ba6b0ccdc8d29cb7e909c114397`
也支持 `2.99.0.0`，SHA-256 `6b6e1260cb5a1d6a303855f1c60cab3d0bc1aebba7e40a964180188b271e7386`
以及快照版 `2.99.0.0`（2026-10-29），SHA-256
`5b64d6d540c376390470cea3ab99d47661e8bca81be2ba647ea83e7d2e9428fa`

> 本机副本上的研究性 PoC：默认原地替换源文件，替换前自动备份为 `.bak`，可用 `--restore` 还原。
> 不要分发修改版，也不要把来源不明的“修复版”当成可信文件。

## 0. 目标结构

PCL 不是 .NET single-file bundle，而是正常的托管 PE（.NET Framework 4.x，WPF）：

```
runtime  : v4.0.30319
machine  : I386
types    : 665
resources: 2
```

因此 dnlib 可以直接 `ModuleDefMD.Load(PCL.exe)`，不需要先抽取内嵌程序集。
`ModSecret` 里的常量是 **literal**：

```
PCL.ModSecret::RestrictMcDownload  literal=True  const=True
--- instructions referencing RestrictMcDownload ---
  count=0
```

所有使用点都被编译器折叠掉了，所以“把 True 改成 False”没有用。

## 1. PatchPlan

`PclPatcher` 现在把补丁拆成可独立验证的步骤：

| 步骤 | 作用 |
|---|---|
| `DownloadLeftCtor` | 删除 ctor 里隐藏“原版游戏”入口的 4 段 UI 调用 |
| `ModifyCard` | `CardMinecraft.Visibility`：Collapsed → Visible |
| `ExtraUiEntries` | 更新提示“下载”按钮、Mod 禁用页下载按钮、启动页空状态、资源详情安装按钮、版本选择“导入整合包” |
| `ModpackInstall` | 重建 `IL_02DA` 的七路 `switch` + 恢复无参入口的文件选择 |
| `LoaderInit` | 重建为真正的 `DlClientListLoader` |
| `CurseForgeMirror` | `ModNet.SendRequest` 入口把 `api.curseforge.com` 改写到 `mod.mcimirror.top/curseforge`，官方 API 连不上时搜索/详情仍可用 |
| `RestoreLinkEntry` | `PageSetupUI.HiddenRefresh`：联机页签和设置项从写死的 `Collapsed` 恢复为 `Visible` |
| `LinkIgnoreDisable` | 把 `InitConfig` 里的 `DisableReason2` / `MinVersionCode` 查询键改名，官方配置不再触发联机kill switch |
| `LinkRequireCustomPeer` | 重建 `GetTargetPeers`：没有填自定义节点时给出明确提示并中止，不再请求已失效的节点列表 |
| `LinkPrecheckCustomPeer` | 在“创建房间/加入房间”入口先检查 `LinkCustomPeer`，为空时直接提示，不再先弹端口/邀请码输入框 |
| `LinkNoticeText` | `PageLinkMain.InitializeComponent` 加载后把联机页的示例文本按钮改成节点停服/自建说明 |
| `LinkPeerHint` | `PageSetupLink.InitializeComponent` 加载后改写“自定义节点”输入框的 ToolTip（原文案还在推荐已停服的公共节点） |
| `ForceFullPackage` | 默认：把更新入口改成强制走 `DownloadUrls` 整包，绕开按本地 exe MD5 命名的增量补丁 URL（打补丁后该 URL 必然 404） |
| `DisableSelfUpdate` | 可选 `--no-update`：把 `ModSecret.UpdateStart` 直接 `ret`，彻底关闭自更新（此时不再应用 `ForceFullPackage`） |

`RestoreLinkEntry` 起七个联机步骤只有在启用联机范围时才加入 PatchPlan；
`--download-only` 会跳过它们，不会触碰 `PageLinkMain` / `PageSetupUI`。
CurseForge 镜像属于下载组，`--download-only` 仍会应用。

每个步骤都有 `Apply` + `Verify`；写盘前跑全模块 IL 校验，写盘后再重新加载校验。

每个步骤都有 `Probe + Apply + Verify`；`Probe` 不修改模块，返回：

- `Ready`：锚点齐全，可以应用；
- `AlreadyPatched`：已经是补丁后的形状，跳过（幂等）；
- `Missing`：锚点缺失，required 步骤默认中止，optional 步骤跳过。

加 `--allow-partial` 可以强制跳过缺失的 required 步骤，用于新版本探测；不建议直接写盘。

## 2. 版本适配与指纹

`Profiles` 里保存已知版本的 `Version + SHA256 + 方法指纹`。当前已知：

```
version: 2.99.0.0
sha256 : 6b6e1260cb5a1d6a303855f1c60cab3d0bc1aebba7e40a964180188b271e7386

version: 2.99.0.1
sha256 : 0db34e19d9eeb6d496d20fabe786ec16bbd36ba6b0ccdc8d29cb7e909c114397
```

会校验 7 个关键方法的 IL 指纹：

```
PageDownloadLeft..ctor
PageDownloadInstall.LoaderInit
ModModpack.ModpackInstall/3
PageSelectLeft.McFolderListUI
PageDownloadResourceDetail.InitializeStackResourceVersions
PageInstanceModDisabled.BtnDownload_Loaded
PageLaunchLeft.RefreshButtonsUI
```

指纹不一致时默认中止；`--dry-run` / `--force` 下只警告并继续。
查看任意版本的指纹：

```powershell
.\dist\PclPatcher.exe "PCL.exe" --fingerprints
```

新版本可以先跑：

```powershell
.\dist\PclPatcher.exe "PCL.exe" --dry-run
```

它会打印每个步骤的 `Ready / AlreadyPatched / Missing` 和指纹对比，不会写文件。

### 2.1 2.99.0.0 与 2.99.0.1 的差异

两个版本的 7 个指纹里有 4 个不同，但不是所有差异都意味着“需要多打补丁”：

| 站点 | 2.99.0.0 | 2.99.0.1 | 处理 |
|---|---|---|---|
| `PageDownloadLeft..ctor` | 已经是 `PageID = 0`、无隐藏语句 | 4 段隐藏调用 + `PageID = 2` | 0.0 跳过，0.1 删 4 段 |
| 更新提示“下载”按钮 | 原本就有 | 空字符串占位 | 0.0 跳过，0.1 改字符串 |
| Mod 禁用页下载按钮 | 原本就有 `UiHiddenPageDownload` 逻辑 | 被写死为 `Collapsed` | 0.0 跳过，0.1 重建 |
| 启动页空状态 | 原本就有 `UiHiddenPageDownload` 逻辑 | 被写死为 state 1 | 0.0 跳过，0.1 重建 |
| 资源详情安装按钮 | **被删掉**（无 `Install_Click`） | 被删掉 | 两个版本都要补 |
| 版本选择“导入整合包” | 原本已插回面板 | 被删掉 | 0.0 跳过，0.1 补插 |

因此 `ExtraUiEntries` 的探测改成了**逐站点判断**（`IsUpdatePromptPatched` 等 5 个
`Is*Patched`），`Apply` 只补缺失的站点、最后统一 `Verify`，不再要求一次正好改 5 处：

```text
2.99.0.0  patch : ExtraUiEntries  1     # 只补资源详情安装按钮
2.99.0.1  patch : ExtraUiEntries  5
```

旧实现用“更新提示是否有下载按钮”一个信号代表全部 5 个站点，会在 2.99.0.0 上误判为
`AlreadyPatched` 并把整组跳过，结果是资源详情页仍然没有“安装”按钮。

### 2.2 快照版与“后续版本”的自动适配

PCL 的快照版（快照版渠道）和正式版**共用数字版本号**：快照版日志写
`程序版本：快照版 2.99.0.0`，但 `FileVersion` 还是 `2.99.0.0`。因此指纹表里
`2.99.0.0` 有两条 profile：正式版与 2026-10-29 快照版，靠 `Channel` 区分。

构建身份按四段解析（`BuildIdentity.cs` / `FileOperations.ResolveBuild`）：

| 顺序 | 判据 | 结果 | 是否需要 `--force` |
|---|---|---|---|
| 1 | SHA-256 命中 profile | `exact`，用该 profile 的指纹复核 | 否 |
| 2 | 7 个锚点方法指纹全部命中某个 profile | `structural`，按该版本方案补丁 | 否 |
| 3 | 同目录 `.bak` 命中 profile **且** 源文件带本工具的补丁形状（`LooksPatched`） | `patched`，从 `.bak` 原版重打 | 否 |
| 4 | 都不命中 | `unknown` | 是（GUI：允许未知版本）；日志另给 `closest: 版本 (n/7)` 仅作提示 |

第 4 段只跳过身份校验：`--force` 不包含降级许可，降级要显式 `--allow-downgrade`。
`closest` 由部分指纹匹配算出，只出现在日志/`--identify` 里，不参与选择补丁变体。

第 2 段排在第 3 段前是有意的：锚点指纹扛得住“重新构建”，扛不住“打补丁”，
所以先证伪“已补丁”再谈备份，见 §2.3。

快照重建通常只改时间戳/资源/非锚点代码，锚点指纹不变，于是第 2 段直接放行——
这就是“后续所有快照版不用改代码也能打”的机制。第 2 段仍然要过全部 `Probe`、
写盘前后两轮 `Verify` 和全模块 IL 校验，所以不会因为跳过哈希而少做安全检查。

渠道识别不联网、不读配置：启动器自己把 `快照版 2.99.0.0` / `正式版 2.99.0.0`
写在程序集的 `#US` 堆里（`PCL 版本：快照版 2.99.0.0`、`PCL 已更新至快照版 …`），
`DetectChannel` 直接扫描 PE 里的 UTF-16 字符串。同一数字版本号下，`release` 与
`snapshot` 用同渠道的 profile 优先匹配。

如果某个新版本的锚点真的移动了（第 2 段也匹配不上），用一条命令把它收录：

```powershell
# 打印渠道、SHA-256、7 个指纹、全部 Probe 结论和可粘贴的 C# 条目
.\dist\PclPatcher.exe "新的 PCL.exe" --adopt

# 直接写入 %LOCALAPPDATA%\PclPatcher\profiles.tsv（不用重新编译，GUI 也立即跟随）
.\dist\PclPatcher.exe "新的 PCL.exe" --adopt --save

# 便携用法：把 profiles.tsv 放到指定路径
$env:PCLPATCHER_PROFILES = '.\PclPatcher.profiles.tsv'
.\dist\PclPatcher.exe "新的 PCL.exe" --adopt --save
```

外部 profile 文件是一行一个构建的 TSV：

```text
build <TAB> 版本 <TAB> sha256 <TAB> 渠道 <TAB> 构建日期 <TAB> 方法=指纹;方法=指纹;…
```

`--profiles` 会同时列出内置与外部条目；重复的 SHA-256 以先出现的为准。
输出头部的 `profiles 5` 之后有 `feature probe` 能力标记：GUI 只有看到它才会调用
`--probe` 读取逐步骤状态；旧 patcher 不认识未知开关，会把它当成一次正常的原地补丁，
这个握手就是用来避免误写的。

GUI 对未收录的构建会先跑一次 `PclPatcher --identify`：返回 `match=structural`
时版本行显示“2.99.0.0 快照版（结构匹配）”，可以直接开始补丁，不需要勾选
“允许未知版本”。只有 `match=unknown` 才会弹“版本不匹配”。

### 2.3 自更新之后 `.bak` 失配（快照 0.0 → 0.1 实测）

PCL 的检查更新会**原地替换 exe**，但不会动 `PclPatcher` 生成的 `.bak`，于是升级后
本机状态是“新官方 exe + 旧原版 `.bak`”：

```text
Plain Craft Launcher 2.exe      2.99.0.1 快照版 (416)   6,019,072   ← 官方新构建
Plain Craft Launcher 2.exe.bak  2.99.0.0 快照版 (414)   5,985,280   ← 上一代的原版
```

旧逻辑把“源文件哈希未知 + `.bak` 命中 profile”直接当成“源文件已补丁”，于是在
0.1 上出现三处错误：

1. 报告 `fp : skipped (source is already patched)`，7 个锚点指纹没有复核；
2. 用 0.0 的 profile 解析 0.1 的文件；
3. 写盘时 `PrepareBackup` 认为 `.bak` 不该被覆盖，**保留 0.0 的备份**——此后
   `--restore` 或改选项重打都会把启动器悄悄降级回 0.0。

修复分三层，都在“先证伪，再相信备份”这个前提上：

| 位置 | 修复 |
|---|---|
| `ResolveBuild` | 结构指纹判定移到 `.bak` 之前；`.bak` 分支额外要求 `LooksPatched(module)`，否则打印 `ignoring the backup` 继续走指纹 |
| `DetectPatchedSource` | 已经过 `LooksPatched`，再加版本闸门：源文件与 `.bak` 的 `FileVersion` 不同就拒绝（`--allow-downgrade` 才降级），提示先放回对应版本的完整包 |
| `PrepareBackup` | 源文件是已验证原版（`exact` / `structural`）而 `.bak` 哈希不同 → 判定为过期备份，刷新为当前版本 |

`--restore` 也补了一句 `WARN`：备份版本与源文件不同时明确写出“还原会降级到备份版本”，
因为从 0.1 还原到 0.0 是合法操作，但不该静默发生。

修复后同一条命令在升级后的目录里输出：

```text
version: 2.99.0.1
build  : 2.99.0.1 快照版
match  : exact sha256 → 2.99.0.1 快照版        # 收录该构建之后；未收录时是 structural
fp     : all 7 known method fingerprints match
backup : refreshing stale backup …\Plain Craft Launcher 2.exe.bak
written: …\Plain Craft Launcher 2.exe
```

快照 0.1（构建 416）的 7 个锚点指纹与 2.99.0.1 正式版**完全相同**，所以它既是
“结构匹配”的样本，也被收进 profile 变成 `exact`；构建号 416 来自启动日志
`程序版本：快照版 2.99.0.1 (416)`。


## 3. 补丁流程

补丁分为**下载**与**联机**两组：默认两组都应用；`--download-only`（GUI 取消
“同时解锁联机”）只应用下载组，命令行输出里的 `scope` 会标明本次范围。

| 步骤 | 作用 |
|---|---|
| `DownloadLeftCtor` | 恢复“原版游戏”入口和默认子页 |
| `ModifyCard` | 恢复版本修改页的 MC 卡片 |
| `ExtraUiEntries` | 更新提示“下载”、Mod 禁用页、启动页空状态、资源详情安装、导入整合包 |
| `ModpackInstall` | 七路 `switch` + 无参入口文件选择 |
| `LoaderInit` | 真实 `DlClientListLoader` |
| `CurseForgeMirror` | CurseForge API 走 MCIMirror 反代（下载组） |
| `RestoreLinkEntry` | 恢复标题栏“联机”页签和设置里的“联机”项（联机组） |
| `LinkIgnoreDisable` | 忽略官方配置里的 `DisableReason2` / `MinVersionCode`（联机组） |
| `LinkRequireCustomPeer` | 没有自定义节点时提示并中止（联机组，不内置默认节点） |
| `LinkPrecheckCustomPeer` | 建房/加入入口先检查节点（联机组） |
| `LinkNoticeText` | 替换联机页示例文本为节点说明（联机组） |
| `LinkPeerHint` | 改写“设置 → 联机 → 自定义节点”的悬停说明（联机组） |
| `LinkPeerButtons` | 隐藏“节点状态”按钮，把“贡献节点”按钮换成 EasyTier 官网链接（联机组） |
| `ForceFullPackage` | 更新走完整包（默认启用，`--no-update` 时跳过） |

成功日志：

```
[DlClientList Mojang] 发起网络请求（GET，https://launchermeta.mojang.com/mc/game/version_manifest.json）
[ModDownload] Mojang 官方源加载耗时：437ms，可优先使用官方源
[ModLoader] 加载器 LoaderTask`2 DlClientList Mojang 状态改变：Finished
```

## 4. 关键方法体

### 4.1 `PageDownloadLeft..ctor`

2.99 末尾多出：

```
ldarg.0; callvirt get_ItemInstall; ldc.i4.2; callvirt set_Visibility
ldarg.0; callvirt get_LabResource; ldc.i4.2; callvirt set_Visibility
ldarg.0; ldc.i4.2; stfld PageID
ldarg.0; callvirt get_ItemMod; ldc.i4.1; callvirt set_Checked
```

Patcher 不再整体重建 ctor，而是按模式删除这四段，保留未来版本可能追加的初始化代码。
删除前会检查分支/异常处理边界没有指向被删区间。

### 4.2 `PageDownloadInstall.LoaderInit`

2.99 的假加载器：

```
ldstr "关闭下载"
newobj LoaderTask<...>("关闭下载", 必定抛异常的 lambda, Nothing, 2)
call PageLoaderInit<...>(..., fakeTask, ...)
```

重建为：

```
ldarg.0; call ControlInit
ldarg.0; ldarg.0; callvirt get_LoadMinecraft
ldarg.0; callvirt get_PanLoad
ldarg.0; callvirt get_PanAllBack
ldnull
ldsfld ModDownload::DlClientListLoader
ldarg.0; ldftn _Lambda$__R3-4; newobj Action<...>
ldnull
ldc.i4.1
call PageLoaderInit<...>
ret
```

`_Lambda$__R3-4` 不再按名字硬编码：改为按签名 `void(LoaderTask<string,DlClientListResult>)` 且内部调用 `LoadMinecraft_OnFinish` 来定位。

### 4.3 `ModpackInstall`：IL_02DA 的七路 switch

2.99 把原来的 `Select Case PackType` 整段替换成一条 `throw`，而且这个位置是
解析 `try` 块里所有 `leave` 的汇合点：

```
IL_02DA: ldstr "为遵守相关法律法规……"
IL_02DF: newobj Exception::.ctor(string)
IL_02E4: throw
IL_02E5: ... finally 清理 ...
```

**单纯 NOP 没用**：会直接落到 `finally`，什么都不安装。Patcher 的做法：

1. 在 `IL_02DA` 原位置放 `ldloc.s V_4`（PackType）；
2. 插入 `switch`，7 个 case 分别调用：
   - `InstallPackCurseForge`
   - `InstallPackHMCL`
   - `InstallPackMMC`
   - `InstallPackMCBBS`
   - `InstallPackModrinth`
   - `InstallPackLauncherPack`
   - `InstallPackCompress`（default）
3. 每个 case 写日志、压 `File/Archive/ArchiveBaseFolder/InstanceName/Logo`、`call`、`stloc.0`、`leave retBlock`；
4. 在 `endfinally` 后插入 `handlerEnd: nop; retBlock: ldloc.0; ret`；
5. 把外层 `Finally` 的 `HandlerEnd` 指向 `handlerEnd`，让 `ret` 位于 handler 外；
6. 用 `ReplaceTargets` 把原来指向旧 `throw` 的 `leave` 和异常处理边界改到新的 dispatch 首指令。

无参 `ModpackInstall()` 也重建为：

```
Dialogs.SelectFile("选择整合包压缩文件", False, Nothing, Nothing)
→ FirstOrDefault<string>
→ ModpackInstall(File, Nothing, Nothing)
```

`SelectFile` 的 filter 参数是 `Nullable<OneOf<...>>`，这里用 `ldloca; initobj` 传默认值（不限制扩展名），避免构造复杂的嵌套泛型。

## 5. 额外入口

| 入口 | 做法 |
|---|---|
| `ModMinecraft` 更新提示的“下载”按钮 | 找到 `"Minecraft 更新提示"` 后第一个 `ldstr ""`，改成 `"下载"` |
| `PageInstanceModDisabled.BtnDownload_Loaded` | 重建 `Settings.Get<bool>("UiHiddenPageDownload") + HiddenForceShow + ShowHidden` 条件 |
| `PageLaunchLeft.RefreshButtonsUI` | 无版本时按 `UiHiddenPageDownload` 决定 state 1/2；不再无条件 1 |
| `PageDownloadResourceDetail.InitializeStackResourceVersions` | 在版本列表循环里按 `TargetResourceType == ModPack` 选择双委托 `ToListItem(Install_Click, Save_Click, ...)` 或单委托（两个委托类型不同，见下方“同名委托”） |
| `PageSelectLeft.McFolderListUI` | 在 `stloc.1` 后插入 `PanList.Children.Add(ItemInstall)`，恢复“导入整合包” |

### 5.0 两个同名委托（`ClickEventHandler`）

`ResourceVersion.ToListItem` 的签名是：

```text
ToListItem(PCL.MyListItem/ClickEventHandler,      ' 整行点击
           PCL.MyIconButton/ClickEventHandler,    ' 行尾“另存为”图标
           Boolean)                               ' IsBadDisplay
```

两个参数是**不同的嵌套类型**，简单名相同、`Invoke` 形状也相同（`(Object, EventArgs)`），
所以“把调用点里现成的 `newobj ClickEventHandler` 拿来用两次”能通过 dnlib 校验、也能写盘，
直到行被虚拟化创建时 `MyIconButton.add_Click` 里的 `DirectCast` 才抛
`InvalidCastException`——这就是 1.1.0 及更早版本“展开整合包版本卡片必崩”的原因
（2.99.0.0 / 0.1 / 414 / 416 四个构建都中）。

现在的做法：**从 `ToListItem` 的签名取两个参数类型**，分别 `FindMethod(".ctor")` 后各自
`newobj`；`InspectResourceDetailInstall` 同时把“图标槽必须是 `MyIconButton/ClickEventHandler`”
纳入 `Probe`/`Verify`。旧产物可用 `--force` 原地修复（只改那一个 `newobj`），结果与从原版
重打一致。细节见 [VERSIONS.md](VERSIONS.md) §4.6。

### 5.1 联机（无默认节点）

联机属于可选范围：只有勾选“同时解锁联机”才会写入以下七个步骤。联机部分
**不内置任何节点**，也不尝试恢复官方节点列表（`uptime.easytier.cn` 与
`easytier.meloong.com` 均已失效）。打上补丁后：

1. 标题栏出现“联机”，设置里出现“联机”项；
2. `InitConfig` 不再因为 `DisableReason2` / `MinVersionCode` 中止；
3. 点“创建房间/加入房间”时**先**检查 `LinkCustomPeer`：为空就直接弹
   “未填写自定义节点”并说明去哪里填，不会先弹端口/邀请码输入框；
   `GetTargetPeers` 也重建为同样的提示作为兜底，然后抛 `OperationCanceledException`；
4. 用户必须在 **设置 → 联机 → 自定义节点** 里填写一个可用 EasyTier 节点
   （例如 `tcp://183.66.27.22:39409`），房主和加入方填同一个；
5. EasyTier 模块未安装时，PCL 仍会按官方配置里的 `Downloads` 尝试下载
   `easytier-windows-x86_64-v2.4.5.zip`；下载失败时可手动解压到
   `%TEMP%\PCL\EasyTier\`：
   - `easytier-core.exe` → `联机模块.exe`
   - `easytier-cli.exe` → `联机模块 CLI.exe`
   - 保留 `Packet.dll`
   - 若手动预装模块，可把 `HKCU\Software\PCL\LinkEasyTierVersion` 设为字符串
     `1`（与官方配置的 `Link.EasyTierVersion` 一致），让 PCL 跳过重新下载。

联机入口踩过的两个 IL 坑（2.99.0.1 实测）：

- **静态入口不能 `ldarg.0`**：`Join()` / `Join(String)` 是 `Shared`（静态）方法，
  只有 `Create_MouseLeftButtonUp` 是实例方法。给静态入口插 `ldarg.0` 去调用实例的
  `Panic` 时，`Join()` 只有 0 个参数槽 → 非法 IL，CLR 在**第一次 JIT 该方法**时抛
  `InvalidProgramException`（“公共语言运行时检测到无效的程序”），弹窗顶层栈帧就是
  `PCL.PageLinkMain.Join`。表现正是“没填自定义节点 → 点加入房间 → 崩溃”。
  现在入口守卫按 `method.IsStatic` 分叉：静态入口调静态的 `ModMain.MyMsgBox`，
  实例入口才用 `Panic`。
- **不要用宿主运行时的 `Importer`**：patcher 自己跑在 net10 上，
  `new Importer(module).Import(typeof(X))` 解析的是**宿主**运行时，
  `typeof(OperationCanceledException)` 会在产物 AssemblyRef 里留下
  `System.Private.CoreLib 10.0.0.0`；.NET Framework 加载不到这个程序集，
  `GetTargetPeers` 一 JIT 就 `FileNotFoundException`。现在改为复用目标模块里已有的
  `mscorlib` 引用（`FindCoreLibCtor`）；`string.IsNullOrWhiteSpace` /
  `string.Concat` 因为 dnlib 对 `typeof(string)` 有特判，仍落在
  `module.CorLibTypes.String`，不受影响。

注意：

- 这个补丁只是让本机副本恢复联机入口，**没有改变“联机已关闭”的事实**；公开分发
  修改版仍受 PCL 许可与合规约束。
- 节点列表已死，所以自定义节点是必填项；不填只会得到明确提示，不会静默失败。
- 自定义节点由 PCL 设置页写入 `PCL\Setup.ini` 的 `LinkCustomPeer` 项（`Sources.Normal`），
  不是注册表；手动编辑时请保持 `Key:Value` 格式。
- `UiHiddenPageLink` / `UiHiddenSetupLink` 在 `Settings.Get` 的 `ForcedSettings` 里被写死为
  `true`，所以即使恢复了可见性，“隐藏联机页”开关也不会生效。
- 联机页底部的“示例文本 www.meloong.com”原本是 PCL 自带 XAML 里 `PanAlways` 下的示例
  按钮；`LinkNoticeText` 会在 `InitializeComponent` 加载后把它替换成节点停服/自建说明，
  并设置对应的 ToolTip。
- “设置 → 联机 → 自定义节点”的说明文字是 `PageSetupLink.xaml` 里 `TextCustomPeer` 的
  **ToolTip**（不是单独的 TextBlock），原文案还在让你填 `public.easytier.cn` 这类已经停服
  的公共节点。`LinkPeerHint` 在 `PageSetupLink.InitializeComponent` 加载后直接
  `TextCustomPeer.ToolTip = 新文案`，同样不改 BAML/.resources，也就不会碰上资源长度和偏移问题。
- 卡片下面的两个按钮也一起处理了（`LinkPeerButtons`）：它们没有 `x:Name`，取不到字段，于是往
  `PCL.PageSetupLink` 里新增一个私有静态方法 `FixLinkPeerButtons(DependencyObject)`，从 `PanMain`
  往下递归 `Panel.Children`，用 `MyButton.Text` 判断是哪一个：
  - 含“贡献”的按钮 → `Text = "EasyTier 官网"`、换 ToolTip，并把 `CustomEventService.EventData`
    改成 `https://easytier.cn/`（点击仍走原来的“打开网页”事件）；
  - 含“状态”的按钮（`节点状态`，指向已下线的 `uptime.easytier.cn`）→ `Visibility = Collapsed`。

  `MyCard` 本身就是 `Grid`，卡片内容也是 `Grid`/`StackPanel`，整棵子树基本是 `Panel`，所以不需要
  `VisualTreeHelper`；递归只认 `Panel.Children` 和 `Decorator.Child`（`MyCard` 内部可能用 `Border`
  包一层内容），因此也不用等布局完成，`InitializeComponent` 里就能走完。
- 官方配置若以后删掉 `Link` 段，模块下载与启动参数会缺失，需要重新适配。
- `PageSetupUI.HiddenRefresh` 的写死可见性意味着“设置 → 界面 → 隐藏联机页”开关
  不再生效。

### 5.2 CurseForge 与“官方源”

- **现象**：下载页的“整合包 / Mod / 数据包 / 资源包 / 光影包”列表由 `ResourceSearcher`
  同时查 CurseForge 和 Modrinth。搜索用的是写死的 `https://api.curseforge.com/...`，
  **不经过** `ModDownload.DlModRequest` 的“官方源 → 镜像源”回退，所以官方 API 一旦连不上
  （日志常见 `由于远程方已关闭传输流，身份验证失败`），列表就只剩 Modrinth 的内容，
  PCL 还会提示“无法连接到 CurseForge……”。
- **PCL 自带的镜像**：`ModDownload.DlSourceModGet` 里已经有
  `api.curseforge.com → mod.mcimirror.top/curseforge` 的替换，但只用于图标、文件地址等
  少数调用，不覆盖搜索与详情。
- **补丁做法**：在 `PCL.ModNet.SendRequest(string Url, …)` 入口插入 5 条 IL：
  ```
  ldarg.0
  ldstr "https://api.curseforge.com"
  ldstr "https://mod.mcimirror.top/curseforge"
  callvirt System.String::Replace(System.String, System.String)
  starg Url
  ```
  `SendRequest` 是所有 API 请求的公共入口（搜索、详情、版本列表、指纹查询都走它），
  改写一次即可覆盖全部 CurseForge API 调用；文件 CDN（`edge.forgecdn.net` /
  `mediafilez.forgecdn.net`）不在改写范围，仍然直连。
- **副作用与取舍**：
  - 改写是无条件的：即使官方 API 当前可连通也会走反代（PCL 自己的安装流程在选择
    “镜像源”时用的也是这套映射）。
  - 改写发生在 `SecretHeadersSign` 之前，`x-api-key` 不会再被加上；MCIMirror 不校验该头，
    实测 `v1/mods/search`、`v1/mods/{id}`、`v1/mods/{id}/files`、`v1/fingerprints/432`
    都返回 200。
  - 反代由第三方维护，若其下线需要换地址，或改回官方直连。
- **实测**（2.99.0.1，2026-10）：打补丁后点开“下载 → 整合包”，`开始 CurseForge 搜索`
  后约 2 秒返回 40 个工程，列表共 80 条；同一台机器上未打补丁时官方 API 会 TLS 被重置。

## 6. 构建与运行

默认**原地替换源文件**，替换前自动备份为 `<源文件>.bak`；只有显式传入第二个路径时才写到副本。

命令行：

```powershell
cd patcher-lab
dotnet build .\src\PclPatcher\PclPatcher.csproj -c Release
.\src\PclPatcher\bin\Release\net10.0\PclPatcher.exe `
  "D:\Minecraft\Plain Craft Launcher 2.exe"
```

首次运行会先备份、再原子替换；日志里的 `backup :` 就是可还原的 `.bak`。
对已打补丁的文件再次运行会先从 `.bak` 还原原版，再按当前参数重新补丁：这样改过
`--download-only` / `--no-update` 后不会把新选项叠在旧补丁上，`.bak` 也不会被覆盖。

升级过 PCL 之后这条规则换成另一种表现：`.bak` 是旧版本、源文件是新官方原版，
此时不打补丁就不会动 `.bak`；一旦补丁新版本，旧备份被判定为过期并刷新为新版本
（`backup : refreshing stale backup`），避免之后还原或重打把启动器降级。若源文件
已经是补丁状态而 `.bak` 版本不同（旧 patcher 留下的状态），直接拒绝并以
`--allow-downgrade` 作为显式降级开关；`--force` 只跳过身份校验，不再顺带允许降级。

还原：

```powershell
.\src\PclPatcher\bin\Release\net10.0\PclPatcher.exe `
  "D:\Minecraft\Plain Craft Launcher 2.exe" --restore
```

另存为（源文件不变）：

```powershell
.\src\PclPatcher\bin\Release\net10.0\PclPatcher.exe `
  "D:\Minecraft\Plain Craft Launcher 2.exe" `
  ".\PCL-patched.exe"
```

可选：

```powershell
--restore              # 从 <源文件>.bak 还原
--dry-run              # 只应用 + 校验，不写文件
--force                # 仅跳过已知哈希/指纹校验（不包含降级许可）
--allow-downgrade      # 已补丁源文件 + 旧版 .bak 时，显式接受降级重打
--allow-partial        # 缺失 required 步骤时跳过继续（用于新版本探测）
--download-only        # 只解锁下载，跳过联机七步
--no-update            # 把 ModSecret.UpdateStart 改成 ret，禁用自更新
--no-stop              # 不自动结束正在运行的 PCL
--fingerprints         # 打印关键方法指纹，供新版本适配
--probe                # 机器可读的逐步骤状态 + 构建身份（GUI 选中文件时读取，不写文件）
--profiles             # 输出受支持的版本列表（GUI 读取，无源文件也可运行）
```

未知构建（`match=unknown`）的处理：

- `--force` 只跳过身份校验，**不会**顺带允许降级；降级必须显式加 `--allow-downgrade`。
- 日志先打印 `closest: <版本> (n/7)` 和缺失的锚点，说明这个文件最像哪一版。它只用于
  提示，不参与选路：补丁步骤仍由每一步自己的 `Probe` 决定。
- 原地补丁成功后，patcher 会把刚保存的 `.bak` 作为**未验证构建**写入
  `%LOCALAPPDATA%\PclPatcher\profiles.tsv`（行尾 `auto`，文件里附一行注释），
  于是下次重打/`--restore` 不必再加 `--force`。已补丁的旧产物不会被收录，只告警。
- 退出码：`0` 成功（含“已是补丁状态”）；`2` 没有任何步骤被应用（未写盘）；
  `1` 失败（含被拒绝的降级）。

原地补丁/还原前会先结束正在运行的 PCL（按进程名或 exe 路径匹配），避免 Windows
锁住文件导致替换失败；不想自动退出时加 `--no-stop`。

一键构建：

```powershell
pwsh .\build.ps1
# PCL 不在默认路径时
pwsh .\build.ps1 -PclLauncherPath "D:\Games\Plain Craft Launcher 2.exe"
```

`dist\` 下得到两个文件：

| 文件 | 说明 |
|---|---|
| `PclPatcher.exe` | 约 36 MB，自包含单文件，完整补丁工具 |
| `PclPatcher.Gui.Net48.exe` | 约 38 MB，GUI 单文件；内嵌 `PclTheme.xaml`、自包含 `PclPatcher.exe`，以及供 `dotnet` 托管的 `PclPatcher.dll` 副本 |

GUI 的运行方式：

- 如果本机有 .NET 10 运行时，GUI 优先用系统已签名的 `dotnet.exe` 运行托管副本；
  否则使用内嵌的自包含 exe；
- 释放位置：自包含 exe 在 `%LOCALAPPDATA%\PclPatcher\bin`，托管副本在
  `%LOCALAPPDATA%\PclPatcher\managed`；两个目录不可写时都依次回退到 `%TEMP%`
  和 exe 同目录的 `.pclpatcher`；
- `dist\PclPatcher.exe` 同时是 GUI 构建时的 payload 输入；GUI 编译阶段会读取它。

> 为什么还要托管副本：部分安全软件（如联想电脑管家/火绒）会拦截**未签名 exe**
> 写入 `D:\Minecraft` 等目录，但允许签名过的 `dotnet.exe`/`powershell.exe` 写入。
> 这正是 `PATCHER_ERROR: Access to the path '...tmp' is denied` 的常见原因。
> 如果 GUI 本身被运行在受限沙箱里（例如 DSH 的 workspace-write 环境），子进程会继承
> 沙箱，签名 `dotnet` 也写不了沙箱外；补丁失败对话框会提供“以管理员身份重启”，
> 或把 exe 复制到桌面后直接运行。
> GUI 在检测到 .NET 10 时会自动走托管模式；命令行用户可改用
> `dotnet PclPatcher.dll "PCL.exe"`，或把 `PclPatcher.exe` 加入安全软件信任。

GUI 单独构建：

```powershell
dotnet build .\src\PclPatcher.Gui.Net48\PclPatcher.Gui.Net48.csproj -c Release `
  -p:PclLauncherPath="D:\Minecraft\Plain Craft Launcher 2.exe"
.\src\PclPatcher.Gui.Net48\bin\Release\net48\PclPatcher.Gui.Net48.exe
```

或直接使用发布包：

```powershell
.\dist\PclPatcher.Gui.Net48.exe
```

GUI 优先使用内嵌的 patcher；只有内嵌资源缺失时才回退到同目录、`dist` 或构建目录里的
`PclPatcher.exe`。GUI 是 **net48 WPF**，直接使用 PCL 的
`MyCard`、`MyButton`、`MyTextBox`、`MyComboBox`、`MyCheckBox`、`MyScrollBar` 控件；
控件模板和样式来自 PCL `Application.xaml` 的 `PclTheme.xaml`，不是简单模仿颜色。
PCL 控件不是独立 DLL，所以运行时从用户本机选择的 `Plain Craft Launcher 2.exe` 加载，
并通过 `AssemblyResolve` 从 `PCL.Resources.resources` 提取 `MeloongCore` / `PCLCS` 等依赖。

窗口按 PCL `FormMain` 的观感重做：56 px 蓝色标题栏 + 页面药丸（补丁 / 日志 / 关于），
120 px 白色左侧导航，#D5E6FD 页面底色，所有内容都放进 PCL `MyCard`。标题栏、
最小化和关闭按钮、拖拽、缩放由 `WindowChrome` 自己处理；最小化 / 关闭悬停是
PCL 风格的圆形高亮 + 轻阴影，窗口不提供最大化按钮（与 PCL 一致，双击标题栏仍可最大化）。
页面切换有淡入，开始补丁使用 PCL `MyButton` 的 `Highlight` 样式（白底蓝边/蓝字）。

页面分为三页：

- **补丁**：主程序 / 输出 / 选项，右侧是完整的补丁流程与运行环境（步骤随解锁范围增减，选中文件后先逐项探测并显示 待应用 / 已应用 / 未匹配）；窗口变窄时自动收成单列；
- **日志**：实时彩色日志、自动滚动、复制、清空；patcher 的启动横幅（署名 + 题记
  “Some birds aren't meant to be caged…”）会作为每次运行的日志开头；
- **关于**：应用信息、版本与更新（GitHub）、龙腾猫跃署名、PCL 项目与许可、Minecraft 正版提示。

“输出文件”默认就是源文件：点“开始补丁”会先确认、自动备份为 `.bak`，再原子替换；
旁边的“还原备份”随时把源文件恢复为原版。“另存为”仍然可以写到副本，此时源文件不变。
“补丁选项”里的“同时解锁联机”默认勾选：勾选 = 下载 + 联机，取消 = 仅解锁下载
（命令行 `--download-only`）。“自动退出 PCL”默认勾选，开始前会结束正在运行的 PCL，
避免文件被锁；不需要时取消勾选（命令行为 `--no-stop`）。

GUI 默认带 `app.manifest` 的 `requireAdministrator`：双击启动时 Windows 就会弹一次
UAC，拿到管理员权限后再点“开始补丁”/“还原备份”不会二次提权，也不会丢掉已经选好的
源文件。若用 `-p:PclPatcherNoElevation=true` 构建（自动化 / 截图用），或把清单改成
`highestAvailable`，则退回旧行为：非管理员点“开始补丁”先提示以管理员身份重启（UAC），
选“仍然继续”则以普通权限尝试，写入失败时给出对应的权限/安全软件提示。

提权后的两个限制：一是从资源管理器拖文件进窗口会被 UIPI 拦住，请用“浏览…”按钮；
二是“启动 PCL”改走 `explorer.exe` 代启，这样 PCL 和它拉起的 Java 仍是普通权限，
不会凭空继承管理员令牌。

关于页署名：**Xtopia**（开发协助：DeepSeek，本工具作者），并保留 PCL 作者龙腾猫跃的控件与设计署名。

警告、覆盖确认、启动前正版提示使用 PCL 风格的自绘对话框，不再弹出系统 MessageBox。
可拖入 exe；`Ctrl+O` 浏览、`F5` 开始、`Ctrl+1/2/3` 切页。选中文件或切换补丁选项时，
GUI 调 `PclPatcher --probe` 把每个步骤的 Probe 结果填进「补丁流程」（待应用 / 已应用 /
未匹配，悬停可看原因），不用先点开始；运行日志再按步骤名同步更新，失败时把当前步骤标红。

字体 `PCL English` 在运行时从用户本机 PCL 的 `resources/font.ttf` 提取到
`%LOCALAPPDATA%\PclPatcher\Fonts` 再加载，不随发布包分发。

PCL 的 `ModAnimation` 动画线程和 PCL 主窗体生命周期绑定，直接启动会去找 PCL 入口程序集，
所以这里不启动它，改用等价的 WPF 动画补交互。下拉框的 Popup 使用标准 `ScrollViewer` +
`ItemsPresenter`，不再嵌 `MyScrollViewer`/`MyScrollBar`，否则在自定义 `WindowChrome` 下
打开下拉会触发 `Popup.OnWindowResize` 的 `NullReferenceException`。

剩余差异主要是补丁页采用两栏（左操作、右流程）而 PCL 设置页是单栏，以及 PCL 官方
图标资源没有逐一对齐；控件、色板、标题栏、圆角、卡片阴影都来自 PCL 本体。

发布包**不包含 PCL 本体**；首次启动会自动找 `D:\Minecraft\Plain Craft Launcher 2.exe`，
找不到时弹文件选择框。

界面里的“版本”是**只读的自动识别结果**（一个不可点击的灰底字段，不是下拉框）：
按所选 PCL 的 SHA-256 在 `Profiles` 里查，补丁版则退回用同名 `.bak` 的 SHA-256 查；
查不到时显示“未识别版本”，没选文件时留空。它不提供手动选择，避免界面显示的版本
和实际被打补丁的文件不一致——这也正是旧版“明明显示 0.0、启动出来却是 0.1”的来源：
旧版那行显示的是**支持范围的下限**（`2.99.0.0`），跟当前文件无关。
字段的悬停提示会列出全部已收录版本和 `2.99.0.0+` 范围。

范围由 patcher 的 `Profiles` 表决定：GUI 启动后运行 `PclPatcher --profiles` 读取，
新增版本只需在 `src\PclPatcher\Profiles.cs` 的 `Profiles` 里加一条 profile，GUI 会自动跟随。
界面上统一显示为 `2.99.0.0+`，并加了 `PCL ` 前缀，避免和关于页里本工具自己的版本号混淆。

### 9.1 关于页：版本号与「检查更新」

关于页新增「版本与更新」卡片：版本号取自程序集元数据（`Directory.Build.props` 的
`<Version>`，不再手写进代码），右侧是「检查更新」按钮，下面常驻 GitHub 仓库与发布页链接；
页头另外把仓库网址原样写出来，方便复制。

点「检查更新」只读取公开的发布信息，不上传任何本机信息：

| 顺序 | 地址 | 用途 |
|---|---|---|
| 1 | `api.github.com/repos/Xtopia5616/PCL-Patcher/releases/latest` | 取 `tag_name` / `html_url` / 发布时间 |
| 2 | `github.com/Xtopia5616/PCL-Patcher/releases.atom` | API 不可用（限流、403、代理拦截）时的公开订阅源，不占 API 配额 |

版本比较按点分数字逐段比较：`v` 前缀与 `+build` 后缀会先剥掉，缺省段按 0 处理，
同号时正式版高于预发布版；因此 `1.1.2`、`v1.1.2.0`、`1.1.2+abc` 等价。

结果分三种：

- **已是最新**（或本机构建比线上还新）：绿色状态行；
- **发现新版本**：橙色状态行，同时弹窗告知线上/当前版本，并询问「立即更新」还是「稍后」；
  「稍后」不改动当前 exe，卡片下方仍保留发布页链接供手动下载；
- **检查失败**：红色状态行写明原因（DNS、连接中断、TLS、403…），发布页链接仍然可用。

「立即更新」不会静默执行，只在你点击确认后开始。1.3.0 的实际下载步骤与完整性规则如下：

| 步骤 | 来源 | 规则 |
|---|---|---|
| 1 | `releases/download/<tag>/PclPatcher.Gui.Net48.exe.sha256` | `<tag>` 来自检查结果，必须符合 `^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$` 且归一化后等于 `LatestVersion`；校验文件必须有且仅有一行 64 位 SHA-256（可带 `  PclPatcher.Gui.Net48.exe` 文件名） |
| 2 | 同一 `<tag>` 下的 `PclPatcher.Gui.Net48.exe` | 写入 `%LOCALAPPDATA%\PclPatcher\updates\<tag>\` 下的 `.part-<guid>`；流式限制最多 128 MiB，拒绝空包、长度不符与超过上限；HTTPS 下载遇到重定向时逐跳重验，不允许降为明文 |
| 3 | 本地校验 | 对下载完的字节计算 SHA-256，必须等于第 1 步声明的值；再用 `FileVersionInfo` 确认文件版本等于待安装的 `LatestVersion`，才原子改名为暂存 exe |
| 4 | 启动暂存 exe 的 `--apply-update` 辅助模式 | 暂存 exe 先自校验；旧 GUI 正常关闭后，把自身复制到目标 exe 同目录的临时文件并复核 SHA-256；`File.Replace` 原子替换目标并留下 `.update-old` 备份，再复核目标哈希 |
| 5 | 启动新版并收尾 | 新 GUI 保持原命令行参数启动；约 350 ms 内立即退出则视为启动失败并回滚备份、恢复旧版。成功后辅助进程删除备份，新 GUI 在后台重试清理暂存与残留临时文件 |

下载基址是编译进官方程序的常量 `https://github.com/Xtopia5616/PCL-Patcher/releases/download/`，
不采用 API/Atom 返回的下载地址，因此发布元数据只能决定经过白名单校验的 tag。任何一步失败时，
错误显示在红色状态行和「自动更新失败」对话框里，当前正在运行的 exe 保持不变（替换或新进程
启动失败时由辅助进程回滚），暂存部分文件会删除，更新按钮恢复可用。日志在
`%LOCALAPPDATA%\PclPatcher\update.log`。SHA-256 由同一 GitHub Release 发布，用于防止传输损坏
或内容与发布声明不符；它不等同于独立签名的代码身份认证。

读不到版本号时（例如自编译产物没有版本元数据），卡片显示「版本未知」，按钮直接打开
GitHub 发布页：这正是原先只写“版本未知”的位置，现在文案里就说明可以去 GitHub 检查更新。

调试 / 镜像：`PCLPATCHER_UPDATE_API` 可覆盖第 1 步的地址（Atom 兜底仍走 github.com）。
指向 `http://127.0.0.1:<port>/release.json` 的本地假 feed 即可回归上表三种结果——
回环地址会绕开系统代理。自更新另需一个**显式带 `-p:PclPatcherUpdateTestHooks=true` 编译的**
测试版本才会读取 `PCLPATCHER_UPDATE_TEST_BASE` 指向回环下载基址；正式构建不定义
`PCLPATCHER_UPDATE_TEST_HOOKS`，该环境变量完全无效，详见 §12.6。

选择逻辑有独立回归用例（`patcher-lab/.test/catalogtest`，纯 net48 控制台）：
0.0 原版 → `2.99.0.0`，0.1 原版 → `2.99.0.1`，0.1 已打补丁 → 靠 `.bak` 仍显示 `2.99.0.1`，
未知哈希 → `未识别版本`。

“查找 PCL”列表里的补丁状态同样按内容判断，不看 `.bak` 是否存在：还原会保留 `.bak`，
所以只有源文件 SHA-256 与同名 `.bak` 不同时才标“已打过补丁”，两者相同则标
“有原版备份”（`Common\PclPatchState.cs`，回归用例同上）。

关于页按重度使用规则在显著位置署名“龙腾猫跃”并放赞助链接，启动补丁版前提示购买 Minecraft 正版；
详见 [NOTICE.md](NOTICE.md)。

## 7. 校验与回归

Patcher 内置：

- 源文件版本 + SHA-256 白名单（`--force` 可绕过）；
- 临时文件写入 → 重新加载 → 逐步骤 Verify → 备份原文件并校验 → 原子替换；
- 备份只在需要时创建：已有 `.bak` 不覆盖；源文件是已知原版而备份过期时才刷新，
  版本升级留下的旧 `.bak` 因此在第一次补丁新版本时被换掉（§2.3）；
- `--restore` 先校验备份的 SHA-256 与 `PCL.ModMain` 类型，再经临时文件原子还原；
  备份版本与源文件不同时会打印“还原会降级”的 `WARN`；
- 已打补丁的文件再次运行会从 `.bak` 原版重新补丁，不叠加旧补丁；`.bak` 原样保留；
  “已补丁”必须同时满足“源文件哈希未知 + `.bak` 是已知原版 + 三个必选下载锚点已是
  补丁形状”，避免把“新 PCL 旁边留着旧 `.bak`”误当成补丁产物而被还原成旧版本；
  `ResolveBuild` 与 `DetectPatchedSource` 两处都走这条判据，且 `.bak` 的版本号必须与
  源文件一致，否则拒绝重打（`--allow-downgrade` 才接受降级）；
- `MaxStackCalculator` 计算最大栈深；
- 全模块 IL 校验：分支/switch 目标、异常处理边界、空方法体；
- 参数索引校验：`ldarg.*` 超出方法实参槽位（典型是往静态方法里塞 `ldarg.0`）立即中止——
  这类非法 IL 只有 JIT 时才炸，结构校验看不出来；
- 宿主运行时引用校验：产物里一旦出现 `System.Private.CoreLib` / `System.Runtime`
  引用就中止，避免把 net10 的 CoreLib 带进 .NET Framework 程序；
- 单文件 GUI 的内嵌 patcher 按 SHA-256 命名释放并复用，AppData/Temp 不可写时回退到
  exe 同目录。

原地补丁 + 备份 + 还原回归（不碰 `D:\` 的原文件）：

```powershell
# 复制一份 PCL 到工作目录
Copy-Item "D:\Minecraft\Plain Craft Launcher 2.exe" .\PCL-inplace.exe

.\dist\PclPatcher.exe .\PCL-inplace.exe            # 原地补丁，生成 .bak
.\dist\PclPatcher.exe .\PCL-inplace.exe --dry-run  # 已补丁：按 .bak 原版探测，不写盘
.\dist\PclPatcher.exe .\PCL-inplace.exe --no-update # 改选项再补：先还原原版，结果等同全新补丁
.\dist\PclPatcher.exe .\PCL-inplace.exe --restore  # 从 .bak 还原
```

GUI 的手工回归：拖入副本 → 右侧流程应先逐项显示状态（原版为“待应用”）→ 开始补丁 →
日志页应依次出现 14 个 `patch :` 步骤（`--no-update` 时最后一步换成 `DisableSelfUpdate`，同样 14 个）与
`verify : output reloaded`；再点“还原备份”，源文件 SHA-256 应回到原始值，
右侧重新探测后应回到“待应用”。

不开界面就能验证 IL 合法性：用 Windows PowerShell 5.1（.NET Framework）加载补丁产物，
`RuntimeHelpers.PrepareMethod` 会强制 JIT 目标方法，非法 IL 会立刻抛异常：

```powershell
$asm = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes('.\PCL-inplace.exe'))
$t = $asm.GetType('PCL.PageLinkMain')
foreach ($m in $t.GetMethods([Reflection.BindingFlags]'Public,NonPublic,Static,Instance') |
               Where-Object Name -in 'Join', 'GetTargetPeers') {
    try { [System.Runtime.CompilerServices.RuntimeHelpers]::PrepareMethod($m.MethodHandle); "OK  $($m.Name)" }
    catch { "BAD $($m.Name): $($_.Exception.InnerException.GetType().Name)" }
}
```

`Join()` / `Join(String)` / `GetTargetPeers()` 都应为 `OK`（外部依赖缺失时会是
`FileNotFoundException`，与 IL 是否合法无关）。

## 8. 更多方式与取舍

| 方式 | 现状 | 评价 |
|---|---|---|
| literal patch | 已移除（曾用于验证） | 无效，0 处 IL 引用 |
| 局部常量 patch | `ModifyCard` 在用 | 只能改 UI 可见性 |
| 方法体重建 | `LoaderInit` / ctor 删除 / 入口重建 | 主力手段 |
| 控制流重建 | `ModpackInstall` 已实现 | 最难，需处理 EH 边界和 `leave` 目标 |
| 调用点/委托重定向 | 资源详情页双委托 | 依赖编译器生成的闭包结构，需按签名匹配 |
| 运行时 Hook | 未实现 | Harmony/MonoMod/EasyHook；不改文件，但需要注入/启动器 |
| 代理启动器 | 未实现 | 启动时复制并补丁到临时文件；原文件不变 |
| 源码重编译 | 未实现 | 官方版有未公开补丁，重编译不等价 |

## 9. UI 到底改了什么

没有重建 XAML/BAML，也没有重画窗口。`InitializeComponent` 仍然加载 PCL 自己的 UI，
Patcher 只改 code-behind 里对 UI 属性的赋值：

| 位置 | UI 影响 |
|---|---|
| `PageDownloadLeft..ctor` | 删除 `ItemInstall/LabResource` 的 `Collapsed` 和 `PageID=DownloadMod`，让“原版游戏”入口可见、默认子页回到下载页 |
| `PageDownloadModify` | `CardMinecraft.Visibility` 从 Collapsed 改成 Visible |
| `ModMinecraft` 更新提示 | 第 4 个参数从 `""` 改成 `"下载"` |
| `PageInstanceModDisabled` / `PageLaunchLeft` | 重建隐藏条件，按钮/状态按设置显示 |
| `PageDownloadResourceDetail` / `PageSelectLeft` | 恢复“安装”按钮和“导入整合包”列表项 |
| `PageSetupUI.HiddenRefresh` / `PageLinkMain.InitializeComponent` | 恢复联机页签/设置项，并把示例文本换成节点说明 |

现在默认会恢复上述所有 UI 入口；如果只想恢复“原版游戏”下载页，可以取消勾选
“同时解锁联机”（命令行 `--download-only`），此时不会应用联机七个步骤。

## 10. 对 IL 形状的依赖

已经实现的降低依赖措施：

1. **能力探测**：每个步骤先跑 `Probe`（不修改模块），返回 `Ready / AlreadyPatched / Missing`；optional 步骤缺失自动跳过，required 缺失默认中止。
2. **语义锚点**：`PageSelectLeft` 的 local 不再写死 `Ldloc_1`，而是从 `stloc` 指令取实际 Local；`ModpackInstall` 会校验 `ldstr + newobj + throw` 三连，并从 `finally` handler 的 `HandlerStart` 找外层 finally，而不是硬算偏移。
3. **版本适配表**：`Profiles` 保存 `2.99.0.0` / `2.99.0.1` 的 SHA-256 和各自的 7 个方法指纹；未知版本允许 `--dry-run` 探测，写盘需要 `--force`。
4. **失败关闭**：ctor 必须 4/4、ExtraUi 的 5 个站点必须逐个 Verify 通过、Modpack 必须找到限制 throw；数量不对立即中止，不写半坏文件。
5. **幂等**：对已打补丁的 exe 再跑，会先从 `.bak` 还原原版再应用，结果与全新补丁一致；
   没有可用备份时 `Probe` 返回 `AlreadyPatched`，不会重复应用。

仍然依赖 2.99.0.0 / 2.99.0.1 的部分：

- `PageDownloadLeft..ctor` 的 4 段隐藏调用模式（只在 2.99.0.1 上需要删；0.0 已是补丁形状）；
- `LoaderInit` 的 callback/字段/`PageLoaderInit` 形状；
- `ModpackInstall` 的 `IL_02DA` 汇合点、7 个 `InstallPack*` 方法、无参入口；
- `PageDownloadResourceDetail` 的双委托 `ToListItem` 循环（两个版本都要补）；
- `PageSelectLeft` 的 `"导入整合包"` 字符串和对象初始化结构。

还可以继续做：

- 增加更多版本的 `PclProfile` 和指纹；
- 用 Harmony/MonoMod 做运行时 detour，按方法签名适配而不是 IL 偏移；
- 如果有源码和构建链，直接源码级修改更稳。

## 11. 边界

- 默认原地替换源文件；原文件保存在同目录的 `<源文件>.bak`，可用 `--restore` 或 GUI 的
  “还原备份”恢复。
- 如果 PCL 正在运行，Windows 会锁住 exe，替换/还原会失败；先退出 PCL 再重试。
- 如果日志出现 `cannot write to ... Access is denied`，源文件不会被修改；GUI 启动时
  已经通过 `app.manifest` 提权（一次 UAC），若仍被拦截，按第 6 节处理：
  把 patcher 加入安全软件信任、用 `--output` 写到可写目录。
- `.bak` 只保留最近一次确认的原版：已有备份不会在重复补丁时被覆盖；源文件是已验证原版而
  备份明显过期时才会刷新备份。
- 补丁强依赖 2.99.0.0 / 2.99.0.1 的 IL 形状；PCL 升级后 `--force` 可能写出不可运行的文件，必须先重新分析。
- `--no-update` 会关闭 PCL 的更新路径，包括手动检查更新；不需要时不要加。
- 不分发修改版；PCL 作者是按合规要求关闭功能的，第三方“修复版”也有安全风险。
- 许可与免责：本项目原创代码以 [MIT](LICENSE) 发布（PCL 派生文件除外），完整风险提示见
  [DISCLAIMER.md](DISCLAIMER.md)；补丁后的 PCL 属于修改版，不得再分发。中国大陆的
  游戏出版/进口/运营政策与 PCL 许可限制见该文第 4 节。

## 12. 2.99.2.0 适配与降级修复（2026-12-25，patcher 1.2.0）

### 12.1 两个新构建

| 渠道 | 构建 | 大小 | 原始 SHA-256 |
|---|---|---|---|
| 正式版 | 421 | 6,042,624 | `8799c6f7dcfd09f02f3f9c74bcda03740210248798702094bca4c08bbfd8f985` |
| 快照版 | 422 | 6,047,232 | `e06bbaf5a26d06105bfdafacac8cb9308bdf5725db5010e332d984cf5411add6` |

两者 FileVersion 同为 `2.99.2.0`，七锚点指纹也相同，但字节与渠道不同，profile 分两条。
新指纹（7 个锚点全命中时）为：

```text
PCL.PageDownloadLeft::.ctor/0                                      ca191eb64d73ba28
PCL.PageDownloadInstall::LoaderInit/0                              b72e7fb81e2e1f34
PCL.ModModpack::ModpackInstall/3                                   86934e28811007d8
PCL.PageSelectLeft::McFolderListUI/0                               50ae28338eedcf07
PCL.PageDownloadResourceDetail::InitializeStackResourceVersions/1  5ad3f128f863c19b
PCL.PageInstanceModDisabled::BtnDownload_Loaded/0                  b8d0ed182ea307bb
PCL.PageLaunchLeft::RefreshButtonsUI/0                             278163d78b8377b5
```

与 2.99.0.x 相比第 2/3/5 个已移动（4/7 命中），所以不能靠旧结构指纹。完整源文件
由官方仓库/官方签名更新配置取得并校验，实测日志构建号为 421 / 422。

### 12.2 运行时 `HasDeveloperKey`：旧限制不再折叠

2.99.2.0 去掉了 `RestrictMcDownload`，多个入口同时编译出 `true/false` 两臂，由
`PCL.ModSecret::get_HasDeveloperKey` 决定。它把旧 Probe 的否定判断变成假阳性：

```text
PageDownloadLeft..ctor       原生已无 4 段隐藏（默认 ctor），旧 Probe 的 count==0 => Already
PageDownloadModify           get_CardMinecraft; call get_HasDeveloperKey; brfalse; ldc.i4.0;
                             br.s; ldc.i4.2; callvirt set_Visibility
                             旧 Probe 只找 gets;ldc.i4.2;set 连续三连，count==0 => Already
PageDownloadInstall.LoaderInit
                             call ControlInit; call get_HasDeveloperKey; brtrue real
                             false 臂:"关闭下载" 假 LoaderTask（Action 抛异常） + 回调 + PageLoaderInit + ret
                             true  臂: ModDownload.DlClientListLoader + 回调 + PageLoaderInit + ret
                             旧 Probe 只要看见 DlClientListLoader 字段引用 => Already
```

因此旧 `LooksPatched`（上述三个 Already 的 AND）在**未修改的新版原版**上为真。
`DetectPatchedSource` 随后把源 exe 当成补丁产物；已知旧 `.bak` 一比对，1.1.3 先因版本
不同抛错（误导为“源文件已补丁，不能从旧备份重建”），同意 `--allow-downgrade` 或没有
版本守卫的路径就会从旧 `.bak` 重建，把 2.99.2.0 写回 2.99.0.1。

修复后的 `LooksPatched` 仅作旧产物正向迁移判断，三个条件同时成立：

1. `ModifyCard` 的 CardMinecraft 赋值只有一个站点且所有 Visibility 常量均为 0；
2. `LoaderInit` 不再含“关闭下载”/“不再提供 MC 下载功能”占位，且真实 loader 字段存在；
3. `ModpackInstall` 有原生七路 switch，入口与三参方法均无 `get_HasDeveloperKey` 守卫。

已知新版原版由 `exact` 哈希优先判为 original，绝不读取旧备份当 base。`PrepareBackup`
先比较 `.bak` 哈希：与当前已验证原版不同才刷新为当前 exe 的原子副本。补丁产物与备份
的构建号或渠道不符时拒绝重建；`--allow-downgrade` 是唯一显式例外。

### 12.3 新形状与对应 IL 操作

| 步骤 | 2.99.2.0 IL / 行为 | 1.2.0 操作 |
|---|---|---|
| `DownloadLeftCtor` | 只有 `ldarg.0; call MyPageLeft::.ctor; ldarg.0; ldc.i4.0; stfld PageID; ldarg.0; call InitializeComponent; ret` | 无需操作；Probe `Already`，但不作为整文件已补丁证据 |
| `ModifyCard` | `PageDownloadModify::LoadInstanceFinished` 的 `get_CardMinecraft` 后是 key 条件，两臂分别 `ldc.i4.0`/`ldc.i4.2`，`ldc.i4.2` 是 `brfalse.s` 的目标 | **原地**改目标指令 OpCode 为 `ldc.i4.0`、Operand=null。不能替换对象，否则分支悬空（实测 `dangling branch`）；两臂都压 0，最终 Visible |
| `ExtraUiEntries` | 更新提示已是 `"Minecraft 更新提示","确定","下载"`；Mod 禁用按钮已是 `UiHiddenPageDownload && !HiddenForceShow || FrmSelectRight.ShowHidden` 条件；启动空状态已是 settings 条件；`McFolderListUI` 原生无条件插入“导入整合包”；仅资源详情 else 臂仍把安装按钮换成 `Save_Click` 占位 | 只补资源详情。定位 `ldarg.1; callvirt get_Children; ldloc; ldarg.0; ldftn Save_Click; newobj rowCtor; ldnull; ldloc bool; callvirt ToListItem; callvirt Add; pop`，重写为：`TargetResourceType==2` 时 `new MyListItem/ClickEventHandler(null, Install_Click)` + `new MyIconButton/ClickEventHandler(obj, Save_Click)`，否则 `rowCtor(null,Save_Click)`+null；委托 ctor 仍从 `ResourceVersion.ToListItem` 的参数 0/1 签名解析，不能共用同名但不同类型。插入后调用 `CilBody.SimplifyBranches(); OptimizeBranches()`：2.99.2.0 的方法变长，原有短分支在新代码写入时超出 ±127 字节，dnlib 抛 `Target instruction is too far away for a short branch`；`--dry-run` 不触发 dnlib 写盘，曾漏报此问题 |
| `ModpackInstall` | 三参已含 `ldloc.s 4; switch(10 targets)`，7 个 `InstallPack*` 全在；无参入口也保留 `Dialogs.SelectFile(...).FirstOrDefault()`。守卫：三参 `call get_HasDeveloperKey; brtrue; ldstr; newobj Exception; throw`，无参 `call get_HasDeveloperKey; brtrue; Hint; ret` | 两处 call 指令**原地**改 `ldc.i4.1`（原尺寸更短、分支目标对象不变），`brtrue` 消耗 true 后走真实路径；保留原生 switch/EH。旧 2.99.0.x 的 `PatchModpackSwitch/PatchModpackEntry` 只作遗留分支，新构建不调用 |
| `LoaderInit` | 见 §12.2 | 探针先找占位/错误字符串；真正重建与旧版同：`ControlInit`，`PageLoaderInit` 直接传 `ModDownload::DlClientListLoader` 与回调 `_Lambda$__R3-5`（或等价的 R3-4），不再构造假 `LoaderTask`。字段从三个同类型 loader 中按名字 `DlClientListLoader` 精确取 |
| `CurseForgeMirror` | 唯一 `ModNet.SendRequest(string,HttpMethod,object,Dictionary<string,string>,bool,int,Encoding,Nullable<int>)` 共 8 参；`api.curseforge.com` 仍由 `DlModRequest` 使用，但搜索路径可直达 SendRequest | 按方法名+首参 string 唯一重载定位（兼容旧 7 参），入口 prologue 仍 `ldarg.0; ldstr api.curseforge.com; ldstr mirror; callvirt String::Replace; starg param0`。运行时外层 `NetRequestByClient` 日志打印改写前 URL，实际 SendRequest 的参数已被替换；检查产物 IL prologue 可确认 |
| `ForceFullPackage` | 新 `ModSecret.DownloadLatestPCL(BuildTypes,LoaderBase)`：遍历 `PatchUrls` 的 JToken；迭代体中 `ldloc.s current; stloc.s current; ldloc.s baselineVersion; brtrue.s loopBody; leave.s fullBlock`；失败/无 baseline 跳到 `Update.zip` 完整包并读 `DownloadUrls` | 把 `PatchUrls` 与 `leave` 目标之间的基线 `ldloc` 原地改成 `ldnull`。`brtrue` 消耗 null 走原 `leave.s fullBlock`；不新增分支目标，不触发最大栈重算失败，不改变 EH。旧 `UpdateMark/StartsWithF` 定位保留服务 2.99.0.x。新版本身就自带 404 后回退完整包，本补丁省掉必然失败的增量尝试，保证走完整包 |
| `DisableSelfUpdate` | `UpdateStart(bool Silent)` 私有静态 | `--no-update` 时把方法体替换为单条 `ret` 的 stub；补丁后重新加载校验 |

### 12.4 发布与实机结果

- 1.2.0 构建产物：`PclPatcher.exe` 38,290,196 字节 SHA-256 `8afe61639f1722232e9b2ce3b646d3f7352d02ef66e1cb4bec675ea39c07a326`；
  GUI 40,151,040 字节 SHA-256 `765b683b5465636fb310de304e08050387c625ed0cdd8614f84e6f8bd06faac5`。
  本机 SDK 只有 11.0.101，`global.json` 改用 `rollForward: latestMajor` 后 `build.ps1`
  可直接成功；net48 GUI 清单仍为 `requireAdministrator`。
- 正式版真实安装从 421 原版 + 过期 0.1 备份原地补丁，输出
  `699eb4cfcb250c2eadfd3d26b717e59bce0c6f46a33ca12c1ad228572eb11baf`，备份刷新为
  `8799c6f7…`。真实启动日志 `程序版本：正式版 2.99.2.0 (421)`，打开下载页显示完整入口并正常关闭。
- 快照版真实安装升级到官方 422 原版 `e06bbaf5…` 后补丁，输出
  `34e16c783522dd7b9a6c9420aac37c22eee04b8dbb3a8c2812bee2fc38849d5b`，备份刷新为
  `e06bbaf5…`。哈希相同的隔离副本实机日志 `程序版本：快照版 2.99.2.0 (422)`；
  下载→整合包实际列出 Modrinth/CurseForge 各 40 条；打开详情并展开版本 `26.4.1` 正常
  显示两条可安装项（验证双委托修复）；联机页显示两个入口与改写后的停服提示；无节点点
  创建房间出现“联机出错：未填写自定义节点”且进程存活。未出现本工具引入的 JIT/类型异常。
- 测试副本与完整记录不入库：`.test/` 被 `.gitignore` 排除；不随仓库分发任何 PCL 原版或
  补丁后二进制。`HasDeveloperKey` 运行时门禁意味着未来构建即使 7 个锚点同名也不保证
  可直接补丁，必须重新验证并把确切哈希加入 `Profiles.cs`。

### 12.5 1.2.1：补齐 2.99.1.x 与 Atom 回退修复

#### 12.5.1 遗漏的中间正式版

对上游正式发布线和归档做全量核对后，补入三个 `exact` profile（见 §4.8 的完整来源表）：

| 版本 | 原始归档提交 | 原始 SHA-256 | 备注 |
|---|---|---|---|
| 2.99.1.0 / 417 | `6204741` | `c10adb284fdcb2ae160ddad00af799132763ac7d7f2990138399526d09bd8ccc` | tag `2.99.1.0` 首次归档；七锚点与 2.99.2.0 相同 |
| 2.99.1.0 / 417 | `d58a17e` | `8b88692d38a6908d23ff255e3dd8cd18b43bd9a2a7ae4e58323a3ca756650b29` | 约 52 分钟后再次归档的 EXE；同版本、同指纹、不同字节，也收录 |
| 2.99.1.1 / 419 | `827f9a3` | `dc4590213f4f63d9a02b7de64b1919b66c04bf4a402398fb5e005f3897c1cc5c` | tag `2.99.1.1`；`ModpackInstall=8ae1e4525cced9ed`、`McFolderListUI=f49d328555b68b0d`、`RefreshButtonsUI=dc7f93d4f6399415` |

补丁逻辑不用为新版本增加分支：1.2.0 的形状适配同时覆盖这些 IL。三份原版都用最终
1.2.1 实际写盘、重载 Verify 与 `--probe` 验证；默认产物分别为
`f79a9c5e…b7aff6576`、`7283eb8c…305706595`、`622c0591…bf106dc`。`--no-update`
副本在隔离目录实机启动：两份 1.0 显示 `正式版 2.99.1.0 (417)`、下载页与联机提示正常；
1.1 显示 `正式版 2.99.1.1 (419)`、下载页与原版列表 26.4.1 正常。1.0 自身对当前官方
notice.cfg 的 `ServerSub IndexOutOfRangeException` 在该历史版本原版逻辑中已存在，未被
本工具修改（规范化 IL 相同），不影响所验证的页面功能。

快照渠道 418/420 仅有版本源码中的编译常量，没有公开可取得并核对哈希的官方二进制。
公共 Actions 的 Debug artifact 不是服务器下发的 `Snapshot.zip`（大小、SHA-256、指纹
均不同），未收录。当前 9 个内置 profile：2.99.0.0 两份、2.99.0.1 两份、2.99.1.0
两份官方归档、2.99.1.1、2.99.2.0 两份。

#### 12.5.2 `UpdateChecker.FetchAtom` 修复

真实环境匿名 REST API 返回 403，检查更新走 `releases.atom`。GitHub Atom 条目形如：

```xml
<entry>
  <id>tag:github.com,2008:Repository/1437923996/v1.2.0</id>
  <link rel="alternate" type="text/html" href="https://github.com/Xtopia5616/PCL-Patcher/releases/tag/v1.2.0"/>
  <title>PCL Patcher 1.2.0</title>
  <updated>2026-12-25T02:16:11Z</updated>
</entry>
```

1.2.0 的 `FetchAtom` 把 `title` 填进 `GitHubRelease.TagName`。`CompareVersions("1.2.0",
 "PCL Patcher 1.2.0")` 把后者拆成 `["PCL Patcher 1","2","0"]` 并按字符串比较，结果永远
是当前版本更小，连最新版也报 `NewerVersion`。1.2.1 新增 `ParseAtom(XDocument)`：

- 从 alternate link 的 `/releases/tag/` 后取 tag（URL 解码，允许 tag 内斜杠）；
- 其次从 entry id 的 `tag:github.com,2008:Repository/<repoId>/` 后取 tag；
- `title` 仅作 `Name`，`updated` 作 `PublishedAt`；解析不到 tag 返回空让检查失败而不是
  拿标题冒充版本。

修复后的真实请求（.NET Framework 4.8，API 403 → Atom）：`Check("1.1.2")` →
`NewerVersion/latest=1.2.0/releaseName=PCL Patcher 1.2.0`；`Check("1.2.0")` 与
`Check("1.2.1")`（发布前线上最新仍为 1.2.0）→ `UpToDate/latest=1.2.0`。发布 1.2.1
后的最终实测另记于发布验证回复。范围仍是“检查更新 + 提示/打开发布页”，不是静默自替换。

#### 12.5.3 最终 1.2.1 产物

- `PclPatcher.exe`：38,290,497 字节，SHA-256
  `0c8e0b49324ff94478c9bafce0d722e93fd7ef133b81d0da4ee61bf3a3fb6c88`。
- `PclPatcher.Gui.Net48.exe`：40,153,088 字节，SHA-256
  `c6f6020e3f2a44f2e8311f3de3f87cda2dd7ea4bdc4bedf6812752e1824ce63a`。
- 两者 FileVersion `1.2.1.0`；`pwsh .\build.ps1` 0 警告 0 错误；GUI 保留
  `requireAdministrator`。1.2.0 的 2.99.2.0 补丁产物与两台真实 PCL 安装的哈希均未改变。

### 12.6 1.3.0：校验下载、自替换与重启

#### 12.6.1 范围与流程

1.3.0 顺手修复了 Atom 回退只用标签生成结果、却可能丢掉 API 合并结果中 `TagName` 的边界，
使 `UpdateCheckResult.TagName` 在两种来源下都可供安装器使用；PCL 补丁逻辑、内置 9 个
profile、两个真实 PCL 安装均未改动。功能边界仍是**用户确认后的前台自动更新**，不是后台
静默服务：只有「检查更新」返回 `NewerVersion` 后询问，点「立即更新」才联网下载，点「稍后」
仅改状态文案。版本未知或检查失败不会进入安装流程；当前版本不早于线上时也不会。

`SelfUpdater`（`src\PclPatcher.Gui.Net48\Common\SelfUpdater.cs`）与 GUI 的集成如下：

- `PrepareUpdate(result, progress)` 只接受 `NewerVersion`，先验证 tag 和 `LatestVersion`
  一致、`CompareVersions(current, latest) < 0`。下载基址只取编译期常量；tag 只用于常量下
  经过 URL 编码的路径段。校验资产必须先于 exe 获取，且必须恰有一行合法 64 位哈希。
- 下载使用 net48 的 `HttpWebRequest`，不新增运行时依赖。重定向手动逐跳处理，最多 6 跳；
  除测试回环传输外只允许 HTTPS，从 HTTPS 跳到明文 HTTP 会被拒绝。包体以 GUID 临时名
  写入 LocalAppData，单包最多 128 MiB，空包、短读或超限均失败。流式 SHA-256 必须与发布
  sidecar 一致，随后核对 PE 文件版本；成功后才是暂存 exe，失败时删除本次 `.part` 和空目录。
- 暂存 exe 由父 GUI 以 `UseShellExecute=false`、`--apply-update <parentPid> <目标> <哈希> <原参数>`
  启动，路径和原参数是无空格 Base64URL。辅助模式在 `App.OnStartup` 最前面拦截，不创建
  窗口、不加载 PCL，也不调用正常启动的清理。它先复核自身 SHA-256，再用进程等待确认旧 GUI
  退出（最多 30 秒）。替换前把自身复制到目标目录并校验副本，再用 `File.Replace` 保留
  `.update-old`；非 NTFS 才退回两次同卷移动并在第二步失败时恢复。替换后再次核对目标哈希，
  以原参数启动新版；若新版约 350 ms 内立即退出则判定启动失败。
- 失败路径只在本轮确实可能创建了备份时回滚，避免误恢复旧尝试留下的陈旧文件；旧 GUI 已
  退出而新进程未能启动时，会重新打开回滚后的旧版。辅助进程错误另有原生错误对话框并写日志。
  成功路径 best-effort 删除备份，正常启动的新 GUI 后台重试清理 `updates` 暂存和目标旁的
  `.update-old` / `.update-*.tmp`。关闭主窗口时若仍在下载会先确认，若已交接给辅助进程则
  不再弹“补丁正在运行”，让替换正常继续。
- 测试注入是编译期隔离的：只有显式 `-p:PclPatcherUpdateTestHooks=true` 才定义
  `PCLPATCHER_UPDATE_TEST_HOOKS` 并允许 `PCLPATCHER_UPDATE_TEST_BASE` 指向回环 HTTP 假
  GitHub Release；正式 `build.ps1` 不传该属性，最终 GUI 二进制不含测试开关名称，环境变量无效。

#### 12.6.2 本地端到端实测

使用最终源码另编两份**普通权限、带测试开关**的单文件 GUI：旧版 `FileVersion=1.2.9.0`
（SHA-256 `edff6b87bed55da874d8ed287c43554069e0615a028af0039cfb002e6e796cac`）与新版
`1.3.0.0`（`41b4ff150cfac69a30dacde7d888839ac36fa0eee886631f678c0b13d310c130`）。
本机 Python 回环服务器提供假 `releases/latest` JSON、v1.3.0 GUI 资产与 sidecar；由真实
WPF GUI 的 UIA 自动化点击「关于」→「检查更新」→「立即更新」，不是直接调用安装函数：

- 旧进程退出前界面显示 `v1.2.9`，确认框写明「线上 v1.3.0 / 当前 v1.2.9 / 立即更新 / 稍后」。
- 观察到的进程顺序：旧 GUI（安装目录）→ 辅助进程（`%LOCALAPPDATA%\PclPatcher\updates\v1.3.0\`）
  →旧 PID 退出→安装目录启动新 PID。`update.log` 依次记录 prepare、helper started、apply start、
  apply success，目标最终哈希等于测试新版 `41b4ff15…d310c130`；重启后的 GUI 关于页实际
  显示 `v1.3.0`。暂存目录、`.update-old`、`.update-*.tmp` 均被清理。
- 负例 A：包体仍在但 sidecar 改为全零错误哈希。下载完成后被拒绝，界面报告
  「更新包 SHA-256 与发布校验值不一致（期望 000…，实际 41b4…）」。旧 PID 仍运行、目标
  哈希仍为 `edff6b87…`，无暂存文件残留；关闭错误框后按钮恢复可用。
- 负例 B：移除 sidecar（服务器返回 HTTP 404）。界面报告「获取更新校验值失败：GitHub 返回
  HTTP 404」，旧进程、旧哈希不变，无部分文件，错误框可关闭且可继续检查。
- 负例 A/B 均验证更新失败不会退出当前 GUI、不会留下伪装成新版的文件，也不会吞掉错误。
这些测试只在 `.test/` 的隔离副本与本机 `%LOCALAPPDATA%\PclPatcher` 中进行，不发布临时提权
豁免或回环测试二进制。

发布 v1.3.0 后在 .NET Framework 4.8（Windows PowerShell 5.1 宿主）对安装到
`D:\SingleFiles\PclPatcher.Gui.Net48.exe` 的正式文件做真实 GitHub 验证：内置
`CurrentVersion=1.3.0`；`Check("1.1.2")`、`Check("1.2.0")`、`Check("1.2.1")` 均为
`NewerVersion, latest=1.3.0, TagName=v1.3.0, releaseName=PCL Patcher 1.3.0`；
`Check("1.3.0")` 为 `UpToDate, latest=1.3.0`。未设置测试环境变量，直接调用正式二进制的
`PrepareUpdate(Check("1.2.1"))`：约 4 秒内从真实 GitHub Release 获取 sidecar、下载并
通过校验，得到 `tag=v1.3.0, version=1.3.0, size=40,169,984`，
`sha256=0c8fe09e…f4e7078`，暂存文件实际哈希相同，`update.log` 记录 prepare start/prepared。
检查后已清理暂存；这一步证明正式发布包能对真实 GitHub 完成下载校验，实际替换/重启的
完整进程链路则由前述隔离 1.2.9→1.3.0 测试二进制证明。

#### 12.6.3 最终 1.3.0 产物与发布资产

- `PclPatcher.exe`：38,290,489 字节，SHA-256
  `6d5400c788c8888638dad3ddb9bc11f844cf92ef8e75d638580df27c82437da5`。
- `PclPatcher.Gui.Net48.exe`：40,169,984 字节，SHA-256
  `0c8fe09e4d7eb134ec28f55baf1d681145785eb7d043223acc2ec7d91f4e7078`。
- 两者 `FileVersion=1.3.0.0`，`pwsh .\build.ps1` 0 警告 0 错误；GUI 保留
  `requireAdministrator`，正式二进制的 ASCII 内容不含 `PCLPATCHER_UPDATE_TEST_BASE`。
- `scripts\publish_release.ps1` 在构建后为两个 exe 各写 `<name>.sha256` 并写
  `SHA256SUMS.txt`（小写十六进制、两空格分隔文件名），复核 sidecar 匹配后才随两个 exe
  一并上传；`-SkipBuild` 也要求产物 FileVersion 与 tag 一致。发布 workflow 不再只有 exe。
- 1.2.1 及更早客户端本身没有自替换代码，需手动安装一次 1.3.0；之后 1.3.0 才能发现并安装
  后续发布。不能把本地 1.2.9→1.3.0 仿真说成已对旧正式版远程完成升级。新版本发布时若缺少
  sidecar 或文件版本/哈希不符，安装器会拒绝而不是覆盖。
