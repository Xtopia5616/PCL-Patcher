# PCL 版本清单与适配状态（下载限制之后）

> 初版整理：2026-10-30；**最新增补：2026-12-25**。范围：2.99.0.0 起“不再提供 MC
> 下载”的**正式版**，以及与之并行的**快照版（快照版渠道）**。社区版（PCL CE）是另一条
> 版本线，见文末。
>
> **当前最新结论（2026-12-25）**：正式版为 `2.99.2.0`（构建 421，源文件 SHA-256
> `8799c6f7dcfd09f02f3f9c74bcda03740210248798702094bca4c08bbfd8f985`），快照版同为
> `2.99.2.0`（构建 422，源文件 SHA-256 `e06bbaf5a26d06105bfdafacac8cb9308bdf5725db5010e332d984cf5411add6`）。
> 两者均已收录为 `exact` 并实机验证；中间的 `2.99.1.0`（两份官方归档）与 `2.99.1.1`
> 已于 1.2.1 补齐，见 §4.8；2.99.0.x 的旧结论保留为历史记录。最新适配、降级事故的
> 根因与修复见 §4.7。

## 1. 结论：两个正式版 + 快照版渠道

| 版本 | 发布时间（+08） | 性质 | 二进制位置 |
|---|---|---|---|
| `2.99.0.0` | 2026-10-20 14:51 | 限制起点，Release 说明原文“为遵守相关法律法规，PCL 不再提供 MC 下载功能” | tag `2.99.0.0`（提交 `6b9a50d`）的 `最新正式版.zip` |
| `2.99.0.1` | 2026-10-25 00:45 | 当前最新正式版，`main` HEAD，无 tag | 提交 `93ede5d`（“2.99.0.1 正式版”）的 `最新正式版.zip` |
| `2.99.0.0` 快照版 | 2026-10-29 22:27 | 快照版渠道构建，版本号仍是 `2.99.0.0`，二进制不同 | 用户本机的快照版安装包（PCL 只对赞助者推送，见 §1.1） |
| `2.99.0.1` 快照版 | 2026-10-30 08:53 | 快照版渠道构建（构建 416），由本机 0.0 快照版自更新得到 | 用户本机 `Downloads\Mobile Devices\Plain Craft Launcher 2.exe` |

再往前是 `2.14.0.0`（2026-10-16）。它只下架了“PCL 特供版本下载”，游戏本体仍可下载，
属于“部分限制”，一般不作为这条线的起点。

`2.99.0.1` 与用户机器上 `D:\Minecraft\Plain Craft Launcher 2.exe.bak`
（2026-10-25 00:43，6,013,952 字节）逐字节一致，SHA-256 相同。

### 1.1 快照版（快照版渠道）

快照版和正式版**共用数字版本号**：启动日志里写的是 `程序版本：快照版 2.99.0.0`，
但 `FileVersion` 仍是 `2.99.0.0`。所以 `版本号 + SHA-256` 不能区分两者，必须把
**渠道**也算进构建身份。

| 项目 | 2.99.0.0 正式版 | 2.99.0.0 快照版（2026-10-29） | 2.99.0.1 快照版（2026-10-30） |
|---|---|---|---|
| 文件大小 | 5,980,160 | 5,985,280 | 6,019,072 |
| SHA-256 | `6b6e1260…e7386` | `5b64d6d5…28fa` | `2749aa5d…a453` |
| 渠道字符串（#US 堆） | `正式版 2.99.0.0` | `快照版 2.99.0.0` | `快照版 2.99.0.1` |
| 7 个锚点方法指纹 | 7/7 | **7/7，与 0.0 正式版完全相同** | **7/7，与 0.1 正式版完全相同** |

结论：两个快照都是同代码的重新构建，补丁锚点没有移动，`PclPatcher` 用**结构指纹**
就能认出来；两份也都已收进 `Profiles.cs`，现在按 SHA-256 直接 `exact` 命中。

`PclPatcher` 现在按三段解析构建身份：

1. SHA-256 命中 profile → `exact`；
2. 否则 7 个锚点方法指纹全部命中某个 profile → `structural`（快照重建走这条路）；
3. 都不命中 → 才需要 `--force` / GUI 的“允许未知版本”，或先用 `--adopt` 收录。

渠道字符串由启动器自己写在 `#US` 堆里（`PCL 版本：快照版 2.99.0.0`、
`PCL 已更新至快照版 2.99.0.0`），`PclPatcher` 直接扫描 PE 里的 UTF-16 字符串识别，
不需要读配置或联网。

### 1.2 构建号：快照版 414 → 416，正式版 2.99.0.1 是 415

PCL 的启动日志会把构建号写在版本后面，这是判断“谁更新”最直接的证据：

```text
快照版 2.99.0.0  →  程序版本：快照版 2.99.0.0 (414)
正式版 2.99.0.1  →  程序版本：正式版 2.99.0.1 (415)
快照版 2.99.0.1  →  程序版本：快照版 2.99.0.1 (416)
```

也就是说 2026-10-29 那个快照是 **2.99.0.0 那一代（414）** 的快照构建，比正式版
2.99.0.1（415）还早一代；它的 7 个锚点指纹与 2.99.0.0 正式版逐字节相同也印证了这一点。
用户机器上 2026-10-29 22:26 由 PCL 自己发起的检查更新日志为：

```text
[ModSecret] 本地公告编号：230，服务器公告：230|416|415|6|38，无需更新
[ModMain] 弹出提示：已经是最新正式版 2.99.0.1，不需要更新啦，可以直接使用！
```

日志里的 `416` 就是后来推给快照版渠道的构建：2026-10-30 08:53 本机启动时已经是
`快照版 2.99.0.1 (416)`，同一份日志里写着 `版本号从 414 升高到 416`——即 PCL 用
完整包把自己从 0.0 快照替换成了 0.1 快照，而 `PclPatcher` 生成的 `.bak` 仍停在
0.0（这正是 §4.5 要处理的失配）。

快照版渠道只在赞助者身份下推送，是否有比 416 更新的快照只能用 PCL 的
「更多 → 关于与鸣谢 → 检查更新」在线确认；公开仓库在 2026-10-30 时最新提交仍是
`93ede5d`（2.99.0.1 正式版）。这一段是当时记录；截至 2026-12-25 已有 2.99.2.0
正式版 421 与快照版 422，见 §4.7。


## 2. 已归档的文件

存放在 `.versions/`（已加入 `.gitignore`，不入库）：

| 目录 | FileVersion | 大小（字节） | SHA-256 |
|---|---|---|---|
| `2.99.0.0/` | 2.99.0.0 | 5,980,160 | `6b6e1260cb5a1d6a303855f1c60cab3d0bc1aebba7e40a964180188b271e7386` |
| `2.99.0.1/` | 2.99.0.1 | 6,013,952 | `0db34e19d9eeb6d496d20fabe786ec16bbd36ba6b0ccdc8d29cb7e909c114397` |
| `2.14.0.0/` | 2.14.0.0 | 5,989,376 | `5582952ded3b443503f66c23b810802bd20f1a3e847b54d9e09653a825859a36` |
| `2.14.0.0-tag-stale/` | **2.13.1.1** | 5,750,272 | `30eb93c62fc51ede0898648e67455478a3d5a4f279938ae65aec77b84cb9703f` |

`2.14.0.0-tag-stale/` 是“按 tag 取会取错”的实物证据：tag `2.14.0.0` 指向
`ade6e04`（版本号提交），二进制还是上一版；真正的 2.14.0.0 在下一个提交
`5ef81e4`（“2.14.0.0 正式版”）里。

## 3. 获取方式与坑

GitHub Releases 页面没有二进制资产（只有源码 zip），但仓库根目录的
`最新正式版.zip` 就是当次发布的主程序：

```text
https://raw.githubusercontent.com/Meloong-Git/PCL/<ref>/最新正式版.zip
```

坑在于 **`<ref>` 应该用“正式版”提交，而不是 tag**：

- `2.99.0.0`：tag 恰好指向正式版提交，可以用 tag；
- `2.99.0.1`：没有 tag，只能用提交 `93ede5d`；
- `2.14.0.0`：tag 落后一个提交，tag 里是 2.13.1.1。

仓库根目录快照的提交时间线（截至 2026-10-29）：

```text
ade6e04  2026-10-16  2.14.0.0           (tag 2.14.0.0 → 这里，二进制仍是 2.13.1.1)
5ef81e4  2026-10-19  2.14.0.0 正式版     (真正的 2.14.0.0 二进制)
6b9a50d  2026-10-20  2.99.0.0 正式版     (tag 2.99.0.0)
93ede5d  2026-10-24  2.99.0.1 正式版     (当前 main，2.99.0.1)
```

## 4. 补丁兼容状态

| 版本 | 指纹匹配 | 实机状态 | 结论 |
|---|---|---|---|
| 2.99.0.0 | 7/7（已加入 profile） | 下载页、整合包导入、联机页均通过 | **支持**，产物 `d4fbe59e…5f0660a0` |
| 2.99.0.0 快照版（构建 414） | 7/7，与正式版相同（已加入 profile） | 下载页、联机页签通过 | **支持**，产物 `ffdd04b1…f96945c3e`（`--no-update`） |
| 2.99.0.1 | 7/7（已加入 profile） | 与 0.0 相同的冒烟项通过 | **支持**，产物 `96974c42…89a1ea84` |
| 2.99.0.1 快照版（构建 416） | 7/7，与 0.1 正式版相同（已加入 profile） | 下载页、联机页签通过；升级后的旧 `.bak` 被刷新 | **支持**，产物 `b2ee11de…9dfa0c28`（`--no-update`） |
| 2.14.0.0 | 2/7（仅参考） | 不适用 | 仅作 IL 对照 |

四个已收录构建都不需要 `--force`：`--dry-run` 会打印
`fp : all known method fingerprints match`。

### 4.1 2.99.0.0 的实机验证（2026-10-29）

在隔离目录里复制原版、打补丁、启动 2.99.0.0（Windows 沙箱内没有外网，版本列表本身
取不到数据，这反而把“合规拦截”和“网络失败”区分得很清楚）：

| 检查项 | 未打补丁 2.99.0.0 | 打补丁后 |
|---|---|---|
| 下载页内容 | “为遵守相关法律法规，PCL 暂时不再提供 MC 下载功能” | 合规提示消失，页面进入真实加载，报网络错误（沙箱无外网） |
| 整合包 → 安装已有整合包 | 不会进入安装链路 | 弹出“选择整合包压缩文件”文件对话框 |
| 标题栏 | 启动 / 下载 / 设置 / 更多 | 多出“联机”页签 |
| 联机页 | 不存在 | 创建房间 / 加入房间 + “官方 EasyTier 节点已暂停服务”说明 |
| 创建房间 | — | 被“未填写自定义节点”拦截（`LinkRequireCustomPeer` 生效） |
| `PCL\Log1.txt` | — | 0 次“法律法规”异常 |

“资源详情 → 安装”按钮无法在无网环境点开验证，改用 IL 断言：
`PageDownloadResourceDetail.InitializeStackResourceVersions` 在补丁后引用了 `Install_Click`，
并且两个 `ToListItem` 委托分别落在 `MyListItem/ClickEventHandler` 与
`MyIconButton/ClickEventHandler` 上（见 §4.6；只断言“引用了 Install_Click”曾漏掉后者）。

### 4.2 顺带修掉的一个探测缺陷

旧版 `ProbeExtraUiEntries` 用“更新提示里有没有‘下载’按钮”一个信号代表全部 5 个 UI 站点。
2.99.0.0 的更新提示本来就有“下载”按钮（限制前的形状），于是整组被判成 `AlreadyPatched`，
**资源详情安装按钮被漏掉**。现在改成逐站点探测：

| 站点 | 2.99.0.0 | 2.99.0.1 |
|---|---|---|
| `PageDownloadLeft..ctor` 隐藏语句 | 无，跳过 | 4 段，删除 |
| 更新提示“下载”按钮 | 已有，跳过 | 空占位，补 |
| Mod 禁用页下载按钮 | 已有 `UiHiddenPageDownload`，跳过 | 写死 `Collapsed`，重建 |
| 启动页空状态 | 已有 `UiHiddenPageDownload`，跳过 | 写死 state 1，重建 |
| 资源详情安装按钮 | **缺失，补** | 缺失，补 |
| 版本选择“导入整合包” | 已插回，跳过 | 缺失，补 |

对应 `ExtraUiEntries` 的变更数：2.99.0.0 为 1，2.99.0.1 仍为 5。

### 4.3 快照版 2.99.0.0 的实机验证（2026-10-29）

同一套流程跑在快照版上（隔离目录、原地补丁、`--no-update`）：

| 检查项 | 结果 |
|---|---|
| 补丁前识别 | `build : 2.99.0.0 快照版`、`match : exact sha256 → 2.99.0.0 快照版` |
| 补丁步骤 | 下载组 5 步 + 联机组 7 步 + `DisableSelfUpdate` 全部 `Ready` |
| 写盘校验 | 重新加载后 7 步 `Verify` + 全模块 IL 校验通过 |
| 标题栏 | 启动 / 下载 / **联机** / 设置 / 更多 |
| 下载页 | 合规提示消失，进入真实加载；沙箱无外网时报“你的网络环境不佳…（发送请求时出错。）” |
| `PCL\Log1.txt` | `程序版本：快照版 2.99.0.0 (414)`，0 次“法律法规”异常 |
| 产物 SHA-256 | `ffdd04b1e812de3d69893e94b81b49224604495c27f3b64ab152b77f96945c3e` |

> 本表是 2026-10-29、`--no-update` 的运行记录。2026-10-30 起默认计划末尾多了一步
> `ForceFullPackage`（更新改走完整包），默认产物因此与当时不同；`--no-update` 的产物
> 也会随 patcher 版本（例如后来加入的联机步骤）变化。

补丁前的快照版在同样目录、同样环境下：标题栏只有 启动 / 下载 / 设置 / 更多（**没有联机**），
启动日志为 `程序版本：快照版 2.99.0.0 (414)`；它与 2.99.0.0 正式版的 7 个锚点方法完全相同，
所以下载页行为与 §4.1 的正式版实测结论一致。

### 4.4 已验证构建清单（哈希即结论）

`Profiles.cs` 里四个内置构建都标了 `Verified`，GUI「关于」页会列出来；`--profiles` 的
额外字段 `verified` 也是这个标记。拿源文件的 SHA-256 对一下就能判断，不需要先试跑：

| 构建 | 大小（字节） | 源文件 SHA-256 | 补丁后 SHA-256 |
|---|---|---|---|
| `2.99.0.0` 正式版 | 5,980,160 | `6b6e1260cb5a1d6a303855f1c60cab3d0bc1aebba7e40a964180188b271e7386` | `d4fbe59e…5f0660a0` |
| `2.99.0.0` 快照版（构建 414） | 5,985,280 | `5b64d6d540c376390470cea3ab99d47661e8bca81be2ba647ea83e7d2e9428fa` | `6bb73c76…dafb3c3b9` |
| `2.99.0.1` 正式版（构建 415） | 6,013,952 | `0db34e19d9eeb6d496d20fabe786ec16bbd36ba6b0ccdc8d29cb7e909c114397` | `96974c42…89a1ea84` |
| `2.99.0.1` 快照版（构建 416） | 6,019,072 | `2749aa5de361ff35a857dd0ca6ba4b0c8aecaa68fedeac413f54ce3899dba453` | `b2ee11de…9dfa0c28`（`--no-update`） |

补丁后哈希是参考值：补丁选项不同（例如取消“禁用更新”、只解锁下载）、或 patcher 版本不同，
都会得到不同的产物，但**源文件哈希**是构建身份，始终对得上。上表数值是记录时的产物；
2026-10-30 起默认计划含 `ForceFullPackage`，patcher 1.1.1 的 2.99.0.1 默认产物为
`96974c420448162a59850431cf7b1b01a956f5b466b2cd0af9d220ba89a1ea84`
（1.1.0 及更早的 2.99.0.1 默认产物 `43e728f5…428d15` 带资源详情页的委托类型 bug，见 §4.5）。

`--adopt` 收录进来的条目 `verified=0`，GUI 显示“（待验证）”；等实机验证过再把标记
改成已验证（或直接写进 `Profiles.cs`）。

### 4.5 快照 0.0 → 0.1 的升级适配（2026-10-30）

PCL 自己在 2026-10-30 08:53 把本机从 `快照版 2.99.0.0 (414)` 更新到
`快照版 2.99.0.1 (416)`：exe 被原地替换成 6,019,072 字节的新构建，而 `PclPatcher`
留在同目录的 `.bak` 仍是 0.0 的原版（5,985,280）。这就是“升级之后 `.bak` 不再匹配”
的真实状态。

**旧逻辑的表现**（修复前，在副本上复现）：

| 现象 | 输出 |
|---|---|
| 识别 | `match : structural`，但 dry-run 打印 `note : … backup matches 2.99.0.0 快照版; treating source as already patched` |
| 指纹 | `fp : skipped (source is already patched; backup matches a known build)` |
| 写盘 | `WARN : existing backup does not match the source; keeping …bak` —— `.bak` 留在 0.0 |
| 后果 | 之后 `--restore` 或改选项重打，会把 0.1 悄悄换回 0.0 |

**修复后**（同一个目录）：

| 检查项 | 结果 |
|---|---|
| 识别 | `match : exact sha256 → 2.99.0.1 快照版`（收录前为 `structural`，都放行） |
| 指纹 | `fp : all 7 known method fingerprints match` |
| 写盘 | `backup : refreshing stale backup …bak`，`.bak` 刷新为 0.1 原版（6,019,072，`2749aa5d…`） |
| 产物 | `b2ee11de…9dfa0c28`（`--no-update`）；默认选项（含 `ForceFullPackage`）为 `ba320da6…ae4b6b38` |
| 重打 | 用默认选项再跑一次：`state : 已是补丁状态（备份匹配 2.99.0.1 快照版）`，从刷新后的 `.bak` 重建，无降级、无叠加 |
| 旧状态保护 | 人为构造“已补丁 0.1 + 0.0 备份”，现在直接报错：`source is patched (2.99.0.1) but …bak is a different build (2.99.0.0); rebuilding from it would downgrade the launcher`，只有 `--force` 才降级 |

**实机冒烟**（隔离目录、原地补丁、`--no-update`、启动一次）：

| 检查项 | 结果 |
|---|---|
| 标题栏 | 启动 / 下载 / **联机** / 设置 / 更多 |
| 启动页 | “下载游戏 / 未找到可用的游戏版本”（未打补丁时是“下载已禁用”，日志同样 `启动按钮：无 Minecraft 版本，要求下载`） |
| 下载页 | 进入 `社区资源 / Mod / 整合包 / 数据包` 真实列表，合规提示不再出现 |
| `PCL\Log1.txt` | `程序版本：快照版 2.99.0.1 (416)`，0 次“法律法规” |
| 网络 | 沙箱内 TLS 取不到列表，日志是 `你的网络环境不佳` 一类错误，与“合规拦截”区分明显 |

> `Profiles.cs` 里 416 与 415 的 7 个锚点指纹完全相同，因此这一对可以由结构指纹
> 认出来，也都已被收录成 `exact`。当时据此推论“下一个快照只改非锚点代码仍不需要改
> 代码”；**该推论已被 2.99.2.0 推翻**：新版的补丁形状与运行时门禁一起变化，7 个锚点
> 也只命中 4 个。详见 §4.7。


### 4.6 整合包详情页崩溃：两个同名 `ClickEventHandler`（2026-10-30）

**现象**：补丁后打开「下载 → 整合包 → 任意整合包 → 展开版本卡片」，PCL 直接弹错误并
退出（`Log2.txt`，返回值 `Exception`）：

```text
[A]ClickEventHandler 无法强制转换为 [B]ClickEventHandler
   在 PCL.MyIconButton.add_Click
   在 PCL.ResourceVersion._Closure$__27-0._Lambda$__0
   在 PCL.MyVirtualizingElement`1.Init
```

**根因**：`PCL.ResourceVersion.ToListItem` 的两个处理器参数是**两个不同的委托类型**，
只是简单名都叫 `ClickEventHandler`：

| 参数 | 类型 | 用途 |
|---|---|---|
| 0 | `PCL.MyListItem/ClickEventHandler` | 整行点击（整合包：`Install_Click`） |
| 1 | `PCL.MyIconButton/ClickEventHandler` | 行尾“另存为”图标按钮（`Save_Click`） |
| 2 | `System.Boolean` | `IsBadDisplay` |

1.1.0 及更早的 `PatchResourceDetailInstall` 把调用点里现成的 `newobj`（第 0 个参数的
`MyListItem` 委托）同时用来构造两个处理器，于是第 1 个参数拿到的是
`MyListItem/ClickEventHandler` 实例。IL 校验、`Verify` 都通过（两者签名同为
`(Object, EventArgs)` 形状，`ldftn` 绑定在 CLR 里还允许逆变放宽），直到虚拟化行真正
创建、`MyIconButton.Click += handler` 在 `add_Click` 里 `DirectCast` 才炸。
2.99.0.0 / 2.99.0.1（含 414 / 416 快照）四个构建的调用点形状相同，**全中**。

**修复**（patcher 1.1.1）：

1. 不再复用调用点里的 `newobj`，改成从 `ToListItem` 的**签名**取两个参数类型，各自
   `FindMethod(".ctor")`，再分别 `newobj`；参数类型漂移会直接报错，不会产出可加载但
   会在运行时崩溃的文件；
2. `InspectResourceDetailInstall` 把“图标槽是不是 `MyIconButton/ClickEventHandler`”
   纳入 `Probe`/`Verify`：旧补丁产物会显示
   `resource detail install (icon button bound to ClickEventHandler instead of ClickEventHandler)`；
3. 旧产物可以**原地修复**（`--force` 时走 `RepairResourceDetailHandlerTypes`，只改那一个
   `newobj` 的类型），修复结果与从原版重打的字节一致（2.99.0.1：`96974c42…`）；
4. 顺带修掉调用点里 `ldloc` 指令对象被插入两处的写法，改为每个分支各建一条。

**验证**：四个构建各打一次，`InitializeStackResourceVersions` 的两条 `newobj` 分别为
`PCL.MyListItem/ClickEventHandler`（`Install_Click`）与 `PCL.MyIconButton/ClickEventHandler`
（`Save_Click`）；写盘后重新加载的 `Verify` 也断言这一点。该路径需要在有外网的桌面会话里
才能真正点开（沙箱进程 TLS 握手失败，`安全包中没有可用的凭证`），所以本条的实机复现留给
用户侧；IL 与委托类型已经由 `--probe` / `--dry-run` 覆盖。

### 4.7 2.99.2.0 适配与“升级后再补丁变回旧版”修复（2026-12-25）

#### 4.7.1 当前最新构建与官方来源

| 渠道 | 版本 / 构建 | 大小（字节） | 原始文件 SHA-256 | 来源 |
|---|---|---|---|---|
| 正式版 | `2.99.2.0` / 421 | 6,042,624 | `8799c6f7dcfd09f02f3f9c74bcda03740210248798702094bca4c08bbfd8f985` | 上游 `Meloong-Git/PCL` `main`/tag `2.99.2.0`（提交 `7076393`，2026-12-20）根目录 `最新正式版.zip` |
| 快照版 | `2.99.2.0` / 422 | 6,047,232 | `e06bbaf5a26d06105bfdafacac8cb9308bdf5725db5010e332d984cf5411add6` | PCL 官方签名配置 `ServerConfig`（Version 1009，`Update.Snapshot.VersionCode=422`、`TargetExeSha256=e06bba…`）；`http://pcl.meloong.com/update/Snapshot.zip{CDN}` 签名下载，完整包 2,706,537 字节，SHA-256 `3cd6eff18ba05f32712499543fe7bf7b2dc0f5ffba3442b157e21791fdef2d5d` |

实测启动日志分别是 `程序版本：正式版 2.99.2.0 (421)` 与
`程序版本：快照版 2.99.2.0 (422)`。两者 `FileVersion` 都是 `2.99.2.0`，渠道、构建号
和字节哈希均不同。官方配置在本机续期 404 时，按 PCL 的公开 CDN 签名格式（MD5 路径 +
时间戳 + nonce + `PCL2Server`）向 `pcl.meloong.com` 签名取到了完整包；原始副本与校验值
在工作区 `.test/session-20261225/`（不入库）。

#### 4.7.2 用户实际遇到的事故与根因

现场日志（`D:\Minecraft\PCL\Log5..1.txt`）复原：

```text
12-24 18:29:08  正式版 2.99.2.0 (421)          PCL 自更新完成
12-24 18:30:12  正式版 2.99.0.1 (415)          版本号从 421 降低到 415  ← 补丁后反而变旧
12-24 18:30:22  D:\Minecraft\Plain Craft Launcher 2.exe 被重新写成 6,042,624 字节
12-24 18:30:26  正式版 2.99.2.0 (421)          用户再次更新回来
```

事故后的文件状态：exe 是未修改的 2.99.2.0 原版 `8799c6f7…`，`.bak` 却是 2.99.0.1 原版
`0db34e19…`；这正是“新原版 exe + 旧一代备份”。1.1.3 在本机 `--dry-run` 会误报
`source is patched (2.99.2.0) but …bak is a different build (2.99.0.1)`；旧分支若被用户
确认 `--allow-downgrade`（或旧版本没有版本守卫）就会以旧 `.bak` 为 base 重建，产出旧版。

根因有三层，不能只补哈希：

1. **锚点确实变了**：2.99.2.0 相对 2.99.0.1 的 7 个指纹只命中 4 个，`LoaderInit`、
   `ModpackInstall`、`InitializeStackResourceVersions` 三个都改了。
2. **门禁从编译期常量变成运行时属性**：旧版 `RestrictMcDownload=True` 被编译器直接
   折叠；新版 `ModSecret.HasDeveloperKey` 是属性，本体同时保留“限制分支”和“真实分支”。
3. **`LooksPatched` 是负状态/弱形状启发式**：旧实现把
   `ProbeDownloadLeftCtor==Already && ProbeModifyCard==Already && ProbeLoaderInit==Already`
   当成“本工具打过的补丁”。未修改的 2.99.2.0 上三项恰好全为真：
   - 新版 `PageDownloadLeft..ctor` 原生就不再有 4 段隐藏，`count==0` 被当成已补丁；
   - `CardMinecraft.Visibility` 改成带 `HasDeveloperKey` 的分支，旧的直接三段匹配数到 0；
   - `LoaderInit` 的 else 分支原生就引用真实 `DlClientListLoader`，旧 Probe 只看字段存在。

   于是精确指纹虽正确报 `unknown`，`LooksPatched` 却把原版判成补丁产物；再结合已知
   旧 `.bak` 就触发误判/降级。**“某个 Probe 已满足”只能说明该站点无需再改，永远不能
   证明整份文件经过本工具处理；指纹相同也只是启发式，不是兼容性证明。**

#### 4.7.3 1.2.0 的适配改动

| 步骤 | 2.99.2.0（421/422 同一形状）实际变化 | 适配做法 |
|---|---|---|
| `DownloadLeftCtor` | 新版原生只有 `PageID=Default` + `InitializeComponent`，没有隐藏语句 | 不再需要改；结论仅作站点状态，不参与“已打补丁”推断 |
| `ModifyCard` | `get_CardMinecraft; call get_HasDeveloperKey; brfalse; ldc.i4.0; br; ldc.i4.2; set_Visibility` | 在原对象上把 `ldc.i4.2` 改成 `ldc.i4.0`（两条路径都 Visible）；因分支以该指令为目标，不能替换指令对象 |
| `ExtraUiEntries` | 更新提示“下载”、Mod 禁用页按钮、启动页空状态、导入整合包四项新版原生已是目标形状；只剩资源详情安装按钮仍按 key 隐藏 | 逐站点 Probe 只补 `PageDownloadResourceDetail.InitializeStackResourceVersions`。插入安装/另存双委托后把 `SimplifyBranches()+OptimizeBranches()` 归一化，否则新版方法更长，dnlib 写盘时报 short branch 超距。委托仍从 `ToListItem` 签名取 `MyListItem/ClickEventHandler`（安装）与 `MyIconButton/ClickEventHandler`（另存） |
| `ModpackInstall` | 新版不再是“throw 顶掉整个 switch”：无参入口与三参方法各有一个 `HasDeveloperKey` 守卫，原生选择器、`switch` 和七个 `InstallPack*` 全在 | 只原地把两处 `call get_HasDeveloperKey` 改成 `ldc.i4.1`（`brtrue` 自行弹掉 bool）；保留原生 switch 与异常处理。旧的“重建 switch/入口”代码仅服务 2.99.0.x |
| `LoaderInit` | 方法内同时存在 `HasDeveloperKey=false` 的“关闭下载”假 `LoaderTask`（抛异常）和 `true` 分支的真实 `DlClientListLoader` | 先识别“关闭下载”/“不再提供 MC 下载功能”占位任务为未补丁；再重建为只绑定真实 `ModDownload.DlClientListLoader`，字段按名称精确选取 |
| `CurseForgeMirror` | `ModNet.SendRequest` 从 7 参数变为 8 参数（末尾多 `Nullable<int>`），仍是唯一同名方法且 URL 是 arg0 | 不再写死 `/7`，按名称+首参 string 定位唯一重载；原入口 `string.Replace` prologue 继续把 `api.curseforge.com` 改写为 `mod.mcimirror.top/curseforge` |
| `ForceFullPackage` | `UpdateMark`/`StartsWithF` 分支整个消失。新 `DownloadLatestPCL` 先枚举 `PatchUrls`（URL 含本地 exe MD5），失败才走 `DownloadUrls` 完整包 | 在 `PatchUrls` 枚举循环的基线版本加载处把 `ldloc` 原地改为 `ldnull`：后面的 `brtrue` 消费 null 为假，直接执行编译器原有的 `leave` 到完整包块。不新增分支/EH 边界，最大栈可计算；补丁后的 exe 不再浪费一次必 404 的增量尝试。仅跳过增量，回退 `DownloadUrls` 的原逻辑不变 |
| `DisableSelfUpdate` | `UpdateStart(bool Silent)` 仍存在 | `--no-update` 仍把它 stub 成 `ret`，已验证 |
| 身份/备份 | 旧启发式把新版原版误判为补丁 | `LooksPatched` 改为三个正向条件同时成立：`ModifyCard` 无 Collapsed 路径、`LoaderInit` 无“关闭下载”占位且引用真实 loader、`ModpackInstall` 有 switch 且两处 key 守卫已解除。另校验 `.bak` 的版本**和渠道**都与补丁源一致才默认重建；否则只接受显式 `--allow-downgrade` |
| 指纹表 | 新版 7 个指纹为 `ca191eb64d73ba28`、`b72e7fb81e2e1f34`、`86934e28811007d8`、`50ae28338eedcf07`、`5ad3f128f863c19b`、`b8d0ed182ea307bb`、`278163d78b8377b5`；正式/快照相同 | `Profiles.cs` 新增 2.99.2.0 正式版与快照版两条 `exact`，均标已验证 |

#### 4.7.4 两个真实安装的升级与补丁结果

操作前把旧文件归档到 `.test/session-20261225/installed-before/`（含 1.1.3 GUI 与旧
补丁快照），然后使用最终发布的 `dist/PclPatcher.exe`（1.2.0）：

| 安装 | 升级/补丁前 | 动作 | 最终文件 |
|---|---|---|---|
| 正式版 `D:\Minecraft\Plain Craft Launcher 2.exe` | exe=`8799c6f7…`（PCL 已自更新到 421，未补丁）；`.bak`=`0db34e19…`（0.1，已过期） | 直接原地补丁；确认日志 `refreshing stale backup` | 补丁产物 6,033,920 字节，SHA-256 `699eb4cfcb250c2eadfd3d26b717e59bce0c6f46a33ca12c1ad228572eb11baf`；`.bak` 刷新为 `8799c6f7…`（2.99.2.0 原版） |
| 快照版 `D:\PCL_Snapshot\Plain Craft Launcher 2.exe` | exe=`ba320da6…`（旧 2.99.0.1 快照 416 的补丁产物）；`.bak`=`2749aa5d…`（旧快照原版） | 用官方签名配置指向的 422 完整包解出的原版 `e06bbaf5…` 替换 exe（等同 PCL 自更新覆盖），旧 `.bak` 保留为过期备份；再原地补丁 | 补丁产物 6,038,528 字节，SHA-256 `34e16c783522dd7b9a6c9420aac37c22eee04b8dbb3a8c2812bee2fc38849d5b`；`.bak` 刷新为 `e06bbaf5…`（2.99.2.0 快照原版） |
| 桌面快捷方式所用 GUI `D:\SingleFiles\PclPatcher.Gui.Net48.exe` | 1.1.3，SHA-256 `22915ab2…` | 替换构建产物 | 1.2.0，40,151,040 字节，SHA-256 `765b683b5465636fb310de304e08050387c625ed0cdd8614f84e6f8bd06faac5` |

#### 4.7.5 验证记录（2026-12-25）

- **构建**：`pwsh .\build.ps1` 成功；CLI 38,290,196 字节 SHA-256
  `8afe61639f1722232e9b2ce3b646d3f7352d02ef66e1cb4bec675ea39c07a326`，GUI
  40,151,040 字节。两者 FileVersion `1.2.0.0`；GUI 清单仍 `requireAdministrator`。
  `global.json` 的 `rollForward` 调为 `latestMajor`，让本机只有 SDK 11.0.101 时文档里的
  `build.ps1` 也能构建 net10.0 目标与 net48 GUI。
- **身份/备份回归（副本）**：2.99.2.0 正式、快照原版加各自过期旧 `.bak` 均被识别为
  `exact`；`--probe` 不再显示 `patched`；`--dry-run` 完整列出补丁步骤、`fp : all 7 known method fingerprints match`，不写盘且备份哈希不变。真正原地补丁后 `.bak` 等于当前
  原版，exe 等于上表产物；对已补丁副本再执行 `--no-update` 会先从新 `.bak` 重建，产出
  `5ddb99cb…`（正式版实验值），`.bak` 保持 `8799c6f7…` 原样。旧的 416 补丁快照（含旧
  备份）仍被正向探针认成可重打，未被新规则误杀。
- **真实正式版实机**：最终安装 exe 启动，`PCL\Log1.txt` 写
  `程序版本：正式版 2.99.2.0 (421)`；标题栏为 启动 / 下载 / 联机 / 设置 / 更多；打开
  “下载”出现“原版游戏”及 Mod、整合包、数据包、资源包、光影包、地图等完整入口，无
  “不再提供 MC 下载功能”拦截；正常关闭返回 `Success`。网络侧仅上游 LiteLoader 官方源
  500/失败后自动回退 BMCLAPI，与应用补丁无关。
- **最终快照产物副本实机**（与真实安装产物哈希同为 `34e16c78…`）：日志
  `程序版本：快照版 2.99.2.0 (422)`；标题栏五个页签均正常；下载页显示原版游戏 +
  社区资源；打开整合包列表实际返回 Modrinth 40 条与 CurseForge 40 条；点开
  “Fabulously Optimized”版本详情再展开 `26.4.1`，两条可安装版本正常渲染，无
  `InvalidCastException`；联机页显示创建/加入房间与已改写的 EasyTier 自建节点提示；
  未填写自定义节点点“创建房间”弹出红色“联机出错：未填写自定义节点”，进程继续响应。
  运行日志无本工具引入的 `InvalidProgramException`/`InvalidCastException`，仅上游
  LiteLoader 官方源的网络错误自动回退。CurseForge 改写后的 `SendRequest` prologue 在
  重载后的产物中已由 `Verify` 与 IL dump 确认。
- **边界**：2.99.2.0 的 `HasDeveloperKey` 门禁与更新器流程已变，未来新版本不能仅凭“7
  个锚点仍相同”推定可补丁；必须核对确切哈希、跑 Probe/写盘 Verify 并实机验证后收录。

### 4.8 补齐 2.99.1.x 与 1.2.1 更新检查修复（2026-12-25）

#### 4.8.1 遗漏盘点

对上游 `93ede5d..7076393` 的版本提交、tag 和每个候选提交根目录 `最新正式版.zip` 逐一下载
校验，2.99.0.1 与 2.99.2.0 之间公开发布的是 **2.99.1.0（构建 417）** 与
**2.99.1.1（构建 419）**，均为 2026-12-05。上游 GitHub Release 分别发布于
11:13:05Z、14:30:49Z；`2.99.1.0` 页面说明重做了更新流程、ECDSA 签名校验，并重做开发者
模式与下载限制；`2.99.1.1` 修复刷新按钮提示及“无法连接到更新服务”。

| 版本 | 归档提交（+08） | 大小 | 原始 SHA-256 | 七锚点指纹 |
|---|---|---:|---|---|
| `2.99.1.0` 正式版 | `6204741`（18:57，tag `2.99.1.0`） | 6,026,752 | `c10adb284fdcb2ae160ddad00af799132763ac7d7f2990138399526d09bd8ccc` | 与 2.99.2.0 相同的 7 个 |
| `2.99.1.0` 正式版 | `d58a17e`（19:49，再次归档） | 6,026,240 | `8b88692d38a6908d23ff255e3dd8cd18b43bd9a2a7ae4e58323a3ca756650b29` | 与 2.99.2.0 相同的 7 个 |
| `2.99.1.1` 正式版 | `827f9a3`（22:17，tag `2.99.1.1`） | 6,028,288 | `dc4590213f4f63d9a02b7de64b1919b66c04bf4a402398fb5e005f3897c1cc5c` | ctor `ca191eb64d73ba28`；LoaderInit `b72e7fb81e2e1f34`；ModpackInstall `8ae1e4525cced9ed`；McFolderListUI `f49d328555b68b0d`；ResourceDetail `5ad3f128f863c19b`；BtnDownload `b8d0ed182ea307bb`；RefreshButtonsUI `dc7f93d4f6399415` |

`6204741` 与 `d58a17e` 同为官方 `2.99.1.0 正式版` 提交，版本常量均 417；后者只更新根目录
EXE 归档与 `patches` 二进制补丁/签名，不改变 `VersionBaseName`。两者都是真实官方字节，
两个都收进 profile；GUI 以短哈希区分。1.2.0 时前者只走 `structural`、后者与 1.1 均未知，
不算已验证；1.2.1 将它们都改为 `exact`。

**未收录的潜在构建**：源码在非 RELEASE 时写 `VersionCode=418`（1.0 分支）或 `420`
（1.1 分支），但版本常量不是发行证据。上游公开 tag/Release 均无快照二进制；公共 Actions
artifact 只有 Release 与 Debug 配置，抽查 `Debug 1d41269` 大小 6,212,096、SHA-256
`c1b3a81cbefcc3c599a28c928e53a48d915f9357679024bb0ea3067aca1c0335`，与官方
`Snapshot.zip` 解出的 422（6,047,232、`e06bbaf5…`）完全不同，fingerprint 也不同，
是开发构建不能当官方快照。当前官方更新服务只提供 422；本机真实快照历史也只有 416→422。
故 418/420 没有可核对的原版哈希，不编造 profile；若取得官方原件可按流程补录。

#### 4.8.2 适配与验证

- 三条新 profile 标 `Verified=true`，无需改补丁代码：1.0 的补丁形状与 2.99.2.0 相同，
  1.1 的形状差异由现有语义 Probe/重建处理。最终 `Profiles.cs` 9 条内置 profile。
- 三份原版默认补丁产物（`--no-update` 产物括号）：
  - `c10adb…` → `f79a9c5ee7decbd0998af91c0e52360e16937349641736a1eef2b74b7aff6576`
    （`--no-update` `4ce6147bec6e0419d3823cc11edaeff1b9db5ac1a0c32cfc1f9279c0d773f84e`）
  - `8b8869…` → `7283eb8ccd5f57e99e6d0dbf5cd8721b4c417bd5ab809e0534123a6305706595`
    （`--no-update` `4312f6a0ff42883e04234480060deca492b828a7ef22f239a60e5de023bb33bd`）
  - `dc4590…` → `622c0591cf38852472fc568d9ccc82859f490c74345dd6c64cea7b1ecbf106dc`
    （`--no-update` `7d99e73b53cb5c9f49a81d99d270d512d336a692a0ad7b7ce3c5d5fb6095a661`）
  全部实际写盘、重载 Verify、IL 校验通过；默认与 `--no-update` 副本再 `--probe` 均
  `match=patched` 并指向正确 profile。
- 实机（`--no-update` 副本避免旧版启动即被官方更新器覆盖）：两份 1.0 均正常启动，日志
  `正式版 2.99.1.0 (417)`；首次归档副本打开下载页显示 原版游戏/Mod/整合包/数据包/资源包/
  光影包与最新版 26.4.1，联机页显示创建/加入房间及自建节点提示。1.1 日志
  `正式版 2.99.1.1 (419)`，下载页显示原版游戏与 26.4.1。无本工具引入的 JIT/类型异常。
- 1.0 启动日志有 `ModSecret.ServerSub` 的 `IndexOutOfRangeException`（旧版解析当前官方
  `notice.cfg`）：`ServerSub` 不在补丁范围，规范化 IL 哈希补丁前后相同；不阻断页面功能。
  这是该历史版本自身的上游兼容问题，不将其算作补丁失败也不擅自修改。

#### 4.8.3 1.2.1 产物与更新检查

- 最终 `pwsh .\build.ps1` 成功：CLI 38,290,497 字节 SHA-256
  `0c8e0b49324ff94478c9bafce0d722e93fd7ef133b81d0da4ee61bf3a3fb6c88`；GUI
  40,153,088 字节 SHA-256 `c6f6020e3f2a44f2e8311f3de3f87cda2dd7ea4bdc4bedf6812752e1824ce63a`。
  两者 FileVersion `1.2.1.0`。
- 1.2.0 已发布后实测：当前共享出口匿名 GitHub REST API 返回 403，`UpdateChecker` 实际走
  Atom 回退；1.2.0 与旧1.1.2 都错误显示 `latest=PCL Patcher 1.2.0`（把展示标题当版本）。
- 1.2.1 改为从 Atom 的 alternate link 与 entry id 解析 tag，`title` 仅作发布名。修复后
  最终 GUI 在 .NET Framework 4.8 真实请求：内置当前 `1.2.1`；输入当前版本 `1.1.2`
  → `NewerVersion, latest=1.2.0, releaseName=PCL Patcher 1.2.0`；输入 `1.2.0` 或 `1.2.1`
  → `UpToDate, latest=1.2.0`。发布 v1.2.1 后再核对旧版发现 `1.2.1`、新版显示已是最新。
- 更新检查能力边界：发现新版本后弹窗询问，用户确认仅打开浏览器发布页手动下载；不会
  静默下载或替换 exe。真正的自动安装/自替换未实现。

### 4.9 PCL Patcher 1.3.0：确认式自动更新（2026-12-25）

本节记录的是本工具自己的更新器；没有新增 PCL profile，1.2.1 的 9 个已验证构建和补丁
产物哈希全部保持不变。

#### 4.9.1 行为与信任边界

- `UpdateCheckResult` 在 API 或 Atom 返回 `NewerVersion` 时都携带通过校验的 `TagName`；
  GUI 不再只提供「打开发布页」，而是询问「立即更新」/「稍后」。只有用户确认才安装，
  不轮询、不后台静默替换。
- `SelfUpdater.PrepareUpdate` 在固定常量 `https://github.com/Xtopia5616/PCL-Patcher/releases/download/`
  下拼接经过格式与版本一致性检查的 tag；先取必需资产 `PclPatcher.Gui.Net48.exe.sha256`，
  再下载 `PclPatcher.Gui.Net48.exe`。HTTPS 重定向逐跳复核（最多 6 跳），回环测试传输之外
  不接受明文降级。包先写 LocalAppData 的 GUID `.part`，限制 128 MiB，拒绝空包、短读，
  下载字节的 SHA-256 和 PE 文件版本都匹配才进入暂存。缺 sidecar、404、坏哈希、错误版本
  或当前版本不旧于目标时均不替换。
- 暂存的新版单文件 GUI 作为 `--apply-update` 辅助进程启动：验证自身哈希，等待父 PID
  退出（上限 30 秒），把自身复制到目标目录的临时文件再验哈希，用 `File.Replace` 原子替换
  并保留 `.update-old`（非 NTFS 的移动回退失败会恢复），再次核对目标哈希，然后启动新版。
  新版立即退出或任一步异常时恢复本轮备份并尽量重新打开旧版；成功则删除备份，后台清理
  暂存。结果写 `%LOCALAPPDATA%\PclPatcher\update.log`，失败在主 GUI 红色状态和对话框可见。
- 校验值的信任来自 GitHub Release 的 TLS 发布渠道；SHA-256 保证下载内容与该发布声明一致，
  是本项目可自校验的完整性方案，不宣称是独立 Authenticode 代码签名。测试覆盖的
  `PCLPATCHER_UPDATE_TEST_BASE` 只在显式 `-p:PclPatcherUpdateTestHooks=true` 的独立
  构建中存在；正式构建不定义符号、忽略该环境变量，不随发布包分发测试版本。

#### 4.9.2 1.3.0 实测记录

- 构建：`pwsh .\build.ps1` 0 警告 0 错误。最终 `PclPatcher.exe` 38,290,489 字节，SHA-256
  `6d5400c788c8888638dad3ddb9bc11f844cf92ef8e75d638580df27c82437da5`；GUI
  40,169,984 字节，SHA-256
  `0c8fe09e4d7eb134ec28f55baf1d681145785eb7d043223acc2ec7d91f4e7078`。两者
  FileVersion `1.3.0.0`；正式 GUI 保留 `requireAdministrator`，二进制不含
  `PCLPATCHER_UPDATE_TEST_BASE` 字符串。
- 本地真实 GUI 端到端（隔离副本，普通权限，测试开关编译）：旧 `1.2.9.0` SHA-256
  `edff6b87bed55da874d8ed287c43554069e0615a028af0039cfb002e6e796cac`，新版 `1.3.0.0`
  测试二进制 `41b4ff150cfac69a30dacde7d888839ac36fa0eee886631f678c0b13d310c130`。
  Python 回环假 Release 提供 v1.3.0 JSON、exe 与正确 sidecar；实际 UIA 点击「检查更新」
  →「立即更新」。观察旧 PID 退出、暂存路径的辅助 PID、安装目标的新 PID；日志四阶段
  （prepared / helper started / apply start / apply success）齐全。最终目标哈希等于测试新版，
  重启 GUI 关于页显示 `v1.3.0`；`updates`、备份和安装目录临时文件清空。
- 负例一（sidecar 全零错误哈希）：下载两资产后报「更新包 SHA-256 与发布校验值不一致」；
  旧 PID 仍运行、安装目标仍为旧哈希、暂存无文件残留，关闭错误框后检查按钮再次可用。
- 负例二（缺 sidecar，HTTP 404）：报「获取更新校验值失败：GitHub 返回 HTTP 404」；旧
  PID 与旧哈希不变、无部分文件、错误框关闭后按钮可用。两负例都证明错误不会伪装成成功
  安装，也不会退出用户正在使用的旧 GUI。
- `scripts/publish_release.ps1` 已生成并上传 `PclPatcher.exe.sha256`、
  `PclPatcher.Gui.Net48.exe.sha256` 和 `SHA256SUMS.txt`（两空格分隔）；发布前复核 sidecar
  内容与产物哈希，`-SkipBuild` 也检查两个 exe 的 FileVersion。1.2.1 及更早版本没有
  `SelfUpdater`，必须手动安装一次 1.3.0；本地 1.2.9 仿真不代表旧正式版可远程升级。
- 发布后复核：GitHub Release `v1.3.0` 为 Latest、非 draft/prerelease，5 个资产的大小与
  API `digest` 均与本地 `dist` 一致；匿名 `curl` 重新下载 5 个资产逐一哈希相等。已将
  匿名下载的正式 GUI 安装到 `D:\SingleFiles\PclPatcher.Gui.Net48.exe`，实际哈希
  `0c8fe09e…f4e7078`、FileVersion `1.3.0.0`。在 .NET Framework 4.8 下对这份正式文件
  实测 `Check("1.1.2"/"1.2.0"/"1.2.1")` 均为 `NewerVersion/latest=1.3.0/tag=v1.3.0`，
  当前 `1.3.0` 为 `UpToDate`。无测试环境变量调用正式 `PrepareUpdate`，真实下载约 4 秒，
  产物 40,169,984 字节且暂存实际哈希 `0c8fe09e…f4e7078` 等于正式发布 GUI；验证后清掉暂存。
  真实发布包验证了检查与下载/校验；实际替换与重启由隔离测试二进制端到端验证。

## 5. 社区版（PCL CE）

`PCL-Community/PCL-CE` 的每个 Release 都带成品资产
（`PCL2_CE_Release_x64.exe` / `ARM64` + 签名），历史版本比正式版好取。
2.15.1（2026-10-20）同样在中国大陆禁用 MC 安装（#3673）。

## 6. 复现

```powershell
$py = 'python'   # 或本机任意 Python 3.8+ 解释器的完整路径

# 下载并解包（默认 2.99.0.0 / main / 2.14.0.0 三个快照）
& $py .\scripts\fetch_pcl_versions.py
& $py .\scripts\extract_pcl_versions.py

# 按提交取任意版本
& $py .\scripts\fetch_pcl_versions.py 93ede5d9e638c99fcec853a9ba1eecd91ceee7f5

# 核对指纹与补丁探测
.\dist\PclPatcher.exe .\.versions\2.99.0.0\'Plain Craft Launcher 2.exe' --dry-run --force --fingerprints

# 快照版：确认渠道与匹配方式（exact / structural）
.\dist\PclPatcher.exe "$env:USERPROFILE\Downloads\Plain Craft Launcher 2.exe" --identify   # 换成快照版安装包的实际路径

# 未来版本：打印 profile 条目，并写入外部 profile 文件（GUI 也会跟随）
.\dist\PclPatcher.exe "新的 PCL.exe" --adopt --save

# 一键：识别 → 试运行 → 原地补丁（-Adopt 时先收录）
pwsh .\scripts\adapt_new_pcl.ps1 "新的 PCL.exe" -DryRun
```
