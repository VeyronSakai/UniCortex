using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using UnityEditor;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace UniCortex.Editor.Infrastructures
{
    /// <summary>
    /// Calls the internal members the Audio Mixer window uses to edit AudioMixer assets.
    /// Unity has no public Editor API for this: the editor-side classes (AudioMixerController,
    /// AudioMixerGroupController, AudioMixerEffectController, ...) are internal. The members were checked against
    /// the UnityCsReference sources of Unity 2022.3 and 6000.3, where they are declared the same.
    /// </summary>
    internal static class AudioMixerControllerReflection
    {
        private const BindingFlags InstanceFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags StaticFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        private const string ControllerTypeName = "UnityEditor.Audio.AudioMixerController";
        private const string GroupControllerTypeName = "UnityEditor.Audio.AudioMixerGroupController";
        private const string EffectControllerTypeName = "UnityEditor.Audio.AudioMixerEffectController";
        private const string ExposedParameterTypeName = "UnityEditor.Audio.ExposedAudioParameter";
        private const string GroupParameterPathTypeName = "UnityEditor.Audio.AudioGroupParameterPath";
        private const string EffectParameterPathTypeName = "UnityEditor.Audio.AudioEffectParameterPath";
        private const string EffectDefinitionsTypeName = "UnityEditor.Audio.MixerEffectDefinitions";

        /// <summary>
        /// An exposed parameter: the GUID of the parameter it exposes and the name scripts use.
        /// </summary>
        internal readonly struct ExposedParameter
        {
            /// <summary>
            /// GUID of the exposed group or effect parameter.
            /// </summary>
            public readonly GUID Guid;

            /// <summary>
            /// Name used with AudioMixer.SetFloat / GetFloat.
            /// </summary>
            public readonly string Name;

            public ExposedParameter(GUID guid, string name)
            {
                Guid = guid;
                Name = name;
            }
        }

        /// <summary>
        /// A parameter of an effect type, as the Audio Mixer window shows it.
        /// </summary>
        internal readonly struct EffectParameterDefinition
        {
            /// <summary>
            /// Parameter name (e.g. "Cutoff freq").
            /// </summary>
            public readonly string Name;

            /// <summary>
            /// Units the Audio Mixer window shows the value in (e.g. "Hz", "ms", "%").
            /// </summary>
            public readonly string Units;

            /// <summary>
            /// The Audio Mixer window shows the value multiplied by this (e.g. 1000 for seconds shown in ms).
            /// </summary>
            public readonly float DisplayScale;

            /// <summary>
            /// Smallest value.
            /// </summary>
            public readonly float Min;

            /// <summary>
            /// Largest value.
            /// </summary>
            public readonly float Max;

            public EffectParameterDefinition(string name, string units, float displayScale, float min, float max)
            {
                Name = name;
                Units = units;
                DisplayScale = displayScale;
                Min = min;
                Max = max;
            }
        }

        /// <summary>
        /// Creates the asset with a "Master" group and one snapshot, like Assets > Create > Audio Mixer.
        /// </summary>
        public static AudioMixer CreateMixerAt(string assetPath)
        {
            return (AudioMixer)InvokeStatic(GetEditorType(ControllerTypeName), "CreateMixerControllerAtPath",
                assetPath);
        }

        /// <summary>
        /// Whether the mixer is an AudioMixerController, the class the Editor edits mixers through.
        /// </summary>
        public static bool IsEditableMixer(AudioMixer mixer)
        {
            return GetEditorType(ControllerTypeName).IsInstanceOfType(mixer);
        }

        /// <summary>
        /// The root group of the mixer.
        /// </summary>
        public static AudioMixerGroup GetMasterGroup(AudioMixer mixer)
        {
            return (AudioMixerGroup)GetProperty(mixer, "masterGroup");
        }

        /// <summary>
        /// The child groups of a group, in the order the Audio Mixer window shows them.
        /// </summary>
        public static AudioMixerGroup[] GetChildren(AudioMixerGroup group)
        {
            return CopyAs<AudioMixerGroup>((Array)GetProperty(group, "children"));
        }

        /// <summary>
        /// The snapshots of the mixer, in the order the Audio Mixer window shows them.
        /// </summary>
        public static AudioMixerSnapshot[] GetSnapshots(AudioMixer mixer)
        {
            return CopyAs<AudioMixerSnapshot>((Array)GetProperty(mixer, "snapshots"));
        }

        /// <summary>
        /// The snapshot the mixer starts in.
        /// </summary>
        public static AudioMixerSnapshot GetStartSnapshot(AudioMixer mixer)
        {
            return (AudioMixerSnapshot)GetProperty(mixer, "startSnapshot");
        }

        /// <summary>
        /// Creates a group with its Attenuation effect as sub-assets of the mixer (Undo recorded),
        /// then attaches it to the parent and shows it in the current view, as the Audio Mixer window does.
        /// </summary>
        public static AudioMixerGroup AddGroup(AudioMixer mixer, string name, AudioMixerGroup parent)
        {
            var group = (AudioMixerGroup)Invoke(mixer, "CreateNewGroup", name, true);
            Invoke(mixer, "AddChildToParent", group, parent);

            // A mixer that has never been opened in the Audio Mixer window has no views yet; the window
            // creates them (showing every group) when it opens, so there is no view to add the group to.
            if (HasCurrentView(mixer))
            {
                Invoke(mixer, "AddGroupToCurrentView", group);
            }

            return group;
        }

        /// <summary>
        /// Deletes a group with its children and effects, as "Remove group (and children)" in the Audio Mixer
        /// window does. Unity records Undo, disconnects Sends to the deleted effects and unexposes their parameters.
        /// </summary>
        public static void DeleteGroup(AudioMixer mixer, AudioMixerGroup group)
        {
            var groups = Array.CreateInstance(GetEditorType(GroupControllerTypeName), 1);
            groups.SetValue(group, 0);
            Invoke(mixer, "DeleteGroups", groups);
        }

        private static bool HasCurrentView(AudioMixer mixer)
        {
            var views = (Array)GetProperty(mixer, "views");
            var currentViewIndex = (int)GetProperty(mixer, "currentViewIndex");
            return views != null && currentViewIndex >= 0 && currentViewIndex < views.Length;
        }

        /// <summary>
        /// GUID of the group's volume parameter.
        /// </summary>
        public static GUID GetVolumeGuid(AudioMixerGroup group)
        {
            return (GUID)Invoke(group, "GetGUIDForVolume");
        }

        /// <summary>
        /// GUID of the group's pitch parameter.
        /// </summary>
        public static GUID GetPitchGuid(AudioMixerGroup group)
        {
            return (GUID)Invoke(group, "GetGUIDForPitch");
        }

        /// <summary>
        /// The group's volume (dB) in a snapshot.
        /// </summary>
        public static float GetVolume(AudioMixer mixer, AudioMixerGroup group, AudioMixerSnapshot snapshot)
        {
            return (float)Invoke(group, "GetValueForVolume", mixer, snapshot);
        }

        /// <summary>
        /// Sets the group's volume (dB) in a snapshot. Undo is not recorded.
        /// </summary>
        public static void SetVolume(AudioMixer mixer, AudioMixerGroup group, AudioMixerSnapshot snapshot,
            float value)
        {
            Invoke(group, "SetValueForVolume", mixer, snapshot, value);
        }

        /// <summary>
        /// The group's pitch (1 is 100%) in a snapshot.
        /// </summary>
        public static float GetPitch(AudioMixer mixer, AudioMixerGroup group, AudioMixerSnapshot snapshot)
        {
            return (float)Invoke(group, "GetValueForPitch", mixer, snapshot);
        }

        /// <summary>
        /// Sets the group's pitch (1 is 100%) in a snapshot. Undo is not recorded.
        /// </summary>
        public static void SetPitch(AudioMixer mixer, AudioMixerGroup group, AudioMixerSnapshot snapshot,
            float value)
        {
            Invoke(group, "SetValueForPitch", mixer, snapshot, value);
        }

        /// <summary>
        /// The effects of a group in processing order, including its Attenuation effect.
        /// </summary>
        public static Object[] GetEffects(AudioMixerGroup group)
        {
            return CopyAs<Object>((Array)GetProperty(group, "effects"));
        }

        /// <summary>
        /// Copies an array of an internal element type into one of its public base type T. Empty for null.
        /// </summary>
        private static T[] CopyAs<T>(Array source) where T : Object
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<T>();
            }

            var result = new T[source.Length];
            Array.Copy(source, result, source.Length);
            return result;
        }

        /// <summary>
        /// Effect type name (e.g. "Attenuation", "Lowpass", "Send").
        /// </summary>
        public static string GetEffectName(Object effect)
        {
            return (string)GetProperty(effect, "effectName");
        }

        /// <summary>
        /// The Receive or Duck Volume effect a Send effect sends to, or null.
        /// </summary>
        public static Object GetSendTarget(Object effect)
        {
            return (Object)GetProperty(effect, "sendTarget");
        }

        /// <summary>
        /// Sets the Receive or Duck Volume effect a Send effect sends to. Undo is not recorded.
        /// </summary>
        public static void SetSendTarget(Object effect, Object target)
        {
            SetProperty(effect, "sendTarget", target);
        }

        /// <summary>
        /// Whether "Allow Wet Mixing" is on for the effect, which gives it a wet mix level.
        /// </summary>
        public static bool IsWetMixEnabled(Object effect)
        {
            return (bool)GetProperty(effect, "enableWetMix");
        }

        /// <summary>
        /// Whether a Send effect can send to the effect (Receive and Duck Volume can).
        /// </summary>
        public static bool CanBeSendTarget(Object effect)
        {
            return (bool)InvokeStatic(GetEditorType(EffectDefinitionsTypeName), "EffectCanBeSidechainTarget",
                effect);
        }

        /// <summary>
        /// Whether sending from the effect at effectIndex of the group to target would make a feedback loop, which
        /// the Audio Mixer window does not allow.
        /// </summary>
        public static bool WillSendCauseFeedback(AudioMixer mixer, AudioMixerGroup group, int effectIndex,
            Object target)
        {
            var allGroups = Invoke(mixer, "GetAllAudioGroupsSlow");
            return (bool)InvokeStatic(GetEditorType(ControllerTypeName), "WillChangeOfEffectTargetCauseFeedback",
                allGroups, group, effectIndex, target, null);
        }

        /// <summary>
        /// GUID of an effect parameter.
        /// </summary>
        public static GUID GetEffectParameterGuid(Object effect, string parameterName)
        {
            return (GUID)Invoke(effect, "GetGUIDForParameter", parameterName);
        }

        /// <summary>
        /// GUID of the effect's mix level (the send level of a Send effect, or the wet level).
        /// </summary>
        public static GUID GetMixLevelGuid(Object effect)
        {
            return (GUID)Invoke(effect, "GetGUIDForMixLevel");
        }

        /// <summary>
        /// The value of an effect parameter in a snapshot.
        /// </summary>
        public static float GetEffectParameterValue(AudioMixer mixer, Object effect, AudioMixerSnapshot snapshot,
            string parameterName)
        {
            return (float)Invoke(effect, "GetValueForParameter", mixer, snapshot, parameterName);
        }

        /// <summary>
        /// Sets an effect parameter in a snapshot. Undo is not recorded.
        /// </summary>
        public static void SetEffectParameterValue(AudioMixer mixer, Object effect, AudioMixerSnapshot snapshot,
            string parameterName, float value)
        {
            Invoke(effect, "SetValueForParameter", mixer, snapshot, parameterName, value);
        }

        /// <summary>
        /// The effect's mix level (dB) in a snapshot.
        /// </summary>
        public static float GetMixLevel(AudioMixer mixer, Object effect, AudioMixerSnapshot snapshot)
        {
            return (float)Invoke(effect, "GetValueForMixLevel", mixer, snapshot);
        }

        /// <summary>
        /// Sets the effect's mix level (dB) in a snapshot. Undo is not recorded.
        /// </summary>
        public static void SetMixLevel(AudioMixer mixer, Object effect, AudioMixerSnapshot snapshot, float value)
        {
            Invoke(effect, "SetValueForMixLevel", mixer, snapshot, value);
        }

        /// <summary>
        /// Creates an effect and inserts it at index of the group's effects as a sub-asset of the mixer, as the
        /// Audio Mixer window's "Add effect" does. Undo is not recorded.
        /// </summary>
        public static Object InsertEffect(AudioMixer mixer, AudioMixerGroup group, string effectName, int index)
        {
            var effect = (Object)Activator.CreateInstance(GetEditorType(EffectControllerTypeName), effectName);
            Invoke(group, "InsertEffect", effect, index);
            AssetDatabase.AddObjectToAsset(effect, mixer);
            Invoke(effect, "PreallocateGUIDs");
            return effect;
        }

        /// <summary>
        /// Removes an effect from its group, as the Audio Mixer window's "Remove" does. Unity records Undo,
        /// disconnects Sends to the effect and unexposes its parameters.
        /// </summary>
        public static void RemoveEffect(AudioMixer mixer, Object effect, AudioMixerGroup group)
        {
            Invoke(mixer, "RemoveEffect", effect, group);
        }

        /// <summary>
        /// The effect types that exist in this Editor, including Attenuation and effects from native audio plugins.
        /// </summary>
        public static string[] GetEffectTypeNames()
        {
            return (string[])InvokeStatic(GetEditorType(EffectDefinitionsTypeName), "GetEffectList");
        }

        /// <summary>
        /// The parameters of an effect type. Attenuation, Send and Receive have none.
        /// </summary>
        public static List<EffectParameterDefinition> GetEffectParameterDefinitions(string effectName)
        {
            var definitions = (Array)InvokeStatic(GetEditorType(EffectDefinitionsTypeName), "GetEffectParameters",
                effectName);
            if (definitions == null || definitions.Length == 0)
            {
                return new List<EffectParameterDefinition>(0);
            }

            var result = new List<EffectParameterDefinition>(definitions.Length);

            var type = definitions.GetType().GetElementType();
            var nameField = GetField(type, "name");
            var unitsField = GetField(type, "units");
            var displayScaleField = GetField(type, "displayScale");
            var minField = GetField(type, "minRange");
            var maxField = GetField(type, "maxRange");
            // By index: foreach over Array would allocate an enumerator.
            for (var i = 0; i < definitions.Length; i++)
            {
                var definition = definitions.GetValue(i);
                result.Add(new EffectParameterDefinition((string)nameField.GetValue(definition),
                    (string)unitsField.GetValue(definition), (float)displayScaleField.GetValue(definition),
                    (float)minField.GetValue(definition), (float)maxField.GetValue(definition)));
            }

            return result;
        }

        /// <summary>
        /// The lowest volume and mix level (dB) the Audio Mixer window allows.
        /// </summary>
        public static float GetMinVolume()
        {
            return (float)GetStaticField(GetEditorType(ControllerTypeName), "kMinVolume");
        }

        /// <summary>
        /// The highest group volume (dB) the Audio Mixer window allows.
        /// </summary>
        public static float GetMaxVolume()
        {
            return (float)InvokeStatic(GetEditorType(ControllerTypeName), "GetMaxVolume");
        }

        /// <summary>
        /// The highest mix level (dB) of an effect the Audio Mixer window allows.
        /// </summary>
        public static float GetMaxMixLevel()
        {
            return (float)GetStaticField(GetEditorType(ControllerTypeName), "kMaxEffect");
        }

        /// <summary>
        /// Adds a snapshot copied from source (named after it with " - Copy"), as "Duplicate" in the Audio Mixer
        /// window does, with Undo recorded. The snapshot being edited in the window stays as it was.
        /// </summary>
        public static AudioMixerSnapshot CloneSnapshot(AudioMixer mixer, AudioMixerSnapshot source)
        {
            // Unity clones the snapshot being edited (TargetSnapshot) and makes the clone the one being edited.
            var editedSnapshot = GetProperty(mixer, "TargetSnapshot");
            SetProperty(mixer, "TargetSnapshot", source);
            Invoke(mixer, "CloneNewSnapshotFromTarget", true);
            var clone = (AudioMixerSnapshot)GetProperty(mixer, "TargetSnapshot");
            SetProperty(mixer, "TargetSnapshot", editedSnapshot);
            return clone;
        }

        /// <summary>
        /// Removes a snapshot with Undo recorded, as "Delete" in the Audio Mixer window does.
        /// Unity keeps the last snapshot. When the snapshot is the start snapshot, the first other snapshot
        /// becomes the start snapshot.
        /// </summary>
        public static void RemoveSnapshot(AudioMixer mixer, AudioMixerSnapshot snapshot)
        {
            // Unity's RemoveSnapshot leaves startSnapshot and the snapshot being edited pointing at the removed
            // snapshot; Unity then logs "Snapshot name does not exist". Move both to a remaining snapshot first.
            var remaining = GetSnapshots(mixer).FirstOrDefault(s => s != snapshot);
            if (remaining == null)
            {
                return;
            }

            if (GetStartSnapshot(mixer) == snapshot)
            {
                Undo.RecordObject(mixer, "Remove Snapshot");
                SetProperty(mixer, "startSnapshot", remaining);
            }

            if ((Object)GetProperty(mixer, "TargetSnapshot") == snapshot)
            {
                SetProperty(mixer, "TargetSnapshot", GetStartSnapshot(mixer));
            }

            Invoke(mixer, "RemoveSnapshot", snapshot);
        }

        /// <summary>
        /// Exposes a group parameter (volume or pitch) under a generated name (e.g. "MyExposedParam");
        /// rename it with SetExposedParameters.
        /// </summary>
        public static void AddExposedParameter(AudioMixer mixer, AudioMixerGroup group, GUID parameter)
        {
            var path = Activator.CreateInstance(GetEditorType(GroupParameterPathTypeName), group, parameter);
            Invoke(mixer, "AddExposedParameter", path);
        }

        /// <summary>
        /// Exposes an effect parameter or mix level under a generated name (e.g. "MyExposedParam");
        /// rename it with SetExposedParameters.
        /// </summary>
        public static void AddExposedEffectParameter(AudioMixer mixer, AudioMixerGroup group, Object effect,
            GUID parameter)
        {
            var path = Activator.CreateInstance(GetEditorType(EffectParameterPathTypeName), group, effect,
                parameter);
            Invoke(mixer, "AddExposedParameter", path);
        }

        /// <summary>
        /// Unexposes a parameter. Undo is not recorded.
        /// </summary>
        public static void RemoveExposedParameter(AudioMixer mixer, GUID parameter)
        {
            Invoke(mixer, "RemoveExposedParameter", parameter);
        }

        /// <summary>
        /// The exposed parameters of the mixer.
        /// </summary>
        public static List<ExposedParameter> GetExposedParameters(AudioMixer mixer)
        {
            var (guidField, nameField) = GetExposedParameterFields();
            var parameters = (Array)GetProperty(mixer, "exposedParameters");
            if (parameters == null)
            {
                return new List<ExposedParameter>(0);
            }

            var result = new List<ExposedParameter>(parameters.Length);

            // By index: foreach over Array would allocate an enumerator.
            for (var i = 0; i < parameters.Length; i++)
            {
                var parameter = parameters.GetValue(i);
                result.Add(new ExposedParameter((GUID)guidField.GetValue(parameter),
                    (string)nameField.GetValue(parameter)));
            }

            return result;
        }

        /// <summary>
        /// Replaces the exposed parameters of the mixer. Undo is not recorded.
        /// </summary>
        public static void SetExposedParameters(AudioMixer mixer, IReadOnlyList<ExposedParameter> parameters)
        {
            var type = GetEditorType(ExposedParameterTypeName);
            var (guidField, nameField) = GetExposedParameterFields();
            var array = Array.CreateInstance(type, parameters.Count);
            for (var i = 0; i < parameters.Count; i++)
            {
                // Fields of a boxed struct are set on the box, which is then copied into the array.
                var boxed = Activator.CreateInstance(type);
                guidField.SetValue(boxed, parameters[i].Guid);
                nameField.SetValue(boxed, parameters[i].Name);
                array.SetValue(boxed, i);
            }

            SetProperty(mixer, "exposedParameters", array);
            // Refreshes the Audio Mixer window's list of exposed parameters.
            Invoke(mixer, "OnChangedExposedParameter");
        }

        private static (FieldInfo guid, FieldInfo name) GetExposedParameterFields()
        {
            var type = GetEditorType(ExposedParameterTypeName);
            return (GetField(type, "guid"), GetField(type, "name"));
        }

        private static Type GetEditorType(string fullName)
        {
            var type = typeof(AssetDatabase).Assembly.GetType(fullName) ??
                       typeof(UnityEditor.Editor).Assembly.GetType(fullName);
            if (type == null)
            {
                throw NotSupported(fullName);
            }

            return type;
        }

        private static FieldInfo GetField(Type type, string name)
        {
            return type.GetField(name, InstanceFlags) ?? throw NotSupported($"{type.FullName}.{name}");
        }

        private static object GetStaticField(Type type, string name)
        {
            var field = type.GetField(name, StaticFlags) ?? throw NotSupported($"{type.FullName}.{name}");
            return field.GetValue(null);
        }

        private static object GetProperty(object target, string name)
        {
            var property = target.GetType().GetProperty(name, InstanceFlags) ??
                           throw NotSupported($"{target.GetType().FullName}.{name}");
            return property.GetValue(target);
        }

        private static void SetProperty(object target, string name, object value)
        {
            var property = target.GetType().GetProperty(name, InstanceFlags) ??
                           throw NotSupported($"{target.GetType().FullName}.{name}");
            property.SetValue(target, value);
        }

        private static object Invoke(object target, string name, params object[] args)
        {
            return InvokeMethod(FindMethod(target.GetType(), name, args.Length, InstanceFlags), target, args);
        }

        private static object InvokeStatic(Type type, string name, params object[] args)
        {
            return InvokeMethod(FindMethod(type, name, args.Length, StaticFlags), null, args);
        }

        private static MethodInfo FindMethod(Type type, string name, int parameterCount, BindingFlags flags)
        {
            return type.GetMethods(flags)
                       .FirstOrDefault(m => m.Name == name && m.GetParameters().Length == parameterCount) ??
                   throw NotSupported($"{type.FullName}.{name}");
        }

        /// <summary>
        /// Invokes the method and rethrows the exception it throws, instead of the TargetInvocationException that
        /// reflection wraps it in.
        /// </summary>
        private static object InvokeMethod(MethodInfo method, object target, object[] args)
        {
            try
            {
                return method.Invoke(target, args);
            }
            catch (TargetInvocationException ex) when (ex.InnerException != null)
            {
                ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
                throw;
            }
        }

        /// <summary>
        /// The error for a missing internal member: an InvalidOperationException, which the handlers answer with
        /// 400, so that the reason reaches the caller.
        /// </summary>
        private static InvalidOperationException NotSupported(string member)
        {
            return new InvalidOperationException(
                $"Unity's internal AudioMixer API '{member}' was not found. " +
                "This Unity version is not supported by the AudioMixer tools.");
        }
    }
}
