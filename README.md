# NameFramework

NameMount 开发的模块化 Unity 游戏框架。仓库根目录是可打开的 Unity 开发工程，可复用代码放在嵌入式 UPM 包中。现有存档、事件、资源加载、场景切换、音频和 GameObject 对象池六个模块。

## 新对话从这里开始

1. 先读本页，在仓库根目录执行 `git status -sb` 和 `git log -1 --oneline`，确认本地改动和最近提交。下文进度是快照，以当前工作区为准。
2. 按下表打开与任务相关的文件。只有引用关系或报错需要时再扩大范围。通常无需扫描整个项目、生成的工程文件或 `Library/`。
3. 如果继续上次进度，先完成下方的 **Unity 验证**。如果已有新的任务，直接从相应入口开始。

### 进度快照

- 第 01–04 阶段已完成工程初始化、Git 管理、嵌入式包识别和程序集配置。
- 存档模块已改为单文件 JSON，示例展示金币和音乐设置。
- 独立 Unity 2022.3.62f3c1 工程通过 9 项测试，示例已编译，尚未手动验证界面。
- `ProjectSettings/ProjectSettings.asset` 在开发存档模块前已有本地修改。该改动未纳入存档模块提交。
- 后续计划是验证示例、发布 GitHub 仓库、在第二个 Unity 项目中通过 UPM 安装并验证版本更新。记录时未配置远程仓库，包版本 0.1.0 不代表已发布。

## 按任务找代码

| 要做的事 | 优先阅读 |
| --- | --- |
| 预加载、复用和回收 GameObject | [PoolManager.cs](Packages/com.namemount.nameframework/Runtime/Pool/PoolManager.cs) · [示例](Assets/Examples/Modules/PoolExample.cs) · [测试](Assets/Tests/Modules/PoolTests.cs) |
| 事件注册、发送和注销 | [EventManager.cs](Packages/com.namemount.nameframework/Runtime/Event/EventManager.cs) |
| Resources 加载和缓存 | [ResourceManager.cs](Packages/com.namemount.nameframework/Runtime/Resource/ResourceManager.cs) |
| 音乐和音效 | [AudioManager.cs](Packages/com.namemount.nameframework/Runtime/Audio/AudioManager.cs) · [示例](Assets/Examples/Modules/AudioExample.cs) · [测试](Assets/Tests/Modules/AudioTests.cs) |
| 场景切换和重载 | [SceneLoader.cs](Packages/com.namemount.nameframework/Runtime/Scene/SceneLoader.cs) |
| 运行三个模块的示例和测试 | [ModulesExample.cs](Assets/Examples/Modules/ModulesExample.cs) · [ModuleTests.cs](Assets/Tests/Modules/ModuleTests.cs) |
| 查看接入示例、了解 API | [包内使用说明](Packages/com.namemount.nameframework/README.md) · [可运行示例](Assets/Examples/Save/SaveExample.cs) |
| 修改读写、缓存、批量保存或删除 | [SaveManager.cs](Packages/com.namemount.nameframework/Runtime/Save/SaveManager.cs) |
| 了解自动标脏 | [SaveData.cs](Packages/com.namemount.nameframework/Runtime/Save/SaveData.cs) |
| 调整保存间隔或暂停、退出行为 | [AutoSave.cs](Packages/com.namemount.nameframework/Runtime/Save/AutoSave.cs) |
| 文件写入及备份恢复 | [SaveFile.cs](Packages/com.namemount.nameframework/Runtime/Save/SaveFile.cs) |
| 验证回归、补测试 | [SaveTests.cs](Assets/Tests/Save/SaveTests.cs) · [测试程序集](Assets/Tests/Save/NameFramework.Save.Tests.asmdef) |
| 调整包版本或程序集依赖 | [package.json](Packages/com.namemount.nameframework/package.json) · [Runtime](Packages/com.namemount.nameframework/Runtime/NameFramework.Runtime.asmdef) · [Editor](Packages/com.namemount.nameframework/Editor/NameFramework.Editor.asmdef) |

## 工程约定

- 本机路径为 `D:\Project\NameFramework`。使用 Unity Hub 打开仓库根目录，编辑器版本见 [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt)，当前为 `2022.3.62f3c1`。
- 包标识为 `com.namemount.nameframework`。新模块放入包的 `Runtime/<模块名>/`，命名空间使用 `NameFramework.<模块名>`。目前各模块共用 Runtime 程序集。
- Editor 程序集仅在编辑器中使用，可以引用 Runtime。Runtime 不依赖 UnityEditor、示例或具体游戏类型。示例放在 `Assets/Examples/`，测试放在 `Assets/Tests/`。
- 新增 Unity 资源时保留配套的 `.meta` 和原有 GUID。项目使用 UGit，默认由开发者操作提交和推送，明确委托时按指定范围执行。不要将生成目录或无关改动一起提交。
- 开发交流使用中文，按小步骤解释关键设计。代码和文件直接在工程中创建，注释重点说明原因。功能、测试状态或发布方式改变后，同步更新本页，具体 API 示例维护在包内说明。

## 存档模块的关键行为

主线程首次访问时自动加载 `Application.persistentDataPath/NameFramework/save.json`。类名作为节点名，按需反序列化，默认实例自动标脏。使用 Newtonsoft.Json，不迁移旧存档。

`SaveAll()` 只重新序列化脏对象，保留未加载节点，一次替换整个文件。整批成功才清除标记。覆盖依赖平台支持 `File.Replace`。主文件缺失或结构损坏时尝试自动恢复上一版备份。

## Unity 验证

对象池在 Unity 2022.3.62f3c1 的 PlayMode 通过 PoolTests 的 4 项测试。试用时把 PoolExample 挂到场景物体，指定 Prefab，进入播放模式后使用组件菜单「生成并在两秒后回收」。

按名称分发的事件中心已在 Unity 2022.3.62f3c1 的 PlayMode 通过 EventTests 的 3 项测试。资源和场景的 2 项测试在此前单独验证过。复测时保留 Build Settings 中的 SampleScene。

音频已在同版本 PlayMode 通过 AudioTests 的 4 项测试。测试使用内存中的静音片段，未验证实际听感。试听时将 AudioExample 挂到场景物体，拖入音乐和金币音效，运行后用组件菜单播放音效。也可按[包内说明](Packages/com.namemount.nameframework/README.md#音频)准备 Main、Coin 和 Hurt 资源。仓库不附音频素材。

存档单独按以下步骤验证。

1. 在 Window → General → Test Runner → EditMode 运行 NameFramework.Tests，预期 9 项通过。AutoSaveTests 会进入播放模式验证定时保存。
2. 在空场景挂载 SaveExample。点击 Save now 保存默认值，再点击 +100 和 Music，观察 Pending 变为 True，等待 30 秒确认自动保存。
3. 重启后核对金币和音乐设置。点击 Reset coins 和 Save now，再次重启，确认金币归零且音乐设置保留。
