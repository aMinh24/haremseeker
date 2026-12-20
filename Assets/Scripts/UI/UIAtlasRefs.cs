using System;
using System.Collections.Generic;
using UnityEngine;

namespace HaremSeeker.UI
{
    [Serializable]
    public struct NamedSprite
    {
        public string key;
        public Sprite sprite;
    }

    /// <summary>
    /// Serialized sprite lookup table populated by HaremSeekerUIBuilder so runtime works without Resources.Load.
    /// </summary>
    public class UIAtlasRefs : MonoBehaviour
    {
        [SerializeField] private List<NamedSprite> entries = new List<NamedSprite>();
        private Dictionary<string, Sprite> _map;

        public void SetEntries(List<NamedSprite> list)
        {
            entries = list ?? new List<NamedSprite>();
            _map = null;
        }

        private void EnsureMap()
        {
            if (_map != null) return;
            _map = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < entries.Count; i++)
            {
                if (!string.IsNullOrEmpty(entries[i].key) && entries[i].sprite != null)
                    _map[entries[i].key] = entries[i].sprite;
            }
        }

        public Sprite Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            EnsureMap();
            return _map.TryGetValue(key, out Sprite s) ? s : null;
        }
    }
}
