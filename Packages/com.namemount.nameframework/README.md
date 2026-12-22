# NameFramework

## 存档模块

在 Unity 主线程使用。启动时调用一次 `SaveManager.Init(new PlayerPrefsStorage())`，或在支持文件替换的平台使用 `new FileStorage()`。切换后端不会自动迁移旧数据。

```csharp
using NameFramework.Save;
using UnityEngine;

[System.Serializable, SaveKey("mygame.progress")]
public sealed class Progress : SaveData
{
    [SerializeField] private int coin;
    public int Coin { get => coin; set => SetField(ref coin, value); }
}
```

```csharp
var data = SaveManager.Load<Progress>();
data.Coin += 100;
SaveManager.Save<Progress>(); // 关键操作立即写入
```

- 将 AutoSave 挂到一个常驻对象，默认每 30 秒、暂停、禁用和退出时保存修改。强制结束可能丢失未写入的进度。
- 每种类型一个缓存实例。普通可序列化类修改字段后调用 MarkDirty<T>()。列表内部修改后可在子类中调用 NotifyChanged()。JsonUtility 只保存支持的字段。
- Has<T>() 检查持久化数据。Delete<T>() 清除记录和缓存，之后重新 Load<T>()。Shutdown() 保存后释放缓存。
- 使用稳定、唯一的 Key。文件模式支持 1–120 位英文字母、数字、点、下划线和连字符。默认存放在 Application.persistentDataPath/NameFramework/save_键名.json。覆盖时用 File.Replace 保留上一版 .bak，需手动恢复。删除时也会清除备份。
- 保存失败会保留脏标记，SaveAll 汇总异常。读取失败时请先检查原文件。没有加密、结构校验或版本迁移。

## 开发工程

在空场景中给空对象添加 Assets/Examples/Save 下的 SaveExample，运行后点击 +100 和 Save now。重新运行检查金币，Reset sample 只清除示例记录。EditMode 测试位于 Assets/Tests/Save。
