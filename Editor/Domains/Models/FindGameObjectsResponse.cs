using System;
using System.Collections.Generic;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class FindGameObjectsResponse
    {
        /// <summary>
        /// The number of every match, including the ones left out by maxResults.
        /// </summary>
        public int totalCount;

        public List<GameObjectSearchResult> gameObjects;

        public FindGameObjectsResponse(int totalCount, List<GameObjectSearchResult> gameObjects)
        {
            this.totalCount = totalCount;
            this.gameObjects = gameObjects;
        }
    }
}
