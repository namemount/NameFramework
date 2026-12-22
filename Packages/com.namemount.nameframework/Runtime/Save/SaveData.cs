using System;
using System.Collections.Generic;

namespace NameFramework.Save
{
    // 需要自动标脏的数据类继承此基类，并在属性的 set 中调用 SetField。
    [Serializable]
    public abstract class SaveData
    {
        // 回调只在运行时由 SaveManager 绑定，不写入存档。
        [NonSerialized] internal Action Changed;

        // 列表增删等原地修改不会经过属性赋值，需要在修改后主动调用此方法。
        protected void NotifyChanged() => Changed?.Invoke();

        // ref 允许直接修改调用方的字段。值相同时跳过通知，返回值表示是否发生变化。
        protected bool SetField<T>(ref T field, T value)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            NotifyChanged();
            return true;
        }
    }
}
