<p align="center">
  <img src="assets/icon/pcl-patcher-icon-256.png" width="120" height="120" alt="PCL Patcher 图标">
</p>

# PCL Patcher

> 本项目仅用于个人学习、研究与技术验证，不得用于任何商业或违法用途；使用前请
> 确认你的行为以及本项目涉及的功能修改符合当地法律法规。
> 下载或体验后请于 24 小时内删除。

> **合规提示**
>
> 本项目**不提供、不支持、不授权**以下行为：游戏下载与代下载、账号交易与共享、私服或
> 运营服务、绕过实名制/防沉迷/版号审批/区域限制/付费、商业倒卖，以及冒充官方或
> 暗示与 PCL 作者存在关联。补丁后的 PCL 属于修改版，**分发行为受到许可证限制**。完整说明见下方
> [「合规与法律风险」](#合规与法律风险)与 [DISCLAIMER.md](DISCLAIMER.md)。

> **侵权联系删除**
>
> 如你认为本仓库中的代码、文档、图标或发布物侵犯了你的合法权益，请通过
> [Issues](https://github.com/Xtopia5616/PCL-Patcher/issues) 联系，核实后会在合理时间内删除或调整相关内容。

Plain Craft Launcher (PCL) 的第三方 IL 补丁工具：恢复被移除的下载入口、修掉资源列表的加载、替换修复联机功能。

许可证：[MIT](LICENSE)（原创部分；PCL 派生文件除外，遵守其原有许可证） · 免责声明：[DISCLAIMER.md](DISCLAIMER.md) ·
第三方说明：[NOTICE.md](NOTICE.md)

## 项目定位与范围声明

**功能：解锁 PCL 的下载入口以及联机入口。**

- **下载**：恢复“原版游戏”、整合包导入、资源详情安装等被移除的下载入口。
- **联机**：仅在选择“同时解锁联机”时处理，恢复联机页签与设置项；补丁不内置任何节点。
- **不涉及赞助内容**：本项目**不会**解锁、破解、绕过或伪造任何赞助（捐赠 / 爱发电）
  相关内容与权益，不提供赞助者身份、赞助码、赞助专属功能或付费能力。PCL 的赞助与
  作者权益请通过官方渠道支持：<https://meloong.com/afd/a/LTCat>。
- 本项目与 PCL 作者龙腾猫跃、成都瓜皮龙科技有限公司、网易、Microsoft、Mojang
  **没有**隶属、合作、赞助或授权关系。

> 只需要下载功能时，请取消勾选“同时解锁联机”；这样补丁不会写入联机相关逻辑。

<p align="center">
  <img src="assets/screenshot/gui.png" width="820" alt="PCL Patcher 主界面：选择 PCL 主程序、校验版本指纹、执行补丁步骤">
</p>
<p align="center">
  <sub>主界面：选择 PCL 主程序 → 校验版本与指纹 → 逐步应用补丁 → 随时还原 <code>.bak</code> 备份</sub>
</p>

## 合规与法律风险

**使用本项目
前，请确认你的行为以及本项目涉及的功能修改符合当地法律法规；如不确定，请不要使用。**

### 1. 游戏出版、进口与运营

- 在中国大陆，网络游戏的出版、进口与运营通常需要取得网络出版服务许可、游戏版号/
  审批，并遵守内容审核、实名制与未成年人保护等要求，主要见于《网络出版服务管理
  规定》《互联网文化管理暂行规定》及国家新闻出版署的配套规定。
- Minecraft 在中国大陆由**网易**独家运营（《我的世界》中国版，<https://mc.163.com/>）；
  国际版并未在中国大陆取得同等的官方运营与发行安排。
- 本项目不提供、也不应被用于向公众提供游戏下载、代下载、账号共享、区域绕过、私服
  搭建或运营服务；把恢复后的入口用于上述目的，可能涉及游戏进口、出版、运营资质与
  独家授权等合规问题。

### 2. 技术措施与著作权

- PCL 作者关闭部分下载入口，是应合规要求做出的功能调整。本项目只在本机副本上验证
  IL 重建这一技术问题，不提供规避方法、工具或抗辩。
- 修改后的 PCL 不再是原作者发布的版本，其复制、传播与使用受 PCL 许可及著作权法约束。

### 3. 实名制、防沉迷与未成年人保护

- 本项目不提供账号、登录、支付能力，也不提供绕过实名认证、防沉迷或未成年人保护的
  任何功能；不得被用于此类目的。
- 未成年人使用游戏服务应遵守《未成年人保护法》及国家新闻出版署关于防沉迷的规定，
  监护人应尽到监护责任。

### 4. 网络安全、数据与个人信息

- 本项目不收集遥测，不主动上传文件；「关于」页的「检查更新」只会 GET GitHub 上的
  公开发布信息（版本号与发布页地址），不带任何本机标识。只有你在确认框中点「立即更新」
  才会从本项目的 GitHub Release 下载新版 GUI 及其公开的 SHA-256 校验文件，不会在后台
  静默安装。但补丁后的 PCL 仍会按其自身逻辑联网，相关数据处理以其隐私政策为准。
- 不得利用本项目侵入、干扰、破坏计算机信息系统，或非法获取、出售、提供个人信息，
  否则可能违反《网络安全法》《数据安全法》《个人信息保护法》等规定。

### 5. 平台、账号与安全风险

- 修改客户端的行为可能触发安全软件报毒。
- 请只从官方渠道获取 PCL 与 Minecraft，不要使用来源不明的二次分发版本。

### 6. PCL 与 Minecraft 的许可

- 本项目对 PCL 的使用按[《存储库合理使用指南》](https://github.com/Meloong-Git/PCL/blob/main/LICENCE)
  处理：标注第三方、保留署名与赞助链接、公开源代码、保持蓝色主色。
- 本项目**不授予**任何 PCL、Minecraft 或第三方软件的权利；`PclTheme.xaml` 等 PCL
  派生内容不适用 MIT，详见 [NOTICE.md](NOTICE.md)。
- Minecraft 的下载、安装与游玩受 [Minecraft EULA](https://www.minecraft.net/eula) 约束；
  请购买支持正版：<https://www.minecraft.net/>。

### 7. 责任自担

在适用法律允许的最大范围内，本项目按“现状”提供，不附带任何担保；因使用本项目产生
的数据丢失、文件损坏、账号处罚、第三方索赔及法律与合规责任，由使用者自行承担。
完整条款见 [LICENSE](LICENSE) 与 [DISCLAIMER.md](DISCLAIMER.md)。

## 使用边界

> 本工具只在本机合法持有的 PCL 副本上做技术验证：默认原地替换并自动生成 `.bak`，
> 可随时还原；不修改 PCL 官方发布，也不分发修改版。补丁后的 PCL 属于 PCL 的
> 修改版，请勿再分发。

## 下载

预编译产物见 [Releases](https://github.com/Xtopia5616/PCL-Patcher/releases)：

| 文件 | 说明 |
|---|---|
| `PclPatcher.Gui.Net48.exe` | 单文件 GUI（.NET Framework 4.8），内嵌补丁器，双击即用 |
| `PclPatcher.exe` | 自包含命令行补丁器（win-x64 single-file），无需预装 .NET |
| `*.exe.sha256`、`SHA256SUMS.txt` | 发布产物的 SHA-256 校验值；GUI 自动更新强制校验 GUI 同名 sidecar |

GUI 运行需要本机已安装 PCL。仓库源码本身不包含 PCL 本体，构建说明见下文。
1.2.1 及更早版本不会自替换，请手动安装一次 1.3.0；此后在 GUI 中点「检查更新」，
确认「立即更新」即可下载、校验、替换并在完成后自动重启。

## 目录结构

```text
patcher-lab/
├─ src/
│  ├─ PclPatcher/                   命令行补丁器（net10.0）
│  │  ├─ Program.cs                 入口、参数解析、主流程
│  │  ├─ Profiles.cs                已知版本、SHA-256、渠道与方法指纹
│  │  ├─ BuildIdentity.cs           渠道识别、结构指纹匹配、--identify / --adopt
│  │  ├─ Probes.cs                  PatchPlan 能力探测（不改模块）
│  │  ├─ Patches.Download.cs        下载页与 UI 入口补丁
│  │  ├─ Patches.Modpack.cs         整合包安装、加载器、自更新
│  │  ├─ Patches.CurseForge.cs      CurseForge API 镜像
│  │  ├─ Patches.Link.cs            联机入口、开关与节点检查
│  │  ├─ Patches.LinkNotice.cs      联机页示例文本替换
│  │  ├─ FileOperations.cs          备份、还原、原子替换、结束 PCL
│  │  └─ IlHelpers.cs               IL 校验、指纹与通用工具
│  └─ PclPatcher.Gui.Net48/         单文件 GUI（net48 WPF）
│     ├─ App.xaml(.cs)              启动、PCL 程序集 / 字体 / 主题加载
│     ├─ MainWindow.cs              窗口字段与构造函数
│     ├─ Views/                     补丁页、日志页、关于页等分页代码
│     ├─ Controls/                  PCL 风格控件封装、日志面板、自绘对话框、PCL 查找窗口
│     ├─ Common/                    版本目录（`--profiles`）、更新检查与自更新、PCL 定位、快捷方式解析、本地设置
│     └─ Properties/AssemblyInfo.cs
├─ assets/icon/                     图标源文件、生成脚本
├─ assets/screenshot/               界面 / 流程截图与截取脚本
├─ build.ps1                        一键构建
├─ PclPatcher.sln                   解决方案（两个项目）
├─ Directory.Build.props            项目公共元数据
├─ Directory.Packages.props         中央包版本
├─ PCL-PATCHER.md                   补丁原理、IL 细节与实测记录
├─ LICENSE / DISCLAIMER.md / NOTICE.md / THIRD-PARTY-NOTICES.md
└─ dist/                            构建产物（已 gitignore）
```

GUI 的 `Assets` 不单独存图：图标统一来自 `assets/icon/`，通过链接资源打包。

## 环境要求

| 用途 | 要求 |
|---|---|
| 构建 | Windows 10/11 x64、.NET SDK 10.0.400+（`global.json` 首选 10.0.403，`rollForward: latestMajor` 允许用更高的已安装 SDK 构建） |
| GUI 编译 | 本机安装 PCL，默认 `D:\Minecraft\Plain Craft Launcher 2.exe` |
| GUI 运行 | .NET Framework 4.8（Windows 10/11 自带） |
| 补丁目标 | PCL 2.99.0.0+（正式版与快照版，见 `Profiles.cs` 与 [VERSIONS.md](VERSIONS.md)） |

PCL 只在编译期提供 `Plain Craft Launcher 2` 程序集引用，以及运行期加载控件 /
字体；**不会**被打进发布包。

## 构建

```powershell
pwsh .\build.ps1

# PCL 不在默认路径时
pwsh .\build.ps1 -PclLauncherPath "D:\Games\Plain Craft Launcher 2.exe"
```

产物：

| 文件 | 说明 |
|---|---|
| `dist/PclPatcher.exe` | 约 36 MB，自包含单文件，完整补丁工具 |
| `dist/PclPatcher.Gui.Net48.exe` | 约 38 MB，单文件 GUI，内嵌 patcher 与主题 |

GUI 编译时需要 `dist/PclPatcher.exe` 作为内嵌 payload。`build.ps1` 会先发布
patcher；直接 `dotnet build` GUI 项目时，csproj 也会自动补一次 publish。

也可以单独构建：

```powershell
dotnet build .\src\PclPatcher\PclPatcher.csproj -c Release
dotnet build .\src\PclPatcher.Gui.Net48\PclPatcher.Gui.Net48.csproj -c Release
```

## 使用

GUI：

0. 首次启动会先弹出「免责声明与使用风险提示」：勾选“我已阅读并理解上述风险”，再点
   “我已知情”才能进入主界面；点“不同意，退出”或关闭窗口会直接退出。确认状态按条款
   版本记录，条款更新后会再次提示；之后可在“关于”页重新查看；
1. 确认 PCL 主程序。不确定就点“自动检测”，它按代价从低到高检查：上次使用的路径 →
   桌面 / 开始菜单快捷方式 → 注册表（App Paths、卸载项、最近运行记录）→
   常见目录浅层扫描（固定盘根、Program Files、桌面 / 下载 / 文档）；
2. 如果都没找到，查找窗口会保持打开并持续观察进程：此时启动一次 PCL，就会直接从
   运行中的进程反查它的 exe 路径，无需全盘扫描；
3. 输出文件默认就是源文件（原地补丁）；
4. 右侧“补丁流程”会在选中文件后自动逐项探测（**待应用 / 已应用 / 未匹配**），
   不用先点“开始补丁”就能看到每一项的情况；切换补丁选项时会重新探测；
5. 在“补丁选项”里选择解锁范围：“同时解锁联机”**默认勾选**（下载 + 联机）；
   取消勾选则**只解锁下载**。“禁用更新”**默认不勾选**：默认步骤 `ForceFullPackage` 会把
   PCL 自更新改走完整包，不会再因为补丁包的 MD5 不匹配而 404；代价是更新完成后补丁被
   官方版覆盖（想彻底不更新再勾选它）。随后点“开始补丁”，
   先结束正在运行的 PCL，再自动备份为 `.bak` 并原子替换；
6. 如果源文件已经是补丁状态（例如刚改过补丁选项），再点“开始补丁”会**先还原
   `.bak` 里的原版，再按当前选项重新补丁**，旧补丁不会残留；备份原样保留。
   升级过 PCL 时要注意：`.bak` 可能还是上一代的原版，这时第一次补丁会把它刷新成
   当前版本；若源文件已补丁而 `.bak` 版本更旧，会提示先放回对应版本而不是悄悄降级；
7. 随时用“还原备份”恢复原版；
8. 「关于」页显示本工具的版本号与 GitHub 仓库地址：点「检查更新」会读取 GitHub 上的
   最新 Release 并和本机版本比较——已是最新、发现新版本（可直接打开发布页）、或检查
   失败（写明原因，仍可手动打开）。整页不主动联网，只有点这个按钮才会发一次 GET。

用过的路径会记在 `%LOCALAPPDATA%\PclPatcher\settings.json`（最多 5 条），下次启动
优先复查，通常不需要再点“自动检测”。同一文件也记录已确认的免责声明版本与确认时间；
删除它会让首次使用提示重新出现。

GUI 默认以管理员权限启动（`app.manifest` 的 `requireAdministrator`）：双击时 Windows
会弹一次 UAC，之后补丁 / 还原都不再单独申请权限，也不会因为提权重启而丢掉当前选择。
代价有两点：提权窗口收不到从资源管理器拖入的文件（UIPI 隔离），拖拽请改用“浏览…”；
「启动 PCL」经 `explorer.exe` 代启，PCL 及其拉起的 Java 仍是普通权限。自动化或截图
场景不想被 UAC 挡住时，用 `dotnet build -p:PclPatcherNoElevation=true` 构建普通权限版本。

命令行：

```powershell
# 原地补丁，生成 PCL.exe.bak
.\dist\PclPatcher.exe "D:\Minecraft\Plain Craft Launcher 2.exe"

# 另存为副本，源文件不变
.\dist\PclPatcher.exe "D:\Minecraft\Plain Craft Launcher 2.exe" ".\PCL-patched.exe"

# 只解锁下载，跳过联机相关补丁
.\dist\PclPatcher.exe "D:\Minecraft\Plain Craft Launcher 2.exe" --download-only

# 已补丁的文件改选项再补：自动先还原 .bak 原版，再按当前参数重新应用
.\dist\PclPatcher.exe "D:\Minecraft\Plain Craft Launcher 2.exe" --no-update

# 只探测，不写文件
.\dist\PclPatcher.exe "D:\Minecraft\Plain Craft Launcher 2.exe" --dry-run

# 还原
.\dist\PclPatcher.exe "D:\Minecraft\Plain Craft Launcher 2.exe" --restore
```

| 参数 | 作用 |
|---|---|
| `--dry-run` | 应用并校验，但不写文件 |
| `--restore` | 从 `<源文件>.bak` 还原 |
| `--force` | 仅跳过未知哈希 / 指纹校验（不含降级许可） |
| `--allow-downgrade` | 已补丁源文件 + 更旧 `.bak` 时，显式接受降级重打 |
| `--allow-partial` | 缺失 required 步骤时继续（仅用于新版本探测） |
| `--download-only` | 只解锁下载，跳过七个联机补丁步骤 |
| `--no-update` | 把 `ModSecret.UpdateStart` 改成 `ret`，禁用自更新 |
| `--no-stop` | 不自动结束正在运行的 PCL |
| `--fingerprints` | 打印关键方法指纹 |
| `--identify` | 机器可读的构建身份（`exact` / `structural` / `unknown`，附 `closest` 最接近构建，GUI 使用） |
| `--probe` | 机器可读的逐步骤状态 + 构建身份（`ready` / `already` / `missing` / `error`，GUI 选中文件时读取，不写文件） |
| `--adopt` | 打印新构建的渠道、哈希、指纹、Probe 矩阵与可粘贴的 profile 条目 |
| `--adopt --save` | 同上，并写入 `%LOCALAPPDATA%\PclPatcher\profiles.tsv`（可用 `PCLPATCHER_PROFILES` 改路径） |
| `--profiles` | 输出机器可读的受支持版本列表（GUI 使用，无需源文件） |

## 补丁步骤

| 步骤 | 作用 |
|---|---|
| `DownloadLeftCtor` | 恢复“原版游戏”入口与默认子页 |
| `ModifyCard` | 恢复版本修改页的 MC 卡片 |
| `ExtraUiEntries` | 恢复更新提示“下载”、Mod 禁用页、启动页空状态、资源详情安装、导入整合包 |
| `ModpackInstall` | 重建七路 `switch` 与无参入口的文件选择 |
| `LoaderInit` | 重建真实的 `DlClientListLoader` |
| `CurseForgeMirror` | CurseForge API 改走内置 MCIMirror 反代，避免官方源连不上时搜索为空 |
| `RestoreLinkEntry` | 恢复标题栏“联机”页签与设置项（仅联机范围） |
| `LinkIgnoreDisable` | 忽略官方配置里的 `DisableReason2` / `MinVersionCode`（仅联机范围） |
| `LinkRequireCustomPeer` | 未填自定义节点时提示并中止（仅联机范围，不内置默认节点） |
| `LinkPrecheckCustomPeer` | 建房/加入前先检查节点（仅联机范围） |
| `LinkNoticeText` | 把联机页的示例文本换成节点停服/自建说明（仅联机范围） |
| `LinkPeerHint` | 改写“设置 → 联机 → 自定义节点”的悬停说明（仅联机范围） |
| `LinkPeerButtons` | 隐藏“节点状态”按钮，把“贡献节点”按钮换成 EasyTier 官网链接（仅联机范围） |
| `ForceFullPackage` | 默认：更新改走 `DownloadUrls` 整包，绕开带本地 MD5 的增量补丁 URL |
| `DisableSelfUpdate` | 可选：`--no-update` 时 stub 掉自更新 |

`RestoreLinkEntry` 起七个联机步骤只在勾选“同时解锁联机”时执行；命令行加
`--download-only` 等价于取消勾选，只应用下载相关步骤。

选择联机范围时也**默认不带节点**：补丁只恢复入口和解除配置拦截，使用前必须在
**设置 → 联机 → 自定义节点** 里填写一个可用 EasyTier 节点（房主与加入方一致），
详见 [PCL-PATCHER.md](PCL-PATCHER.md) 的「5.1 联机（无默认节点）」。

每一步都有 `Probe`（不修改模块）、`Apply`、`Verify`；写盘前做全模块 IL 校验，
写盘后重新加载再校验。源文件已打过补丁时再次补丁，会先从 `.bak` 还原原版再按当前
选项从头应用（不叠加旧补丁），所以改了补丁选项后直接再补丁即可。

<p align="center">
  <img src="assets/screenshot/flow.png" width="420" alt="补丁流程面板：步骤依次 Probe / Apply / Verify">
</p>
<p align="center">
  <sub>补丁流程面板：选中文件后先逐项显示 待应用 / 已应用 / 未匹配；运行时序号再依次变成 进行中 / 完成 / 失败</sub>
</p>

## 已验证构建

下面九个哈希都已在实机上打过补丁并启动检查过，**不用再试**：源文件 SHA-256 一致就说明
这个构建可用（GUI「关于」页与 `PclPatcher --profiles` 也会标成已验证）。这只是确切构建的
结论，**不是对更新版本的兼容承诺**：2.99.2.0 相对 2.99.0.1 移动了 3/7 个锚点，并把常量
`RestrictMcDownload` 改成了运行时 `HasDeveloperKey` 检查，旧版 patcher 因此会误判与漏改。
中间还遗漏了 2026-12-05 发布的 `2.99.1.0` 与 `2.99.1.1`，1.2.1 已补齐；其中
`2.99.1.0` 当晚有两个都曾进入官方仓库的归档，版本号与指纹相同但字节不同，两个哈希都收录。

| 构建 | 大小（字节） | 源文件 SHA-256 | 补丁后 SHA-256 | 已验证内容 |
|---|---|---|---|---|
| `2.99.0.0` 正式版 | 5,980,160 | `6b6e1260cb5a1d6a303855f1c60cab3d0bc1aebba7e40a964180188b271e7386` | `d4fbe59e…5f0660a0` | 下载页、整合包导入、联机页 |
| `2.99.0.0` 快照版（构建 414） | 5,985,280 | `5b64d6d540c376390470cea3ab99d47661e8bca81be2ba647ea83e7d2e9428fa` | `6bb73c76…dafb3c3b9` | 下载页、联机页签、日志 0 次“法律法规” |
| `2.99.0.1` 正式版（构建 415） | 6,013,952 | `0db34e19d9eeb6d496d20fabe786ec16bbd36ba6b0ccdc8d29cb7e909c114397` | `96974c42…89a1ea84` | 与 `2.99.0.0` 相同的冒烟项 |
| `2.99.0.1` 快照版（构建 416） | 6,019,072 | `2749aa5de361ff35a857dd0ca6ba4b0c8aecaa68fedeac413f54ce3899dba453` | `b2ee11de…9dfa0c28`（`--no-update`） | 升级后直接补丁：下载页、联机页签、备份被刷新 |
| `2.99.1.0` 正式版（构建 417，首次归档，tag `2.99.1.0`） | 6,026,752 | `c10adb284fdcb2ae160ddad00af799132763ac7d7f2990138399526d09bd8ccc` | `f79a9c5e…b7aff6576` | 默认产物重载校验通过；`--no-update` 副本实机进下载页与联机页 |
| `2.99.1.0` 正式版（构建 417，`d58a17e` 再次归档） | 6,026,240 | `8b88692d38a6908d23ff255e3dd8cd18b43bd9a2a7ae4e58323a3ca756650b29` | `7283eb8c…305706595` | 默认产物重载校验通过；`--no-update` 副本实机启动正常 |
| `2.99.1.1` 正式版（构建 419） | 6,028,288 | `dc4590213f4f63d9a02b7de64b1919b66c04bf4a402398fb5e005f3897c1cc5c` | `622c0591…bf106dc` | 默认产物重载校验通过；`--no-update` 副本实机显示原版游戏/下载列表，日志 `正式版 2.99.1.1 (419)` |
| `2.99.2.0` 正式版（构建 421） | 6,042,624 | `8799c6f7dcfd09f02f3f9c74bcda03740210248798702094bca4c08bbfd8f985` | `699eb4cfcb250c2eadfd3d26b717e59bce0c6f46a33ca12c1ad228572eb11baf` | 下载页（原版游戏 + 社区资源列表）、联机页签与未填节点拦截、整合包详情展开；升级后的旧 `.bak` 刷新为新版原版 |
| `2.99.2.0` 快照版（构建 422） | 6,047,232 | `e06bbaf5a26d06105bfdafacac8cb9308bdf5725db5010e332d984cf5411add6` | `34e16c783522dd7b9a6c9420aac37c22eee04b8dbb3a8c2812bee2fc38849d5b` | 同上，另验证创建房间在未填写节点时弹提示并中止；合并包列表 40 条真实结果 |

> **1.1.1 修复**：资源详情页“另存为”图标按钮此前被绑定成列表项的
> `MyListItem/ClickEventHandler`，与 `MyIconButton.Click` 期望的类型不是同一个（虽然名字
> 一样），于是展开整合包版本卡片时必抛 `InvalidCastException`。四个已收录构建都受影响，
> 现在按 `ToListItem` 的签名分别构造两个委托，并在 `Probe`/`Verify` 里断言类型；旧产物
> 可用 `--force` 原地修复。详见 [VERSIONS.md](VERSIONS.md) §4.6。

> **1.2.0（2026-12-25）**：适配 `2.99.2.0` 正式版（421）与快照版（422 构建）。
> 旧版对“已打补丁”的判断在未修改的 `2.99.2.0` 上也为真，导致它在原版被 PCL 自更新后
> 误信旧 `.bak`、甚至把启动器重新打回 `2.99.0.1`。现在只有多个必选补丁形状**同时为正**
> 才认定为补丁产物；已知新版原版一律优先以源文件为基准，并刷新过期备份。实测与原因见
> [VERSIONS.md](VERSIONS.md) §4.7。

> **1.2.1（2026-12-25）**：补齐 `2.99.1.0`（两个官方归档）与 `2.99.1.1` 的确切哈希，
> 当前内置 9 个已验证构建。另修复发布后实测暴露的“检查更新”Atom 回退缺陷：GitHub
> API 限流 403 时旧代码把发布标题 `PCL Patcher 1.2.0` 当成版本号，导致连 1.2.0 也
> 误报有新版本；现在从 Atom 链接/id 读取真实标签 `v1.2.0`。见 [VERSIONS.md](VERSIONS.md) §4.8。

> **1.3.0（2026-12-25）**：把“检查更新”升级为需要用户确认的安全自动更新。发现新版后
> 询问是否立即更新；确认后下载新版单文件 GUI 与发布方 `.sha256`，校验哈希和文件版本，
> 再由暂存副本作为辅助进程等待旧 GUI 退出，原子替换主程序、保留备份并在启动失败时
> 回滚。安装完成后自动重启，残留暂存文件随后清理。PCL 补丁器与 9 个已验证构建均未改动。
> 见 [VERSIONS.md](VERSIONS.md) §4.9 与 [RELEASE-v1.3.0.md](RELEASE-v1.3.0.md)。

来源、构建号与逐项实测记录见 [VERSIONS.md](VERSIONS.md)；`--adopt` 收录的外部构建默认
标为“待验证”，不会有这个标记。

## 版本适配

受支持版本表在 `src/PclPatcher/Profiles.cs`：`版本 + 渠道 + SHA-256 + 7 个方法指纹`。
GUI 通过 `PclPatcher --profiles` 自动跟随，新增已验证构建不需要改 UI。

**正式版与快照版分开记**：两者共用数字 `FileVersion`（例如正式版 421 与快照版 422
都写 `2.99.2.0`），所以 profile 的 `Channel` 与原始字节哈希都是身份的一部分。渠道由
启动器写在程序集里的 `快照版 2.99.2.0` / `正式版 2.99.2.0` 文本识别。

构建身份按三段判定：

| 顺序 | 判据 | 结果 | 说明 |
|---|---|---|---|
| 1 | SHA-256 命中 profile | `exact`，已验证原版 | 唯一承诺“可正常 Patch”的身份 |
| 2 | 7 个锚点指纹**全部**命中 | `structural` | 只是未收录构建的启发式尝试；非锚点代码变了仍可能失败，必须逐项 Probe/Verify，新版本应实机验证后收进 profile |
| 3 | 都不命中 | `unknown` | 需要 `--force`，或先 `--adopt` 收录；`--allow-downgrade` 不会把未知原版当成补丁产物 |

**为什么不能只看“特征没变”**：2.99.2.0 的 7 个锚点只命中旧的 4 个：`LoaderInit`、
`ModpackInstall`、`InitializeStackResourceVersions` 都变了，另外新增了运行时门禁
`ModSecret.HasDeveloperKey`。更早的 patcher 还把“某个步骤已是目标形状”当成整份文件
已打补丁的证据，而未修改的 2.99.2.0 恰好有三处原生就是该形状，于是误判。

**PCL 自更新之后（1.2.0 修复）**：PCL 检查更新会原地替换 exe，同目录 `.bak` 仍是上一
代原版，于是出现“新原版 exe + 旧 `.bak`”。已知原版由 SHA-256 直接 `exact` 命中，以源
文件为基准，不读取旧备份作为待重打 base；写盘前把过期 `.bak` 刷新为当前原版，再替换
exe（日志 `backup : refreshing stale backup`）。若源文件是旧 patcher 真正打过的补丁产
物，识别要求 `ModifyCard` 已改为 Visible、`LoaderInit` 已去掉“关闭下载”占位任务、
`ModpackInstall` 的入口与分发 switch 已解除门禁，三者同时为正；仅“哈希与备份不同”或
单个 Probe 为 `AlreadyPatched` 都不算。版本或渠道与备份不一致时拒绝重打，只有显式
`--allow-downgrade` 才接受降级。

版本未收录、锚点移动时先打印并人工实机验证，再收录进 `Profiles.cs`；临时收录命令：

```powershell
.\dist\PclPatcher.exe "新的 PCL.exe" --adopt          # 打印渠道/哈希/指纹/Probe 矩阵/C# 条目
.\dist\PclPatcher.exe "新的 PCL.exe" --adopt --save   # 写入 %LOCALAPPDATA%\PclPatcher\profiles.tsv
```

已收录构建的一键流程（识别 → 试运行 → 原地补丁）：

```powershell
pwsh .\scripts\adapt_new_pcl.ps1 "新的 PCL.exe" -DryRun   # 只看结论
pwsh .\scripts\adapt_new_pcl.ps1 "新的 PCL.exe"           # 原地补丁（自动 .bak；脚本默认加 --no-update）
pwsh .\scripts\adapt_new_pcl.ps1 "新的 PCL.exe" -KeepUpdate   # 保留自更新（ForceFullPackage 走完整包）
```

已归档的官方版本、来源提交、SHA-256、快照版验证结论见 [VERSIONS.md](VERSIONS.md)，
实现细节见 [PCL-PATCHER.md](PCL-PATCHER.md) 的「12. 2.99.2.0 适配与降级修复」。

未知且结构也不匹配的版本默认拒绝写入；可先用 `--dry-run` 观察每个步骤的 `Ready /
Already / Missing`，或用 `--force` 强制尝试（仍会逐项 Probe/Verify，但可能产出
不可运行的文件）。日志会先打印 `closest: 2.99.0.1 (6/7)`，说明文件最像哪一版；
原地补丁成功后，patcher 会把刚生成的 `.bak` 作为**未验证**构建自动收录到
`profiles.tsv`（`--profiles` 里该条 `auto` 为 1），下次重打或 `--restore` 不必再加
`--force`。`--force` 不包含降级许可，降级要 `--allow-downgrade`；没有任何步骤可应用时
退出码为 2 且不写盘。

更完整的 IL 分析、控制流重建与实测结论见 [PCL-PATCHER.md](PCL-PATCHER.md)。

## 许可与不分发声明

- 本项目**原创部分**（`src/`、`build.ps1`、文档、图标）采用 [MIT](LICENSE)：
  可商用、可修改、可再分发，保留版权声明与许可文本即可。
- `PclTheme.xaml`、PCL 控件与字体、PCL 本体**不在 MIT 范围内**，权利归
  龙腾猫跃 / PCL 项目，按 [NOTICE.md](NOTICE.md) 的合理使用安排处理；
  第三方许可证全文见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
- 用本工具修改 PCL 得到的**补丁产物**仍受 PCL 许可约束，**请勿分发**；
  MIT 只覆盖工具本身，不改变 PCL 的任何权利。
- 完整风险提示见 [DISCLAIMER.md](DISCLAIMER.md)。发布包**不包含**
  `Plain Craft Launcher 2.exe`、PCL 的嵌入 DLL 或 PCL 本体。
