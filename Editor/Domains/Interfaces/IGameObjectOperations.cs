using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Domains.Interfaces
{
    internal interface IGameObjectOperations
    {
        /// <summary>
        /// Finds GameObjects with the Hierarchy search syntax, only among the descendants of parentInstanceId when it
        /// is given. Returns at most maxResults matches with the number of every match.
        /// </summary>
        FindGameObjectsResponse Get(string query, int? parentInstanceId, int? maxResults, bool includeComponents);

        CreateGameObjectResponse Create(string name, int parentInstanceId, int? siblingIndex, bool useRectTransform);
        void Delete(int instanceId);
        void Modify(int instanceId, string name, bool? activeSelf, string tag, int? layer, int? parentInstanceId,
            int? siblingIndex, bool worldPositionStays);
        DuplicateGameObjectResponse Duplicate(int instanceId, string name);
    }
}
