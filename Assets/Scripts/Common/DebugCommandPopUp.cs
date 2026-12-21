using System;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DebugCommandPopUp : MonoBehaviour
{
        [SerializeField] private FormController _form;
        [SerializeField] private TextMeshProUGUI _log;
        [SerializeField, ReadOnly] private bool _isShowingPopup = false;
        [SerializeField] private RectTransform _popupRTF;
        [SerializeField] private InputField _commandInput;
        [SerializeField] private ScrollRect _scrollRect;

        public event Action<string, List<string>> OnSubmit = null;
        
        [SerializeField, ReadOnly] private bool _canCommand;
        private List<string> _recentCommands = new List<string>();
        private int _recentCommandPos = -1;

        public bool CanCommand
        {
                get => _canCommand;
                set
                {
                        _canCommand = value;
                        if (!_canCommand)
                        {
                                //Reset timescale
                                Time.timeScale = 1f;
                                Toggle(false, true);
                        }
                }
        }

        private void Awake()
        {
                _form.OnSubmit = SubmitCommand;
        }


        public void SubmitCommand()
        {
                var value = _commandInput.text;
                Write(value);
                
                if (string.IsNullOrEmpty(value)) return;

                _recentCommands.Add(value);
                var commandProps = value.Split(" ").ToList();
                OnSubmit?.Invoke(commandProps[0], commandProps.Skip(1).ToList());
                _commandInput.text = "";
                ResetPos();
                StartCoroutine(_form.FocusField(0));
        }

        private async void Start()
        {
                _popupRTF.gameObject.SetActive(false);
                CanCommand = await GameStorage.IsInDebugMode();
        }

        private void Update()
        {
                if (!_canCommand) return;
                if (!_isShowingPopup && Input.GetKey(KeyCode.Return))
                {
                        Toggle(true, true);
                }
                else
                {
                        if (Input.GetKey(KeyCode.Escape))
                        {
                                Toggle(false, true);
                                return;
                        }
                        if (Input.GetKeyDown(KeyCode.UpArrow))
                        {
                                if (_recentCommandPos == 0) return;
                                _recentCommandPos = _recentCommandPos == -1
                                        ? _recentCommands.Count - 1
                                        : _recentCommandPos - 1;
                                _commandInput.text = _recentCommands[_recentCommandPos];
                                _commandInput.MoveTextEnd(false);
                                return;
                        }
                        if (Input.GetKeyDown(KeyCode.DownArrow))
                        {

                                if (_recentCommandPos < 0) return;
                                _recentCommandPos += + 1;
                                if (_recentCommandPos > _recentCommands.Count - 1)
                                {
                                        _commandInput.text = "";
                                        ResetPos();
                                        return;
                                }
                                _commandInput.text = _recentCommands[_recentCommandPos];
                                _commandInput.MoveTextEnd(false);
                                return;
                        }
                }
        }

        private void ResetPos() => _recentCommandPos = -1;

        private void Toggle(bool isShown = true, bool force = false)
        {
                if (force) _isShowingPopup = isShown;
                else _isShowingPopup = !_isShowingPopup;
                _popupRTF.gameObject.SetActive(_isShowingPopup);
                StartCoroutine(_form.FocusField(0));
        }

        public void Write(string message, string color = null)
        {
                var finalMessage = message;
                if (!string.IsNullOrEmpty(color))
                {
                        finalMessage = $"<color={color}>{message}</color>";
                }

                _log.text += finalMessage;
                _log.text += "\n";
                StartCoroutine(Common.delayCoroutine(0.2f, _scrollRect.ScrollToBottom));
        }
}