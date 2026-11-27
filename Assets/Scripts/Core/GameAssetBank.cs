using System;
using System.Collections.Generic;
using UnityEngine;

namespace WW1GrandStrategy.Core
{
    [Serializable]
    public struct NamedSpriteEntry
    {
        public string key;
        public Sprite sprite;
    }

    [Serializable]
    public struct NamedAudioEntry
    {
        public string key;
        public AudioClip clip;
    }

    /// <summary>
    /// Menyimpan seluruh referensi Sprite (Countryball, Potret, UI) dan AudioClip
    /// yang diisi otomatis oleh Editor tool WW1SceneBuilder agar siap dibuild tanpa folder Resources.
    /// </summary>
    [CreateAssetMenu(fileName = "GameAssetBank", menuName = "WW1 Strategy/Game Asset Bank")]
    public class GameAssetBank : ScriptableObject
    {
        public List<NamedSpriteEntry> countryballSprites = new();
        public List<NamedSpriteEntry> portraitSprites = new();
        public List<NamedSpriteEntry> uiSprites = new();
        public List<NamedAudioEntry> audioClips = new();

        private static GameAssetBank _instance;
        public static GameAssetBank Instance
        {
            get
            {
                if (_instance != null) return _instance;
                var loaded = Resources.FindObjectsOfTypeAll<GameAssetBank>();
                if (loaded != null && loaded.Length > 0) _instance = loaded[0];
                return _instance;
            }
        }

        private void OnEnable()
        {
            _instance = this;
        }

        private Dictionary<string, Sprite> _spriteCache;
        private Dictionary<string, AudioClip> _audioCache;

        private void EnsureCache()
        {
            if (_spriteCache != null) return;
            _spriteCache = new Dictionary<string, Sprite>();
            foreach (var e in countryballSprites) if (!string.IsNullOrEmpty(e.key)) _spriteCache[e.key] = e.sprite;
            foreach (var e in portraitSprites) if (!string.IsNullOrEmpty(e.key)) _spriteCache[e.key] = e.sprite;
            foreach (var e in uiSprites) if (!string.IsNullOrEmpty(e.key)) _spriteCache[e.key] = e.sprite;

            _audioCache = new Dictionary<string, AudioClip>();
            foreach (var a in audioClips) if (!string.IsNullOrEmpty(a.key)) _audioCache[a.key] = a.clip;
        }

        public Sprite GetSprite(string key)
        {
            EnsureCache();
            return !string.IsNullOrEmpty(key) && _spriteCache.TryGetValue(key, out var s) ? s : null;
        }

        public AudioClip GetAudio(string key)
        {
            EnsureCache();
            return !string.IsNullOrEmpty(key) && _audioCache.TryGetValue(key, out var c) ? c : null;
        }
    }
}
