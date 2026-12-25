# PCL Patcher 1.2.0

发布日期：2026-12-25

## 适配 PCL 2.99.2.0

- 新增并实机验证 **正式版 2.99.2.0（构建 421）** 与 **快照版 2.99.2.0（构建 422）**。
  两者 `FileVersion` 相同但哈希/渠道不同，现都由 `Profiles.cs` 的确切 SHA-256 命中。
- 新版把编译期常量 `RestrictMcDownload` 换成了运行时 `HasDeveloperKey`，并把七锚点中的
  三个改写。补丁器按新 IL 形状适配：
  - `ModifyCard`：条件分支的两条路径都改为 Visible；原地修改分支目标指令，不替换对象。
  - `ModpackInstall`：原生选择器与七路 switch 仍在，只解除无参/三参入口的两处 key 守卫。
  - `LoaderInit`：识别同时存在的“关闭下载”假任务与真实 loader，重建为只绑定真实 loader。
  - `ExtraUiEntries`：新版多数 UI 入口已原生恢复，只补资源详情安装按钮；规范短分支，
    修复新版方法变长后 dnlib 写盘报 `short branch too far` 的问题。
  - `CurseForgeMirror`：适配唯一 `SendRequest` 从 7 参变为 8 参，重写逻辑不变。
  - `ForceFullPackage`：`UpdateMark` 分支已移除；在 `DownloadLatestPCL` 的增量尝试入口
    将基线版本加载改为 `ldnull`，让既有 `brtrue` 直接走完整包回退，不再请求必 404 的
    增量补丁 URL。
  - `DisableSelfUpdate`：`UpdateStart(bool)` 仍可用 `--no-update` 关闭。

## 修复“更新后再补丁反而变回旧版”

旧版只用三个“目标形状已存在”的 Probe 判定源文件已打过补丁。未修改的 2.99.2.0 恰好
在 ctor、ModifyCard、LoaderInit 三处都满足弱条件，于是新版原版被误认成补丁产物；旁边的
旧 `.bak` 又被当成恢复基准，导致降级风险/误报。

- `LooksPatched` 改为多个正向补丁特征同时成立，不再用单个 `AlreadyPatched` 推断来源。
- 已收录的新版原版按确切哈希识别，以源文件为 base；`.bak` 过期时先刷新为当前原版。
- 旧补丁产物仍可识别并从匹配备份重打；版本或渠道与备份不同的补丁源默认拒绝重建，
  只有显式 `--allow-downgrade` 才接受。
- 实际升级并补丁 `D:\Minecraft` 正式版与 `D:\PCL_Snapshot` 快照版，旧的过期 `.bak`
  均刷新为对应 2.99.2.0 原版；桌面快捷方式的 GUI 同步替换为 1.2.0。

## 工程

- `global.json` 改为 `rollForward: latestMajor`：在仅安装较新 SDK（本机 11.0.101）而
  未装固定 10.0.403 的机器上，文档中的 `pwsh .\build.ps1` 仍可直接构建。
- 未改变 `--profiles` / `--probe` / `--identify` 的机器可读格式，也未改变 GUI 交互。

## 产物

| 文件 | 大小（字节） | SHA-256 |
|---|---:|---|
| `dist/PclPatcher.exe` | 38,290,196 | `8afe61639f1722232e9b2ce3b646d3f7352d02ef66e1cb4bec675ea39c07a326` |
| `dist/PclPatcher.Gui.Net48.exe` | 40,151,040 | `765b683b5465636fb310de304e08050387c625ed0cdd8614f84e6f8bd06faac5` |

两个产物 FileVersion 均为 `1.2.0.0`；GUI 保留 `requireAdministrator` 清单。发布仓库
不包含 PCL 本体或任何补丁后的启动器。

## 验证摘要

- `pwsh .\build.ps1`：0 警告、0 错误；CLI 与 GUI 构建成功。
- 正式版/快照版原版 + 过期旧备份：`--identify` 为 `exact`；`--dry-run` 通过且不写盘；
  原地补丁自动刷新 `.bak`，重新加载后全部步骤 Verify 与 IL 检查通过。
  - 正式版默认补丁产物：`699eb4cfcb250c2eadfd3d26b717e59bce0c6f46a33ca12c1ad228572eb11baf`
  - 快照版默认补丁产物：`34e16c783522dd7b9a6c9420aac37c22eee04b8dbb3a8c2812bee2fc38849d5b`
- 已补丁副本以 `--no-update` 重新补丁成功，从刷新后的原版重建，`.bak` 原样保留。
- 真实正式版启动日志为 `正式版 2.99.2.0 (421)`，下载页显示原版游戏与社区资源入口。
- 同哈希快照版副本启动日志为 `快照版 2.99.2.0 (422)`；实测下载、整合包列表、资源版本
  详情展开、联机页签、无节点创建房间的提示均正常，无本工具引入的 JIT/类型异常。

详见 [VERSIONS.md](VERSIONS.md) §4.7、[PCL-PATCHER.md](PCL-PATCHER.md) §12 与
[README.md](README.md)。
