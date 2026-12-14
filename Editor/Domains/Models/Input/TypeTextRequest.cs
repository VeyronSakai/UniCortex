using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class TypeTextRequest
    {
        /// <summary>
        /// Characters to type into the focused text field, e.g. "Hello" or "こんにちは".
        /// </summary>
        public string text;
    }
}
