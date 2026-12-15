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

        /// <summary>
        /// Creates an empty GameObject at the scene root (parentInstanceId 0) or under the parent. It gets a
        /// RectTransform when useRectTransform is true or the parent has one.
        /// </summary>
        CreateGameObjectResponse Create(string name, int parentInstanceId, int? siblingIndex, bool useRectTransform);
        void Delete(int instanceId);
        /// <summary>
        /// Changes only the values that are not null. parentInstanceId 0 moves the GameObject to the scene root;
        /// a parent that is not found is ignored.
        /// </summary>
        void Modify(int instanceId, string name, bool? activeSelf, string tag, int? layer, int? parentInstanceId,
            int? siblingIndex, bool worldPositionStays);
        /// <summary>
        /// Duplicates the GameObject like Edit &gt; Duplicate, keeping prefab links, and renames the copy when name
        /// is not empty. One Undo reverts both.
        /// </summary>
        DuplicateGameObjectResponse Duplicate(int instanceId, string name);
    }
}
