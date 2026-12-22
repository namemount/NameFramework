# NameFramework

NameMount 开发的模块化 Unity 游戏框架。仓库根目录是可打开的 Unity 开发工程，可复用代码放在嵌入式 UPM 包中。当前第一个模块是 **NameFramework.Save**。

## 新对话从这里开始

1. 先读本页，在仓库根目录执行 `git status -sb` 和 `git log -1 --oneline`，确认本地改动和最近提交。下文进度是快照，以当前工作区为准。
2. 按下表打开与任务相关的文件。只有引用关系或报错需要时再扩大范围。通常无需扫描整个项目、生成的工程文件或 `Library/`。
3. 如果继续上次进度，先完成下方的 **Unity 验证**。如果已有新的任务，直接从相应入口开始。

### 进度快照

- 第 01–04 阶段已完成工程初始化、Git 管理、嵌入式包识别和程序集配置。
- 第 05 阶段已实现存档模块、中文注释、演示脚本和 7 个 EditMode 测试。
- 已使用本机 Unity 程序集独立编译运行时代码、演示和测试。已单独验证缓存、标脏、旧引用解绑、文件覆盖、备份及删除。已在独立 Unity 2022.3.62f3c1 临时工程通过全部 7 项测试，包括播放模式定时保存。示例场景尚未手动验证。
- `ProjectSettings/ProjectSettings.asset` 在开发存档模块前已有本地修改。该改动未纳入存档模块提交。
- 后续计划是验证示例、发布 GitHub 仓库、在第二个 Unity 项目中通过 UPM 安装并验证版本更新。记录时未配置远程仓库，包版本 0.1.0 不代表已发布。

## 按任务找代码

| 要做的事 | 优先阅读 |
| --- | --- |
| 查看接入示例、了解 API | [包内使用说明](Packages/com.namemount.nameframework/README.md) · [可运行示例](Assets/Examples/Save/SaveExample.cs) |
| 修改读写、缓存、批量保存或删除 | [SaveManager.cs](Packages/com.namemount.nameframework/Runtime/Save/SaveManager.cs) |
| 了解自动标脏、稳定键 | [SaveData.cs](Packages/com.namemount.nameframework/Runtime/Save/SaveData.cs) · [SaveKeyAttribute.cs](Packages/com.namemount.nameframework/Runtime/Save/SaveKeyAttribute.cs) |
| 调整保存间隔或暂停、退出行为 | [AutoSave.cs](Packages/com.namemount.nameframework/Runtime/Save/AutoSave.cs) |
| 接入其他存储方式 | [ISaveStorage.cs](Packages/com.namemount.nameframework/Runtime/Save/Storage/ISaveStorage.cs) · [PlayerPrefsStorage.cs](Packages/com.namemount.nameframework/Runtime/Save/Storage/PlayerPrefsStorage.cs) · [FileStorage.cs](Packages/com.namemount.nameframework/Runtime/Save/Storage/FileStorage.cs) |
| 验证回归、补测试 | [SaveTests.cs](Assets/Tests/Save/SaveTests.cs) · [测试程序集](Assets/Tests/Save/NameFramework.Save.Tests.asmdef) |
| 调整包版本或程序集依赖 | [package.json](Packages/com.namemount.nameframework/package.json) · [Runtime](Packages/com.namemount.nameframework/Runtime/NameFramework.Runtime.asmdef) · [Editor](Packages/com.namemount.nameframework/Editor/NameFramework.Editor.asmdef) |

## 工程约定

- 本机路径为 `D:\Project\NameFramework`。使用 Unity Hub 打开仓库根目录，编辑器版本见 [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt)，当前为 `2022.3.62f3c1`。
- 包标识为 `com.namemount.nameframework`。新模块放入包的 `Runtime/<模块名>/`，命名空间使用 `NameFramework.<模块名>`。目前各模块共用 Runtime 程序集。
- Editor 程序集仅在编辑器中使用，可以引用 Runtime。Runtime 不依赖 UnityEditor、示例或具体游戏类型。示例放在 `Assets/Examples/`，测试放在 `Assets/Tests/`。
- 新增 Unity 资源时保留配套的 `.meta` 和原有 GUID。项目使用 UGit，默认由开发者操作提交和推送，明确委托时按指定范围执行。不要将生成目录或无关改动一起提交。
- 开发交流使用中文，按小步骤解释关键设计。代码和文件直接在工程中创建，注释重点说明原因。功能、测试状态或发布方式改变后，同步更新本页，具体 API 示例维护在包内说明。

## 存档模块的关键行为

游戏启动时在主线程调用一次 `SaveManager.Init(...)`。演示脚本默认选择 PlayerPrefs。运行时默认自动创建跨场景的 `AutoSave`。可传入 `autoSaveInterval: 60f` 调整秒数，或用 `autoSave: false` 关闭。Shutdown 时自动清理。

1. **读取**　`Load<T>()` 按类型缓存对象。首次找不到记录才创建默认实例。`Has<T>()` 查询存储中的记录。每个数据类需要唯一、稳定的 `[SaveKey]`。
2. **修改**　继承 `SaveData` 并用 `SetField` 的属性会自动标脏。列表内部增删后调用 `NotifyChanged()`。普通可序列化类手动调用 `MarkDirty<T>()`。
3. **保存**　`Save<T>()` 立即写入已加载对象。`SaveAll()` 只处理脏数据，失败项保留标记，其余项继续写入，最后汇总异常。序列化使用 `JsonUtility`，私有存档字段需标注 `[SerializeField]`。
4. **重置**　`Delete<T>()` 同时删除记录、清除缓存并解绑旧回调。删除后重新加载，避免继续修改旧对象。`Shutdown()` 默认先保存再释放缓存。

文件后端使用 `Application.persistentDataPath/NameFramework/`，覆盖时依赖平台支持 `File.Replace`。上一版保留为 `.bak`，恢复需手动处理。切换后端不会迁移数据。当前没有加密、多槽位、版本迁移或完整的数据校验。

## Unity 验证

1. **自动化测试**　打开 `Window → General → Test Runner → EditMode`，运行 `NameFramework.Tests`，预期 7 项通过。AutoSaveTests 会自动进入播放模式验证定时保存和生命周期。覆盖缓存读写、删除解绑、重复键、无效输入、备份和部分写入失败。
2. **手动验证**　在空场景中新建空对象，挂载 `SaveExample`，进入播放模式后确认出现独立的 `[NameFramework] AutoSave`。当前只有演示脚本，没有预先挂好的专用示例场景。
3. 运行后点击 `+100`，观察 Pending 变为 True。保持运行，等到下一次定时保存（默认间隔 30 秒），确认变回 False。再退出并重新运行，核对金币。提前停止会触发禁用保存，不能单独证明定时器生效。
4. 再次增加金币，点击 `Save now` 检查立即保存。点击 `Reset sample` 并重启，确认示例金币回到 0。测试只操作示例键 `nameframework.sample.progress`。
