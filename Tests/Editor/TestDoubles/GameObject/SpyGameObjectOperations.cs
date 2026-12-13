using System;
using System.Collections.Generic;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Tests.TestDoubles
{
    internal sealed class SpyGameObjectOperations : IGameObjectOperations
    {
        public int GetCallCount { get; private set; }
        public string LastGetQuery { get; private set; }
        public int? LastGetParentInstanceId { get; private set; }
        public int? LastGetMaxResults { get; private set; }
        public bool LastGetIncludeComponents { get; private set; }
        public Exception GetException { get; set; }

        public FindGameObjectsResponse GetResult { get; set; } =
            new FindGameObjectsResponse(0, new List<GameObjectSearchResult>());

        public int CreateCallCount { get; private set; }
        public string LastCreateName { get; private set; }
        public int LastCreateParentInstanceId { get; private set; }
        public int? LastCreateSiblingIndex { get; private set; }
        public bool LastCreateUseRectTransform { get; private set; }
        public CreateGameObjectResponse CreateResult { get; set; } = new CreateGameObjectResponse("New", 1);

        public int DeleteCallCount { get; private set; }
        public int LastDeleteInstanceId { get; private set; }

        public int ModifyCallCount { get; private set; }
        public int LastModifyInstanceId { get; private set; }
        public string LastModifyName { get; private set; }
        public bool? LastModifyActiveSelf { get; private set; }
        public string LastModifyTag { get; private set; }
        public int? LastModifyLayer { get; private set; }
        public int? LastModifyParentInstanceId { get; private set; }
        public int? LastModifySiblingIndex { get; private set; }
        public bool LastModifyWorldPositionStays { get; private set; }

        public int DuplicateCallCount { get; private set; }
        public int LastDuplicateInstanceId { get; private set; }
        public string LastDuplicateName { get; private set; }
        public DuplicateGameObjectResponse DuplicateResult { get; set; } = new DuplicateGameObjectResponse("New (1)", 2);

        public FindGameObjectsResponse Get(string query, int? parentInstanceId, int? maxResults,
            bool includeComponents)
        {
            GetCallCount++;
            LastGetQuery = query;
            LastGetParentInstanceId = parentInstanceId;
            LastGetMaxResults = maxResults;
            LastGetIncludeComponents = includeComponents;
            if (GetException != null)
            {
                throw GetException;
            }

            return GetResult;
        }

        public CreateGameObjectResponse Create(string name, int parentInstanceId, int? siblingIndex,
            bool useRectTransform)
        {
            CreateCallCount++;
            LastCreateName = name;
            LastCreateParentInstanceId = parentInstanceId;
            LastCreateSiblingIndex = siblingIndex;
            LastCreateUseRectTransform = useRectTransform;
            return CreateResult;
        }

        public void Delete(int instanceId)
        {
            DeleteCallCount++;
            LastDeleteInstanceId = instanceId;
        }

        public void Modify(int instanceId, string name, bool? activeSelf, string tag, int? layer,
            int? parentInstanceId, int? siblingIndex, bool worldPositionStays)
        {
            ModifyCallCount++;
            LastModifyInstanceId = instanceId;
            LastModifyName = name;
            LastModifyActiveSelf = activeSelf;
            LastModifyTag = tag;
            LastModifyLayer = layer;
            LastModifyParentInstanceId = parentInstanceId;
            LastModifySiblingIndex = siblingIndex;
            LastModifyWorldPositionStays = worldPositionStays;
        }

        public DuplicateGameObjectResponse Duplicate(int instanceId, string name)
        {
            DuplicateCallCount++;
            LastDuplicateInstanceId = instanceId;
            LastDuplicateName = name;
            return DuplicateResult;
        }
    }
}
