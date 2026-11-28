using UnityEngine;
using UnityEngine.Audio;

namespace GenreMashup.Core
{
    public sealed class AudioService
    {
        private readonly AppSettings _settings;
        private readonly AudioMixer _mixer;
        private AudioSource _music;
        public AudioService(AppSettings settings, AudioMixer mixer = null) { _settings = settings; _mixer = mixer; }

        public void Apply()
        {
            if (_mixer == null)
            {
                AudioListener.volume = _settings.Master;
                if (_music != null) _music.volume = _settings.Music;
                return;
            }
            Set("MasterVol", _settings.Master);
            Set("MusicVol", _settings.Music);
            Set("SFXVol", _settings.Sfx);
            Set("UIVol", _settings.Ui);
        }

        private void Set(string parameter, float volume) =>
            _mixer.SetFloat(parameter, 20 * Mathf.Log10(Mathf.Max(.0001f, volume)));

        private void Route(AudioSource source, string group)
        {
            if (_mixer == null) return;
            var matches = _mixer.FindMatchingGroups(group);
            if (matches.Length > 0) source.outputAudioMixerGroup = matches[0];
        }

        public void Play(AudioSource source, AudioClip clip, bool ui = false)
        {
            if (source == null || clip == null) return;
            Route(source, ui ? "UI" : "SFX");
            source.PlayOneShot(clip, _mixer != null ? 1 : ui ? _settings.Ui : _settings.Sfx);
        }

        public void Music(AudioSource source, AudioClip clip)
        {
            if (source == null || clip == null) return;
            _music = source;
            Route(source, "Music");
            source.clip = clip;
            source.loop = true;
            source.volume = _mixer != null ? 1 : _settings.Music;
            source.Play();
        }
    }
}
