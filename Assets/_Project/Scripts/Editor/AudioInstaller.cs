using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MeyveKavanozu.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace MeyveKavanozu.EditorTools
{
    // Tools > Build > Audio: mixer'ı ve AudioLibrary'yi (yoksa) üretir, klipleri dosya adından atar.
    // Efekt adı kuralı: Audio/SFX/<Sfx adı>_*.ogg|wav (ör. Merge_01.ogg); müzik: Audio/Music altındaki ilk klip.
    // Var olan asset'teki ses düzeyi/perde ayarlarının üzerine yazılmaz.
    public static class AudioInstaller
    {
        const string MixerPath = "Assets/_Project/Audio/Main.mixer";
        const string LibraryPath = "Assets/_Project/Resources/" + AudioLibrary.ResourceName + ".asset";

        [MenuItem("Tools/Build/Audio")]
        public static void Install()
        {
            GameSceneBuilder.EnsureFolder("Assets/_Project/Audio");
            GameSceneBuilder.EnsureFolder("Assets/_Project/Resources");

            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) ?? CreateMixer();
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<AudioLibrary>();
                lib.cues = new SoundCue[0];
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }

            lib.mixer = mixer;
            lib.musicGroup = mixer.FindMatchingGroups("Music").First();
            lib.sfxGroup = mixer.FindMatchingGroups("SFX").First();
            lib.music = Clips("Assets/_Project/Audio/Music").FirstOrDefault();

            var sfx = Clips("Assets/_Project/Audio/SFX");
            var cues = new List<SoundCue>(lib.cues);
            int assigned = 0;
            foreach (Sfx id in Enum.GetValues(typeof(Sfx)))
            {
                var cue = cues.Find(c => c.id == id);
                if (cue == null) cues.Add(cue = Defaults(id));
                cue.clips = sfx.Where(c => c.name.StartsWith(id + "_")).ToArray();
                assigned += cue.clips.Length;
            }
            lib.cues = cues.ToArray();
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Debug.Log($"[AudioInstaller] {assigned} efekt klibi, müzik: {(lib.music != null ? lib.music.name : "yok")}.");
        }

        static List<AudioClip> Clips(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return new List<AudioClip>();
            return AssetDatabase.FindAssets("t:AudioClip", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => p, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
                .ToList();
        }

        // İlk kurulum değerleri; sonrası asset üzerinden ayarlanır.
        static SoundCue Defaults(Sfx id)
        {
            var c = new SoundCue { id = id };
            switch (id)
            {
                case Sfx.Button: c.volume = 0.7f; c.cooldown = 0.05f; break;
                case Sfx.PanelOpen:
                case Sfx.PanelClose:
                case Sfx.Transition: c.volume = 0.5f; c.maxVoices = 1; break;
                case Sfx.Drop: c.volume = 0.6f; c.pitchJitter = 0.06f; break;
                case Sfx.Merge: c.cooldown = 0.04f; c.maxVoices = 4; c.priority = 2; break;
                case Sfx.WatermelonPop: c.priority = 4; c.maxVoices = 1; break;
                case Sfx.ShakeImpulse: c.volume = 0.6f; c.cooldown = 0.12f; c.pitchJitter = 0.05f; break;
                case Sfx.ScoreTick: c.volume = 0.35f; c.cooldown = 0.05f; c.maxVoices = 1; c.priority = 0; break;
                case Sfx.Quest: c.priority = 3; c.maxVoices = 1; break;
                case Sfx.Charge: c.priority = 3; c.maxVoices = 1; c.delay = 0.45f; break; // görev jingle'ından sonra
                case Sfx.NewBest: c.priority = 4; c.maxVoices = 1; break;
                default: c.priority = 3; c.maxVoices = 1; break;
            }
            return c;
        }

        // Unity'nin açık API'si mixer oluşturmuyor: Editor'un iç AudioMixerController sınıfı kullanılır.
        static AudioMixer CreateMixer()
        {
            const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
            var asm = typeof(Editor).Assembly;
            var ctrlType = asm.GetType("UnityEditor.Audio.AudioMixerController", true);
            var groupType = asm.GetType("UnityEditor.Audio.AudioMixerGroupController", true);
            var pathType = asm.GetType("UnityEditor.Audio.AudioGroupParameterPath", true);
            var exposedType = asm.GetType("UnityEditor.Audio.ExposedAudioParameter", true);

            var ctrl = ctrlType.GetMethod("CreateMixerControllerAtPath", Any).Invoke(null, new object[] { MixerPath });
            var master = ctrlType.GetProperty("masterGroup", Any).GetValue(ctrl);

            var exposed = Array.CreateInstance(exposedType, 2);
            var names = new[] { ("Music", AudioLibrary.MusicParam), ("SFX", AudioLibrary.SfxParam) };
            for (int i = 0; i < names.Length; i++)
            {
                var group = ctrlType.GetMethod("CreateNewGroup", Any).Invoke(ctrl, new object[] { names[i].Item1, false });
                ctrlType.GetMethod("AddChildToParent", Any).Invoke(ctrl, new[] { group, master });

                var guid = groupType.GetMethod("GetGUIDForVolume", Any).Invoke(group, null);
                var path = Activator.CreateInstance(pathType, Any, null, new[] { group, guid }, null);
                ctrlType.GetMethod("AddExposedParameter", Any).Invoke(ctrl, new[] { path });

                var p = Activator.CreateInstance(exposedType);
                exposedType.GetField("guid", Any).SetValue(p, guid);
                exposedType.GetField("name", Any).SetValue(p, names[i].Item2);
                exposed.SetValue(p, i);
            }
            ctrlType.GetProperty("exposedParameters", Any).SetValue(ctrl, exposed); // adlandırma
            ShowInDefaultView(asm, ctrlType, groupType, ctrl);

            EditorUtility.SetDirty((UnityEngine.Object)ctrl);
            AssetDatabase.SaveAssets();
            return (AudioMixer)ctrl;
        }

        // Mixer penceresi yalnızca görünümdeki grupları gösterir: yeni grupları varsayılan görünüme ekle.
        static void ShowInDefaultView(Assembly asm, Type ctrlType, Type groupType, object ctrl)
        {
            const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            var viewsProp = ctrlType.GetProperty("views", Any);
            var views = (Array)viewsProp.GetValue(ctrl);
            if (views == null || views.Length == 0) return;
            var view = views.GetValue(0);
            var viewType = view.GetType();
            var all = (System.Collections.IEnumerable)ctrlType.GetMethod("GetAllAudioGroupsSlow", Any).Invoke(ctrl, null);
            var guids = all.Cast<object>().Select(g => (GUID)groupType.GetProperty("groupID", Any).GetValue(g)).ToArray();
            viewType.GetField("guids").SetValue(view, guids);
            views.SetValue(view, 0);
            viewsProp.SetValue(ctrl, views);
        }
    }
}
