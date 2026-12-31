using NameFramework.Event;
using UnityEngine;

namespace NameFramework.Tests
{
    public sealed class TestListener : MonoBehaviour
    {
        public int Calls { get; private set; }

        private void OnEnable() => EventManager.AddListener("Start", OnStart);
        private void OnDisable() => EventManager.RemoveListener("Start", OnStart);
        private void OnStart() => Calls++;
    }
}
