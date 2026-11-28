using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine.Audio;

namespace GenreMashup.Editor
{
    internal static class MixerSetup
    {
        private const string PathName = "Assets/GenreMashup/Core/Audio/Resources/GenreMixer.mixer";
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic |
                                             BindingFlags.Instance | BindingFlags.Static;

        public static void Ensure()
        {
            if (File.Exists(PathName)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(PathName));
            AssetDatabase.Refresh();
            // Публичный API позволяет управлять микшером в игре. Создание выполняется API редактора 6.3.
            var editor = typeof(AssetDatabase).Assembly;
            var controller = editor.GetType("UnityEditor.Audio.AudioMixerController", true);
            var mixer = (AudioMixer)controller.GetMethod("CreateMixerControllerAtPath", Members)
                .Invoke(null, new object[] { PathName });
            var master = controller.GetProperty("masterGroup", Members).GetValue(mixer);
            var exposed = editor.GetType("UnityEditor.Audio.ExposedAudioParameter", true);
            var parameters = Array.CreateInstance(exposed, 4);
            AddParameter(0, master, "Master");
            string[] children = { "Music", "SFX", "UI" };
            for (int i = 0; i < children.Length; i++)
            {
                var group = controller.GetMethod("CreateNewGroup", Members).Invoke(mixer, new object[] { children[i], false });
                controller.GetMethod("AddChildToParent", Members).Invoke(mixer, new[] { group, master });
                AddParameter(i + 1, group, children[i]);
            }
            controller.GetProperty("exposedParameters", Members).SetValue(mixer, parameters);
            EditorUtility.SetDirty(mixer);
            AssetDatabase.SaveAssets();
            return;

            void AddParameter(int index, object group, string name)
            {
                var id = group.GetType().GetMethod("GetGUIDForVolume", Members).Invoke(group, null);
                var parameter = Activator.CreateInstance(exposed);
                exposed.GetField("guid", Members).SetValue(parameter, id);
                exposed.GetField("name", Members).SetValue(parameter, name + "Vol");
                parameters.SetValue(parameter, index);
            }
        }
    }
}
