using System;
using System.Collections.Generic;
using UnityEngine;

namespace NameFramework.Event
{
    public static class EventManager
    {
        private static readonly Dictionary<string, Delegate> _events = new Dictionary<string, Delegate>();

        public static void AddListener(string name, Action listener) => Add(name, listener);
        public static void AddListener<T>(string name, Action<T> listener) => Add(name, listener);
        public static void AddListener<T, U>(string name, Action<T, U> listener) => Add(name, listener);
        public static void AddListener<T, U, V>(string name, Action<T, U, V> listener) => Add(name, listener);

        public static void RemoveListener(string name, Action listener) => Remove(name, listener);
        public static void RemoveListener<T>(string name, Action<T> listener) => Remove(name, listener);
        public static void RemoveListener<T, U>(string name, Action<T, U> listener) => Remove(name, listener);
        public static void RemoveListener<T, U, V>(string name, Action<T, U, V> listener) => Remove(name, listener);

        public static void Trigger(string name) => Get<Action>(name)?.Invoke();
        public static void Trigger<T>(string name, T a) => Get<Action<T>>(name)?.Invoke(a);
        public static void Trigger<T, U>(string name, T a, U b) => Get<Action<T, U>>(name)?.Invoke(a, b);
        public static void Trigger<T, U, V>(string name, T a, U b, V c) => Get<Action<T, U, V>>(name)?.Invoke(a, b, c);

        public static void Clear(string name) => _events.Remove(name);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => _events.Clear();

        // 同名事件共用一组监听，参数个数和类型必须一致。
        private static T Get<T>(string name) where T : Delegate
        {
            if (!_events.TryGetValue(name, out Delegate current)) return null;
            if (current.GetType() != typeof(T))
                throw new InvalidOperationException($"事件「{name}」参数不匹配，已注册 {current.GetType()}，本次使用 {typeof(T)}。");
            return (T)current;
        }

        private static void Add<T>(string name, T listener) where T : Delegate
        {
            if (listener == null) throw new ArgumentNullException(nameof(listener));
            _events[name] = Delegate.Combine(Get<T>(name), listener);
        }

        private static void Remove<T>(string name, T listener) where T : Delegate
        {
            Delegate remaining = Delegate.Remove(Get<T>(name), listener);
            if (remaining == null) _events.Remove(name);
            else _events[name] = remaining;
        }
    }
}
