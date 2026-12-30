# NameFramework

## 游戏存档

在 Unity 主线程首次调用存档 API 时自动读取 `Application.persistentDataPath/NameFramework/save.json`。运行时自动创建跨场景的 AutoSave，每 30 秒以及进入后台、退出或禁用时尝试保存。

### 在 Unity 中编辑测试存档

停止运行后打开 **NameFramework → 存档编辑器**。窗口与游戏共用同一个 `save.json`。如果主文件缺失或损坏，打开或刷新时会先尝试恢复有效备份。

1. 没有存档时，点击「新建存档」直接写入默认值。窗口自动查找游戏脚本中有公共无参构造函数的非抽象、非开放泛型 `SaveData` 子类。
2. 已有文件时，选择数据类，修改数值、文字或开关。例如将 `ExampleProgress` 的 `Coin` 改为 999。嵌套对象和列表可以展开，增减列表元素或字典键、修改空值时可切换「编辑 JSON」。
3. 新增数据类后，点击「补充默认数据」添加缺少的节点。点击「保存存档」写入文件，或选择「放弃修改并刷新」重新读取。

进入 Play Mode 会放弃未保存的草稿并锁定窗口，停止运行后刷新。编辑期间文件被外部修改时，保存会被拒绝，请先保留需要的修改再刷新。

### 定义数据

每个继承 SaveData 的类使用短类名作为 JSON 节点名。不同命名空间也应避免重名，重命名后不会自动迁移。Newtonsoft.Json 默认保存公共字段和可读属性，私有字段可用 `[JsonProperty]`，无需保存的公开属性用 `[JsonIgnore]`。

```csharp
using NameFramework.Save;

public sealed class Progress : SaveData
{
    private int _coin;
    public int Coin { get => _coin; set => SetField(ref _coin, value); }
}

public sealed class Settings : SaveData
{
    public bool Music = true;
}
```

### 读取和保存

```csharp
Progress progress = SaveManager.Load<Progress>();
progress.Coin += 100; // SetField 在值改变时标脏

Settings settings = SaveManager.Load<Settings>();
settings.Music = false;
SaveManager.MarkDirty<Settings>(); // 公共字段或集合原地修改后手动标脏
SaveManager.SaveAll(); // 两个节点一次写入
```

重复加载返回缓存实例。新建的默认数据自动标脏。数据类内部也可以调用受保护的 `MarkDirty()`。保存失败会抛出异常，保留待保存标记供重试。

| 操作 | API |
| --- | --- |
| 查询已保存节点 | `SaveManager.Has<Progress>()` |
| 查询待保存状态 | `SaveManager.IsDirty<Progress>()` |
| 立即写入已加载的指定对象 | `SaveManager.Save<Progress>()` |
| 删除单个节点并解绑旧引用 | `SaveManager.Delete<Progress>()` |
| 删除整个存档及备份、临时文件 | `SaveManager.DeleteAll()` |
| 保存并释放缓存，下次访问重新读取 | `SaveManager.Shutdown()` |
| 放弃待保存修改并释放缓存 | `SaveManager.Shutdown(false)` |

删除或关闭后应重新加载对象。覆盖时使用同目录临时文件和 `File.Replace`，上一版保留为 `save.json.bak`。主文件缺失或 JSON 结构损坏时尝试恢复备份。无有效副本且存在损坏文件时抛出异常。单节点删除后上一版备份仍可能包含该节点。
