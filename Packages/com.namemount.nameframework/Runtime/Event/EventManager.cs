using System;
using System.Collections.Generic;
using UnityEngine;

namespace NameFramework.Event
{
    public static class EventManager
    {
        private static readonly Dictionary<Type, Delegate> _events = new Dictionary<Type, Delegate>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => _events.Clear();

        public static void Register<T>(Action<T> listener)
        {
            if (listener == null) throw new ArgumentNullException(nameof(listener));
            _events.TryGetValue(typeof(T), out Delegate current);
            _events[typeof(T)] = (Action<T>)current + listener;
        }

        // 传入 this，脚本销毁时自动解绑。
        public static void Register<T>(Action<T> listener, MonoBehaviour owner)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            System.Threading.CancellationToken token = owner.destroyCancellationToken;
            Register(listener);
            token.Register(() => Unregister(listener));
        }

        public static void Unregister<T>(Action<T> listener)
        {
            if (!_events.TryGetValue(typeof(T), out Delegate current)) return;
            Action<T> remaining = (Action<T>)current - listener;
            if (remaining == null) _events.Remove(typeof(T));
            else _events[typeof(T)] = remaining;
        }

        public static void Send<T>(T message)
        {
            if (_events.TryGetValue(typeof(T), out Delegate current))
                ((Action<T>)current)(message);
        }
    }
}
