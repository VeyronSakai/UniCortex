#if UNICORTEX_UGUI
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UniCortex.Editor.Infrastructures
{
    internal sealed class UIPointerTargetOperationsAdapter : IUIPointerTargetOperations
    {
        private static readonly Type[] s_pointerHandlerTypes =
        {
            typeof(IPointerEnterHandler),
            typeof(IPointerExitHandler),
            typeof(IPointerDownHandler),
            typeof(IPointerUpHandler),
            typeof(IPointerClickHandler),
            typeof(IInitializePotentialDragHandler),
            typeof(IBeginDragHandler),
            typeof(IDragHandler),
            typeof(IEndDragHandler),
            typeof(IDropHandler),
            typeof(IScrollHandler),
        };

        /// <summary>
        /// EventTrigger implements every handler interface, so its registered entries are checked instead.
        /// </summary>
        private static readonly HashSet<EventTriggerType> s_pointerEventTriggerTypes = new()
        {
            EventTriggerType.PointerEnter,
            EventTriggerType.PointerExit,
            EventTriggerType.PointerDown,
            EventTriggerType.PointerUp,
            EventTriggerType.PointerClick,
            EventTriggerType.InitializePotentialDrag,
            EventTriggerType.BeginDrag,
            EventTriggerType.Drag,
            EventTriggerType.EndDrag,
            EventTriggerType.Drop,
            EventTriggerType.Scroll,
        };

        /// <summary>
        /// The world corners of the rect being measured. Reused by every call, which all run on the main thread.
        /// </summary>
        private static readonly Vector3[] s_corners = new Vector3[4];

        private readonly IPlayerLoopDispatcher _playerLoopDispatcher;

        public UIPointerTargetOperationsAdapter(IPlayerLoopDispatcher playerLoopDispatcher)
        {
            _playerLoopDispatcher = playerLoopDispatcher;
        }

        public Task<List<UIPointerTargetEntry>> GetUIPointerTargetsAsync(CancellationToken cancellationToken)
        {
            return _playerLoopDispatcher.RunAsync(GetUIPointerTargets, cancellationToken);
        }

        public Task<(float x, float y)> GetTargetCenterAsync(int instanceId,
            CancellationToken cancellationToken)
        {
            return _playerLoopDispatcher.RunAsync(() => GetTargetCenter(instanceId), cancellationToken);
        }

        private static List<UIPointerTargetEntry> GetUIPointerTargets()
        {
            var eventSystem = GetEventSystem();

            // One event data for every raycast of the call: only its position changes.
            var pointer = new PointerEventData(eventSystem);
            var targets = new List<UIPointerTargetEntry>();
            using (ListPool<Scene>.Get(out var scenes))
            using (ListPool<GameObject>.Get(out var roots))
            using (ListPool<MonoBehaviour>.Get(out var behaviours))
            {
                LoadedScenes.Get(scenes);
                for (var i = 0; i < scenes.Count; i++)
                {
                    // Fills the pooled list in place of allocating the array of GetRootGameObjects().
                    scenes[i].GetRootGameObjects(roots);
                    for (var j = 0; j < roots.Count; j++)
                    {
                        CollectTargets(roots[j].transform, eventSystem, pointer, behaviours, targets);
                    }
                }
            }

            return targets;
        }

        private static (float x, float y) GetTargetCenter(int instanceId)
        {
            var gameObject = FindByInstanceId(instanceId);
            if (!(gameObject.transform is RectTransform rectTransform) || GetCanvas(rectTransform) == null)
            {
                throw new ArgumentException(
                    $"'{HierarchyPath.Of(gameObject.transform)}' is not a uGUI element " +
                    "(a RectTransform under a Canvas). Only uGUI elements are supported for now.");
            }

            var center = GetScreenCenter(rectTransform);
            return (center.x, center.y);
        }

        /// <summary>
        /// Collects objects that can be pressed now: active, interactable, handling pointer events,
        /// and hit first by the EventSystem raycast at their center.
        /// </summary>
        private static void CollectTargets(Transform transform, EventSystem eventSystem, PointerEventData pointer,
            List<MonoBehaviour> behaviours, List<UIPointerTargetEntry> targets)
        {
            if (!transform.gameObject.activeInHierarchy)
            {
                return;
            }

            if (transform is RectTransform rectTransform && GetCanvas(rectTransform) != null
                                                          && HasPointerEventHandler(transform.gameObject, behaviours)
                                                          && IsInteractable(transform.gameObject))
            {
                var center = GetScreenCenter(rectTransform);
                if (ReceivesPointer(transform.gameObject, center, eventSystem, pointer))
                {
                    targets.Add(new UIPointerTargetEntry(HierarchyPath.Of(transform),
                        transform.gameObject.GetInstanceID(), GetScreenRect(rectTransform)));
                }
            }

            // Iterating a Transform with foreach allocates an enumerator for every GameObject.
            var childCount = transform.childCount;
            for (var i = 0; i < childCount; i++)
            {
                CollectTargets(transform.GetChild(i), eventSystem, pointer, behaviours, targets);
            }
        }

        /// <summary>
        /// The buffer is refilled with the MonoBehaviours of the GameObject, in place of an array for each one.
        /// </summary>
        private static bool HasPointerEventHandler(GameObject gameObject, List<MonoBehaviour> behaviours)
        {
            gameObject.GetComponents(behaviours);
            for (var i = 0; i < behaviours.Count; i++)
            {
                // Missing scripts are null. Disabled components do not receive events.
                var behaviour = behaviours[i];
                if (behaviour == null || !behaviour.enabled)
                {
                    continue;
                }

                if (behaviour is EventTrigger eventTrigger)
                {
                    if (HasPointerEntry(eventTrigger))
                    {
                        return true;
                    }

                    continue;
                }

                if (IsPointerHandler(behaviour))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasPointerEntry(EventTrigger eventTrigger)
        {
            var entries = eventTrigger.triggers;
            for (var i = 0; i < entries.Count; i++)
            {
                if (s_pointerEventTriggerTypes.Contains(entries[i].eventID))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsPointerHandler(MonoBehaviour behaviour)
        {
            for (var i = 0; i < s_pointerHandlerTypes.Length; i++)
            {
                if (s_pointerHandlerTypes[i].IsInstanceOfType(behaviour))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Selectable.IsInteractable() also takes CanvasGroup.interactable into account.
        /// </summary>
        private static bool IsInteractable(GameObject gameObject)
        {
            var selectable = gameObject.GetComponent<Selectable>();
            return selectable == null || selectable.IsInteractable();
        }

        private static Vector2 GetScreenCenter(RectTransform rectTransform)
        {
            var camera = GetEventCamera(GetCanvas(rectTransform));
            return RectTransformUtility.WorldToScreenPoint(camera,
                rectTransform.TransformPoint(rectTransform.rect.center));
        }

        private static ScreenRect GetScreenRect(RectTransform rectTransform)
        {
            var camera = GetEventCamera(GetCanvas(rectTransform));

            rectTransform.GetWorldCorners(s_corners);
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            for (var i = 0; i < s_corners.Length; i++)
            {
                var point = RectTransformUtility.WorldToScreenPoint(camera, s_corners[i]);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            return new ScreenRect(min.x, min.y, max.x - min.x, max.y - min.y);
        }

        /// <summary>
        /// True when a pointer event at the position reaches the target, that is, when the topmost EventSystem
        /// raycast hit there is the target or its child (the EventSystem looks for a handler from the hit object
        /// up through its parents).
        /// </summary>
        private static bool ReceivesPointer(GameObject target, Vector2 position, EventSystem eventSystem,
            PointerEventData pointer)
        {
            using var _ = ListPool<RaycastResult>.Get(out var raycastResults);
            pointer.position = position;
            eventSystem.RaycastAll(pointer, raycastResults);
            return raycastResults.Count > 0 && raycastResults[0].gameObject.transform.IsChildOf(target.transform);
        }

        private static Canvas GetCanvas(RectTransform rectTransform)
        {
            var canvas = rectTransform.GetComponentInParent<Canvas>(true);
            return canvas != null ? canvas.rootCanvas : null;
        }

        /// <summary>
        /// Same camera the Canvas's raycaster uses to convert between world and screen space.
        /// </summary>
        private static Camera GetEventCamera(Canvas canvas)
        {
            var raycaster = canvas.GetComponent<BaseRaycaster>();
            if (raycaster != null)
            {
                return raycaster.eventCamera;
            }

            return canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        }

        private static GameObject FindByInstanceId(int instanceId)
        {
            var obj = EditorUtility.InstanceIDToObject(instanceId);
            var gameObject = obj as GameObject;
            if (gameObject == null && obj is Component component)
            {
                gameObject = component.gameObject;
            }

            if (gameObject == null)
            {
                throw new ArgumentException($"GameObject with instanceId {instanceId} not found.");
            }

            return gameObject;
        }

        private static EventSystem GetEventSystem()
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                throw new InvalidOperationException(
                    "No active EventSystem in the scene. UI cannot receive pointer events without one.");
            }

            return eventSystem;
        }
    }
}
#endif
