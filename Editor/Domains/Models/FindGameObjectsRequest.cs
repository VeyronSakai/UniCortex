using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class FindGameObjectsRequest
    {
        public string query;

        /// <summary>
        /// Searches only the descendants of this GameObject. Null searches every loaded scene.
        /// </summary>
        public int? parentInstanceId;

        /// <summary>
        /// The most matches to return. Null returns every match.
        /// </summary>
        public int? maxResults;

        /// <summary>
        /// Whether to list the components of each match. Null lists them.
        /// </summary>
        public bool? includeComponents;
    }
}
