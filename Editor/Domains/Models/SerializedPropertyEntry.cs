using System;

#nullable enable

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class SerializedPropertyEntry
    {
        /// <summary>
        /// Full property path that FindProperty and the property setters accept
        /// (e.g. "m_SceneBindings.Array.data[0].value").
        /// </summary>
        public string path;

        /// <summary>
        /// Name of the SerializedPropertyType (e.g. "Float", "ObjectReference", "Generic").
        /// </summary>
        public string type;

        /// <summary>
        /// Value in the string format that the property setters accept.
        /// </summary>
        public string value;

        /// <summary>
        /// For an object reference, what it points to (e.g. "Canvas/Button (UnityEngine.UI.Image)"), or "Missing" when
        /// it is set but its target no longer exists. Unity writes an empty string otherwise; Core omits it.
        /// </summary>
        public string? reference;

        public SerializedPropertyEntry(string path, string type, string value, string? reference = null)
        {
            this.path = path;
            this.type = type;
            this.value = value;
            this.reference = reference;
        }
    }
}
