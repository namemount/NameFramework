# NameFramework

## 游戏存档

游戏启动时初始化一次，框架就会每 30 秒自动保存有改动的数据，进入后台和退出时也会尝试保存。无需手动挂载 `AutoSave`。

**想先试试？** 在本仓库的空场景里，给空物体挂上 `SaveExample`。运行后点击 `+100`，等 `Pending` 变为 `False`，再重新运行，看看金币是否保留。

### 1. 定义要保存的数据

新建 `Progress.cs`。每种存档都要有唯一的 `SaveKey`，改名后就读不到原来的记录了。

```csharp
using NameFramework.Save;
using UnityEngine;

[System.Serializable, SaveKey("mygame.progress")]
public sealed class Progress : SaveData
{
    [SerializeField] private int coin;

    public int Coin
    {
        get => coin;
        set => SetField(ref coin, value);
    }
}
```

### 2. 读取和修改金币

在游戏入口脚本顶部加上 `using NameFramework.Save;`，在 `Awake()` 中初始化一次。

```csharp
SaveManager.Init(new PlayerPrefsStorage());
```

发放金币时，读取并修改存档即可。

```csharp
var progress = SaveManager.Load<Progress>(); // 没有存档时会创建默认数据
progress.Coin += 100; // SetField 会记录修改，等待自动保存
SaveManager.Save<Progress>(); // 可选，重要奖励建议立即保存
```

### 3. 调整自动保存（可选）

按需替换上面的 `Init`，只选一种。

```csharp
// 每 60 秒保存一次，间隔最短为 1 秒
SaveManager.Init(new PlayerPrefsStorage(), autoSaveInterval: 60f);

// 关闭自动保存，由你决定何时保存
SaveManager.Init(new PlayerPrefsStorage(), autoSave: false);
```

### 常用操作

| 操作 | 代码 |
| --- | --- |
| 检查是否已有存档 | `SaveManager.Has<Progress>()` |
| 保存所有修改 | `SaveManager.SaveAll()` |
| 删除存档，之后需重新加载 | `SaveManager.Delete<Progress>()` |
| 保存并关闭存档系统 | `SaveManager.Shutdown()` |
| 放弃未保存的修改并关闭 | `SaveManager.Shutdown(false)` |
