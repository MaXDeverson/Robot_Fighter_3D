using System.Text;
using UnityEngine;

namespace Game.SaveSystem
{
    /// <summary>
    /// UTF-8 JSON through Unity's <see cref="JsonUtility"/>: public and [SerializeField] fields, nested classes marked
    /// [Serializable]. No dictionaries, properties or polymorphic fields.
    /// </summary>
    public class JsonUtilitySerializer : IDataSerializer
    {
        public byte[] Serialize<T>(T data) where T : ISavableData
        {
            return Encoding.UTF8.GetBytes(JsonUtility.ToJson(data));
        }

        public T Deserialize<T>(byte[] data) where T : ISavableData
        {
            return JsonUtility.FromJson<T>(Encoding.UTF8.GetString(data));
        }
    }
}
