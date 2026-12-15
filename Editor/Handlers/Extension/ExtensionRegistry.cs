using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UniCortex.Editor.Handlers.Extension
{
    /// <summary>
    /// The ExtensionHandler subclasses found through TypeCache, by name. A handler that cannot be created, or whose
    /// name is empty or already taken, is skipped with a warning.
    /// </summary>
    internal sealed class ExtensionRegistry
    {
        private readonly SortedDictionary<string, ExtensionHandler> _handlers = new(StringComparer.Ordinal);

        internal ExtensionRegistry() : this(discover: true)
        {
        }

        /// <summary>
        /// With discover false the registry starts empty, so that tests can add handlers with RegisterForTest.
        /// </summary>
        internal ExtensionRegistry(bool discover)
        {
            if (discover) DiscoverHandlers();
        }

        internal bool TryGetHandler(string name, out ExtensionHandler handler)
        {
            return _handlers.TryGetValue(name, out handler);
        }

        /// <summary>
        /// The handlers in the order of their names. The concrete collection rather than an interface: foreach
        /// over an interface would allocate an enumerator.
        /// </summary>
        internal SortedDictionary<string, ExtensionHandler>.ValueCollection Handlers => _handlers.Values;

        internal void RegisterForTest(ExtensionHandler handler)
        {
            _handlers[handler.Name] = handler;
        }

        private void DiscoverHandlers()
        {
            var types = TypeCache.GetTypesDerivedFrom<ExtensionHandler>();
            foreach (var type in types)
            {
                if (type.IsAbstract) continue;

                ExtensionHandler handler;
                try
                {
                    handler = (ExtensionHandler)Activator.CreateInstance(type);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning(
                        $"[UniCortex] Failed to instantiate extension handler {type.FullName}: {ex.Message}");
                    continue;
                }

                string handlerName;
                try
                {
                    handlerName = handler.Name;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning(
                        $"[UniCortex] Failed to read Name from extension handler {type.FullName}: {ex.Message}");
                    continue;
                }

                if (string.IsNullOrEmpty(handlerName))
                {
                    Debug.LogWarning(
                        $"[UniCortex] Extension handler {type.FullName} has an empty Name, skipping.");
                    continue;
                }

                if (_handlers.TryAdd(handlerName, handler))
                {
                    continue;
                }

                Debug.LogWarning(
                    $"[UniCortex] Duplicate extension name '{handlerName}' from {type.FullName}, skipping.");
            }

            if (_handlers.Count > 0)
            {
                Debug.Log($"[UniCortex] Registered {_handlers.Count} extension(s).");
            }
        }
    }
}
