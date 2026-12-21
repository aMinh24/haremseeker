using System;
using System.Linq;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI
{
    public class Mobile_CustomMatchCreateForm : MonoBehaviour
    {
        [SerializeField, ReadOnly] private ArenaCustomMatchCreateData _data = new();
        public ArenaCustomMatchCreateData Data
        {
            get => _data;
            set
            {
                _data = value;
                _name.text = _data.name;
                _password.text = _data.password;
                _maxWatcherCount.value = GameConfig.MAX_ARENA_WATCHER_OPTIONS.IndexOf(_data.maxGuestCount);
            }
        }
        [SerializeField] private FormController _form;

        [Header("Inputs")] 
        [SerializeField] private InputField _name;
        [SerializeField] private InputField _password;
        [SerializeField] private Dropdown _maxWatcherCount;

        public Action<ArenaCustomMatchCreateData> OnSubmit = null;

        private void Awake()
        {
            _maxWatcherCount.options = GameConfig.MAX_ARENA_WATCHER_OPTIONS.Select(num => new Dropdown.OptionData()
            {
                text = num.ToString()
            }).ToList();
            _form = GetComponentInChildren<FormController>();
            _form.OnSubmit = TrySubmit;
        }

        private void TrySubmit()
        {
            Data.name = _name.text;
            Data.password = _password.text;
            Data.maxGuestCount = _maxWatcherCount.value >= GameConfig.MAX_ARENA_WATCHER_OPTIONS.Count 
                ? GameConfig.MAX_ARENA_WATCHER_OPTIONS.First()
                : GameConfig.MAX_ARENA_WATCHER_OPTIONS.ElementAt(_maxWatcherCount.value);
            OnSubmit?.Invoke(Data);
        }
        
        private void Validate() {}
    }
}