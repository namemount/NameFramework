# NameFramework

以下接口在 Unity 主线程调用，无需挂载管理器。

## GameObject 对象池

通过预制体引用区分对象池，同名预制体互不影响。可以直接拖入预制体，也可以用 ResourceManager 加载后传入。

```csharp
using NameFramework.Pool;
using UnityEngine;

public class Shooter : MonoBehaviour
{
    public GameObject BulletPrefab;

    private void Start() => PoolManager.Preload(BulletPrefab, 20);

    public void Fire()
    {
        GameObject bullet = PoolManager.Get(BulletPrefab, transform.position, transform.rotation);
        PoolManager.Release(bullet, 3f);
    }
}
```

- `Get(prefab)` 取出实例，`Get(prefab, parent)` 使用预制体的局部位置和旋转。显式传入位置和旋转时使用世界坐标，最后可再传父节点。
- `Release(obj)` 立即回收。延迟回收使用游戏时间，暂停时倒计时也暂停。子弹提前命中可以立即回收，旧倒计时不会影响下次取用。
- `Preload(prefab, count)` 将空闲数量补到指定值。建议预加载前配置 `MaxCacheCount`，默认每种预制体缓存 100 个，超出的对象在回收时销毁。使用中的数量不限。
- `Clear(prefab)` 和 `ClearAll()` 只清理空闲实例，已借出的仍可正常回收。管理器和缓存随所在场景卸载。

对象池会设置位置、旋转和缩放，然后激活实例。血量、刚体速度等业务状态请自行在 OnEnable 或 OnDisable 重置。借出的实例请用 Release 回收，直接 Destroy 会让借出记录保留到场景卸载。单独调用 SetActive(false) 只会隐藏实例。

## 事件

事件按名称区分，支持 0～3 个参数。用 AddListener、Trigger、RemoveListener 替代旧版 Register、Send、Unregister。监听需要手动移除，建议在组件启用和禁用时配对处理。

```csharp
using NameFramework.Event;
using UnityEngine;

public class PlayerUI : MonoBehaviour
{
    private void OnEnable() => EventManager.AddListener<int>("CoinChanged", ShowCoins);
    private void OnDisable() => EventManager.RemoveListener<int>("CoinChanged", ShowCoins);
    private void ShowCoins(int coins) => Debug.Log(coins);
}
```

在其他脚本中触发事件，同样传 int 的不同事件互不影响。

```csharp
EventManager.Trigger("GameStart");
EventManager.Trigger("CoinChanged", 100);
EventManager.Trigger("DiamondChanged", 50);
EventManager.Trigger("PlayerDead", 1, "怪物击杀");
EventManager.Trigger("ItemAdded", 1, "药水", 3);
```

多参数监听写作 `EventManager.AddListener<int, string>("PlayerDead", OnPlayerDead)`。同名事件的参数数量、顺序和类型必须一致，否则抛出包含事件名的 InvalidOperationException。没有监听时触发无效果。

监听按添加顺序同步执行。重复添加会重复调用，RemoveListener 每次移除一次。移除最后一个监听后会自动清理该名称。用 `EventManager.Clear("GameStart")` 清空指定事件，或用 `EventManager.Clear()` 清空全部事件。

## 资源

```csharp
using NameFramework.Resource;
using UnityEngine;

// 对应 Resources/NameFrameworkExample.txt
TextAsset text = ResourceManager.Load<TextAsset>("NameFrameworkExample");
ResourceManager.LoadAsync<TextAsset>("NameFrameworkExample", asset => Debug.Log(asset));
ResourceManager.Release("NameFrameworkExample");
ResourceManager.Clear();
```

路径相对 Resources，不带扩展名。找不到返回 null。命中缓存时立即回调。Release 移除该路径所有类型的缓存，Clear 清空全部缓存。两者都不会强制卸载资源或取消已发起的回调。

## 音频

在运行时调用。首次播放自动创建跨场景对象，场景中需有 AudioListener（通常在主相机上）。按名称播放走 ResourceManager，路径不带扩展名。找不到资源时忽略请求，当前音乐继续播放。

```csharp
using NameFramework.Audio;

AudioManager.PlayMusic("Main"); // Resources/Audio/Music/Main
AudioManager.PlaySound("Coin"); // Resources/Audio/Sound/Coin
AudioManager.PlaySound("Hurt", AudioPriority.High, 0.8f);

AudioManager.MusicVolume = 0.6f;
AudioManager.SoundVolume = 0.5f; // Hurt 的实际音量变为 0.4
AudioManager.MusicMute = false;
AudioManager.SoundMute = false;
```

也可以直接把名称换成 AudioClip。音乐独立循环，同曲重复调用保持当前位置和暂停状态。用 PauseMusic() 暂停、ResumeMusic() 继续、StopMusic() 停止。StopAllSounds() 只停音效。两组音量均为 0～1，默认 1，静音默认关闭。设置立即生效，存档由业务层负责。

音效通道按需创建，播放结束后复用。同一片段每帧最多播一次。MaxSoundCount 默认 16，设为 0 停用音效。优先级从低到高为 Low、Normal（默认）、High、Critical。满员时只有更高优先级能抢占，先替换最低档中最早播放的音效。调低上限时先回收空闲通道，再按同样顺序停止超出的音效。

## 场景

```csharp
using NameFramework.Scene;

// 三种调用按需选一种
SceneLoader.Load("SampleScene");
SceneLoader.LoadAsync("SampleScene", value => UnityEngine.Debug.Log(value),
    () => UnityEngine.Debug.Log("加载完成"));
SceneLoader.Reload();
```

使用单场景切换，场景需在 Build Settings 中启用。返回 true 表示已发起，场景无效或 IsLoading 为 true 时返回 false。异步进度为 0 到 1，完成后旧场景的对象可能已销毁。

在开发工程中把 ModulesExample 挂到空物体上，运行后查看 Console 中的 NameFramework 消息。组件菜单「异步加载示例场景」会切换到 SampleScene。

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
