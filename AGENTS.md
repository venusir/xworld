# AGENTS.md — XWorld 工程规范

> **收件人：所有在本仓工作的编码 agent（DSH / Claude Code / Codex / Cursor…）。本文是规则的唯一真相。**
> `CLAUDE.md` 只是兼容入口，不再持有规则正文——新增或修改规则一律写进本文件。
> 指令优先级：系统 / 开发者 / 用户 > 本文件 > 更具体目录下的 `AGENTS.md`。本文件不覆盖前三者。
> **写法约束：规则只写「可判定的命令」或「可复查的事实」；不写会随开发增长的量（例数、成员数、行数），抄进来必然过期。**
> **插件通用规范**：可移植判据在 `Assets/XWorld/Documentation~/UnityConventions.md`（Unity 插件 / UPM 包开发模板，自 XFramework 复制而来）；本文件只写本项目的事实、覆盖与槽位填充，两者冲突以本文件为准。

## 0. 速读：开工前只做三件事

1. **读**：`Assets/XWorld/README.md`（包级入口）→ `Assets/XWorld/Documentation~/index.md`（离线文档索引）→ 目标模块的 `Runtime/<模块>/README.md`（用法、已知限制、设计取舍）；需要本仓工程事实时再看仓库根 `README.md`。
2. **计划**：编码前先给方案与**原子提交拆分**（每个提交一条可执行的验证命令），获用户确认后再动手。计划批准即授权本阶段的全部提交，两类例外见 §10。
3. **验证**：结构门禁 `pwsh -File Tools/check-package.ps1`（清单 / 程序集 / `.meta` / 行尾 / 包内链接 / 示例登记）；编译与测试用 `pwsh -File Tools/run-tests.ps1 -ProjectPath .`——batchmode 打开本仓工程，命令与前提见 §9。

三件不要做：不自动 `git push`；不擅自改公开 API / 破坏性变更；使用方文档不引用本仓维护向文件（§10 包边界）。

## 1. 项目定位

- 本仓是 **Unity 世界创建方案**，以 `com.venusy609.xworld` 供其他 Unity 工程引入，**不包含具体游戏内容**。底座是五个商业资产：**MapMagic 2**（程序化地形）、**Digger Pro**（地形挖洞 / 洞穴）、**MicroSplat**（地形着色）、**Enviro 3 – Sky and Weather**（天空 / 光照 / 天气）、**A\* Pathfinding Project Pro**（寻路图）。本仓提供它们之间的**编排层、数据契约与工程模板**，不重写这五个资产自身的能力。
- **仓库根是 Unity 工程，包在 `Assets/XWorld/`**：`package.json` 在 `Assets/XWorld/`；形态与 XFramework 一致（那边包在 `Assets/XFramework/`）。开发时直接用 Unity 打开仓库根即可编译、调试与跑测试；消费方安装地址必须带 `?path=Assets/XWorld`。
- 本文中**「包根」一律指 `Assets/XWorld/`**，「仓库根」指工程根；两者的区别见 §3。
- **不预设 GamePlay 架构**：实体模型、生命周期树、玩法骨架与状态管理方式由使用方决定；本仓只负责**世界创建**相关的编排——构建顺序、资产间的数据契约、失效与重建调度、时间与天气的同步。
- Unity：`package.json` 的 `unity` 字段是**最低版本**（6000.3）；开发 / 验证版本是另一件事，槽位见 §12。
- API 兼容级别 `.NET Standard 2.1`；序列化模式 Force Text（本仓 `ProjectSettings/EditorSettings.asset` 已设，消费方工程自理）。
- 运行时全部代码属于**单一 asmdef** `Venusy609.XWorld`；编辑器 `Venusy609.XWorld.Editor`；测试 `Venusy609.XWorld.Tests` / `Venusy609.XWorld.Editor.Tests`。
- 第三方依赖**不写进** `package.json` 的 `dependencies`（UPM 不支持 Git URL）：依赖版本的唯一真相是 `Assets/XWorld/README.md` 的「第三方依赖」表，消费方在 `Packages/manifest.json` 安装。**开发环境依赖 ≠ 包依赖**（判据：消费方不装它能否编译与运行）。
- 五个底座资产是**消费方自备的商业资产**：其代码与许可证不入本仓、不随包分发，版本要求记在「第三方依赖」表。对它们的引用只能出现在**可选程序集**里（§3）；没有这些资产的工程引用本包时，不得因此编译失败。

## 2. 总体原则

- **设计与编码原则**（原子化、避免臆测、单一职责 / 组合优于继承、不预设使用方架构）见 `Assets/XWorld/Documentation~/UnityConventions.md` §4。
- **性能与 GC**：本仓硬约束见 §5（同模板 §5）。
- **测试**：逻辑完成即写单元测试并给出验证方式；阶段收尾跑全量，门禁是「全量 0 失败」，**不写固定例数**。通用判据见模板 §9。
- **文档分层**：使用方文档（`Assets/XWorld/README.md`、`Assets/XWorld/Documentation~/`、模块 README）与维护向记录（本文件、仓库根 `README.md`、`Tools/`、CHANGELOG 的取舍说明）分开，一处只写一份真相；判据见模板 §10。
- **公开 API 基线**：模块出现后，Runtime 与 Editor 各一份基线（含非 sealed 类的 `protected` 扩展点）；公开面变了而基线没变即红——机器只说「变了」，判断归人。更新模式只写盘、永不给绿灯。见 §8。

## 3. 目录与程序集

**包根（`Assets/XWorld/`）的顶层**只放：`Runtime/`、`Editor/`、`Tests/`、`Samples~/`、`Documentation~/`、`README.md`、`CHANGELOG.md`、`LICENSE.md`、`Third Party Notices.md`、`package.json`。以下是包内资源，都需要 `.meta`。

**仓库根（包外，不入包）**：`Assets/`、`Packages/`、`ProjectSettings/`、`Tools/`、`AGENTS.md`、`CLAUDE.md` 与 `.editorconfig` / `.gitattributes` / `.gitignore` 这类点文件。这些文件不被 Unity 当作包内容，**不需要 `.meta`**；`Library/`、`Logs/`、`UserSettings/`、临时与构建产物由 `.gitignore` 排除。包内不放维护向文件（维护向内容一律留在仓库根）。

- `Runtime/<模块>/` + 命名空间 `Venusy609.XWorld.<模块>` + 中文 README（使用向）。新模块清单一节见模板 §13。
- **单一 asmdef 时 `internal` 不是编译边界**：模块之间不得引用彼此的 `Internal` 命名空间；跨模块共享设施抽独立模块并给公开面（测试与 Editor 经 `InternalsVisibleTo` 不受此限）。
- **可选 SDK 类型不出中立面**：第三方包类型只出现在各自的适配命名空间 / 目录（同模板 §3）。
- **底座资产的适配器是可选程序集**：一个资产一个程序集（`Runtime/Integrations/<资产>/`），默认不参与编译，启用方式（`defineConstraints` 开关、示例导入或独立包）写在该目录 README；适配器只做「资产 API ↔ 本仓契约」的转接，不在其中写业务编排。
- 测试：`Tests/Editor`、`Tests/Runtime` 各一个 asmdef（**每个 Tests 根一个，不按模块新建**），`optionalUnityReferences: ["TestAssemblies"]`。
- 示例：`Samples~/<名字>/`，且必须在 `package.json` 的 `samples` 数组登记（`displayName` / `description` / `path`）后才出现在 Package Manager 的 Samples 页签；**未登记的目录不显示但会随包分发**。示例不参与 Unity 常规编译，只许使用公开 API。
- `Documentation~/` 与 `Samples~/` 末尾的 `~` 让 Unity 不导入；这两棵树下**不需要 `.meta`**，`Tools/` 在仓库根、也不在 Unity 资源树里，同样不需要 `.meta`。
- 编辑器菜单路径统一 `Tools/XWorld/<功能>`；开发工具与示例导入菜单若不属于包，放仓库根 `Tools/`（维护脚本目录）。

## 4. 编码规范

- 通用判据（命名与缩写大小写、Allman / `#region` / using 排序、XML 注释与 cref 四个坑、默认 `internal` + `InternalsVisibleTo`）见模板 §4。
- 本仓补充：缩进 4 空格、行尾 LF 由 `.editorconfig` / `.gitattributes` 定，**判据是 `git ls-files --eol`，不是 `git status`**；公开成员必须有 `<summary>`，注释用中文。
- 本仓暂无命名与边界守卫测试（无分析器）；引入第一个模块时补上（§9 槽位）。编译器是 Unity 6000.4.5f1 自带的 Roslyn，`Tools/run-tests.ps1` 可给出编译错误。

## 5. 性能与 GC

- 同模板 §5：高频对象池化、每帧路径禁 LINQ / 闭包 / 字符串拼接、组件引用在 `Awake` 缓存、反射只允许在边界且必须缓存。
- 本仓额外：`Runtime/` 的每一帧路径改动要有可复现的测量（Profiler 截图或基准测试），不凭感觉说「更快」。

## 6. 异步

- 统一 **UniTask**（`Cysharp.Threading.Tasks`）；依赖按 §1 的方式由消费方 manifest 安装，不写进 `package.json`（同 XFramework 的先例）。
- 公开异步 API 必须带 `CancellationToken cancellationToken = default` 且**收尾**；`async void` 仅限 Unity 生命周期入口；`OperationCanceledException` 必须继续向上抛。
- 不用 `System.Threading.Tasks.Task`、不用协程（同模板 §6）。

## 7. 日志与异常

- 未初始化访问的默认语义是抛 `InvalidOperationException`，消息带 `[模块]` 前缀与修复提示；**豁免必须显式登记、不得扩张**。
- 写日志用模板 + 参数，不先插值（模板重载在档位未启用时不格式化）；日志门面自身**永不抛、永不记自身日志**。
- 预期内的失败用 Warning 或返回值，不用异常控流；参数防御用 `ArgumentNullException` / `ArgumentException`。

## 8. 公开 API 与兼容

- SemVer：破坏性改 `major`、源兼容新增 `minor`、修复 `patch`；包 `version` 与 `CHANGELOG.md` 同步，版本号只在 `package.json` 一处维护。
- 弃用分两级：先 `[Obsolete("... 请改用 Xxx")]` 报警告，跨至少一个 minor 再升 `error: true`；期间保留转发实现。
- 破坏性变更必须有迁移表（旧 → 新 + 代码示例），并与用户单独确认；**不随普通提交一起落库**。
- 给主接口加成员会破坏第三方实现——优先「可选能力接口 + `is` 探测」（同模板 §8.1）。
- 公开面基线**待建立**：第一个模块落地时按模板 §8 加基线测试与 `-UpdateApiBaseline` 开关，并在本节省位。

## 9. 测试与验证

两条通道，缺一不可：

1. **结构门禁（本仓已有，无需 Unity）**：

   ```powershell
   pwsh -File Tools/check-package.ps1
   ```

   检查：`package.json` 必填字段与 SemVer / `unity` 版本；asmdef 可解析且引用指向本包内的程序集；包内资源（除 `~` 目录与点开头条目）都有 `.meta` 且没有孤儿 `.meta`；已跟踪文本文件是 LF；`Assets/XWorld/README.md`、`Assets/XWorld/Documentation~/`、仓库根 `README.md` / `AGENTS.md` 的相对链接能落盘；`Samples~/` 下的示例已登记。非 0 退出即门禁红。

2. **编译与测试（本仓工程即宿主）**：

   ```powershell
   pwsh -File Tools/run-tests.ps1 -ProjectPath . [-Platform All|PlayMode|EditMode] [-Fixture <类名>] [-Filter <正则>]
   ```

   本仓根就是 Unity 工程：`Assets/XWorld` 被当作包导入，`Packages/manifest.json` 的 `testables` 已含 `com.venusy609.xworld`，测试随仓编译。验证其它宿主工程时才传 `-ProjectPath <工程>`，该工程需以 `file:` 指向 `Assets/XWorld` 并在 `testables` 登记本包。
   `-Fixture` 按类名精确匹配（内部用 `\.<类名>\.` 的转义点锚定）；`-Filter` 是 Unity 的正则语义，不是子串匹配。

- 门禁判据：全量 0 失败；不写固定例数。PlayMode 下所有用例共享一个 player 实例，**每个 fixture 必须复位它触碰的静态门面**。
- 新增回归先证明**改前必红**，否则无法区分「测试有效」与「测试恒真」。
- 报告区分**实测**与**推理**；未能解释的残留如实标注。

## 10. 工作流与提交

- **节奏**：需求（目标 / 非目标 / 可执行验收 / 约束）→ 设计（候选与取舍、影响面、回滚）→ 拆子任务（= 一个可独立验证的提交 + 验证命令）→ 实现 → 验证 → 核对文档 → 审查（自审 + 用户 review）→ 提交。见模板 §11.1。
- **需求评审**：发现需求本身有问题先反问并给证据与替代，不默默照做、不擅自改需求；执行时记「已知取舍」。
- **提交信息**：中文、Conventional Commits 精简版 `<type>(<scope>): <主题>` + 正文写「为什么 / 根因」与验证结果；不加 `Co-Authored-By` 等署名尾注；**不自动推送**；不 `amend` 已推送的提交。
- **提交前**用 `git status --short` 核未跟踪项——Unity 回写的 `.meta`（含目录级）漏 `git add` 没有任何机械信号。
- **CHANGELOG**：每个用户可见变更（功能 / 修复 / 行为变化）在 `CHANGELOG.md` 记一条——日期、改了什么、为什么（根因）、实测证据；破坏性变更进迁移表。
- **提交拆分与授权**：计划阶段定死原子提交边界与每个提交的验证命令；计划批准即授权本阶段全部提交，跑绿即提交，不逐次请示。**两类例外必须单独确认**：公开 API 变更、破坏性变更；需要用户裁定的设计取舍同样停下。
- **包边界**：使用方章节（`Assets/XWorld/README.md` 的安装 / 依赖 / 模块索引 / 测试、`Documentation~/`、模块 README、源码 XML 注释）不引用本仓维护向文件（`AGENTS.md`、`CLAUDE.md`、`Tools/`、CHANGELOG 的内部取舍说明）——要指路写成自足表述。仓库根 `README.md` 属于维护者向，允许引用 `AGENTS.md` 与 `Tools/` 的命令，但不要在那里展开规则正文。
- **规则存档**：讨论中产生可固化为长期约定的规则时，主动提示拟写入的文本，经用户确认后写入本文件；未确认不擅自修改。

## 11. 规则维护

- **本文件是项目规则唯一真相**；跨项目成立的插件开发判据的唯一真相是 `Assets/XWorld/Documentation~/UnityConventions.md`。本仓新增的可移植判据应同步进模板；模板改动不自动回灌本文件。
- **落点判断（写规则前先分四层）**：跨项目成立（删掉「本仓」后句子仍成立）→ `Assets/XWorld/Documentation~/UnityConventions.md`；只在本仓成立的包名 / 脚本 / 模块 / 门禁事实 → 本文件；执行顺序与命令细节 → 本文件 §0 / §9 / §10；一次性取舍与结论 → 模块 README 的「设计取舍」。
- 新增规则必须满足：可判定（有命令或测试）或可复查（有明确事实出处）。
- 规则去重：同一事实只写一处，其余小节引用。
- 规则变更若影响使用方行为，同步 `Assets/XWorld/README.md` / 模块 README；若只影响维护者，记进本文件。

## 12. 项目槽位（模板要求填写 / 核对的项）

| 槽位 | 当前值 |
|---|---|
| 包名 / 程序集名 | `com.venusy609.xworld` / `Venusy609.XWorld`（Editor、Tests 见 §1） |
| 最低 Unity 版本 | `6000.3`（`package.json` 的 `unity`） |
| 开发 / 验证 Unity 版本 | `6000.4.5f1`（`ProjectSettings/ProjectVersion.txt`）；本机另有 6000.3.0f1 |
| 渲染管线基线 | **URP**（与 6000.4.5f1 配套；MicroSplat / Enviro 3 的适配按此绑定） |
| 底座资产版本 | **待填**：MapMagic 2 / Digger Pro / MicroSplat / Enviro 3 / A\* Pathfinding Project Pro，宿主工程导入后记录到 `Assets/XWorld/README.md` 的「底座资产」表 |
| 结构门禁命令 | `pwsh -File Tools/check-package.ps1` |
| 测试命令 | `pwsh -File Tools/run-tests.ps1 -ProjectPath .`（本仓工程即宿主） |
| 公开 API 基线 | **待建立**（第一个模块落地时） |
| 模块清单 | `Assets/XWorld/README.md` 的「模块索引」（当前无模块） |
| 未初始化豁免表 | **待建立**（第一个静态门面出现时） |
| 日志分类清单 | **待建立**（日志模块出现时） |
| 文档目录与分层 | 仓库根 `README.md`（工程入口，维护者向）/ `Assets/XWorld/README.md`（使用方入口）/ `Assets/XWorld/Documentation~/`（离线文档）/ `AGENTS.md`（维护者规则）/ `Assets/XWorld/CHANGELOG.md`（变更流水） |
| 编辑器菜单前缀 | `Tools/XWorld/` |
| 示例登记 | `Assets/XWorld/package.json` 的 `samples`（当前未登记：`Samples~/Example` 只有说明文件） |
| 打包校验 | 发布前 `git ls-files` 与 `check-package.ps1` 双通道核对；`.meta` 必须随包 |
| 平台冒烟矩阵 | **待填**（尚无需要构建的平台代码） |
| 性能基准命令 | **待填**（尚无模块） |
| 发布 tag / 版本 | 由用户决定；tag 与 `package.json`、`CHANGELOG.md` 顶部同步 |
