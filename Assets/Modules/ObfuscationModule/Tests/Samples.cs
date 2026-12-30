using System;
using System.Collections.Generic;
using Sirenix.Serialization;
using UnityEngine;

// Classes the tests look at through reflection (callbacks) and through dnlib (rename policy). Never instantiated.
namespace Game.Obfuscation.Tests
{
    internal class CallbackReceiverBase : MonoBehaviour
    {
        public void OnBaseClicked() { }
    }

    internal class CallbackReceiver : CallbackReceiverBase
    {
        public void OnClicked() { }

        private void AnimationHit(string key) { }
    }

    internal class OtherComponent : MonoBehaviour
    {
        public void AnimationHit() { }
    }

    internal static class Outer
    {
        internal class NestedReceiver : MonoBehaviour
        {
            public void OnNestedClicked() { }
        }
    }

    internal enum SampleEnum
    {
        First,
        Second,
    }

    [Serializable]
    internal class SerializableBase
    {
        public int BaseValue;
    }

    // No [Serializable] of its own, like a class someone forgot to mark.
    internal class SubclassOfSerializable : SerializableBase
    {
        public int PublicValue;
        public static int StaticValue;

        [SerializeField] private int _serialized;
        private int _notSerialized;
    }

    internal class GrandchildOfSerializable : SubclassOfSerializable
    {
    }

    internal class OdinHolder
    {
        [OdinSerialize] private List<int> _odinField = new List<int>();
        private int _plainField;

        [OdinSerialize] public int OdinProperty { get; set; }
        public int PlainProperty { get; set; }
    }

    internal class Unrelated
    {
        [SerializeField] private int _serialized;
    }

    // Save data as the game writes it: top-level classes without [Serializable], read and written by JsonUtility.
    internal class SampleSaveData : Game.SaveSystem.ISavableData
    {
        public int Coins;
        public List<SampleSaveEntry> Entries = new List<SampleSaveEntry>();
        public static int StaticValue;

        [SerializeField] private int _serialized;
        private int _notSerialized;
    }

    [Serializable]
    internal class SampleSaveEntry
    {
        public string Id;
    }

    // The interface comes from the base class.
    internal class DerivedSampleSaveData : SampleSaveData
    {
        public bool Extra;
    }
}
