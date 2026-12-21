using System;
using System.Collections.Generic;
using System.Linq;
using EditorCools;
using TMPro;
using UnityEngine;

public class DemoFx : MonoBehaviour
{
        [SerializeField] private List<GameObject> targets;

        private bool _isShown = true;
        [SerializeField] private float _duration = 0.5f;
        [SerializeField] private TextMeshProUGUI _rs;

        [Button]
        public void ToggleFadingFx()
        {
                foreach (var t in targets)
                {
                        StartCoroutine(Common.AnimateOpacityObject(t,
                                _isShown ? 1 : 0,
                                _isShown ? 0 : 1,
                                _duration));
                        _isShown = !_isShown;
                }
        }

        private void Start()
        {
                GetFormattedDesc();
        }

        private void GetFormattedDesc()
        {
                foreach (var item in Common.RuneInfoData.terrainShards.Where(s => s.id == "HC-67"))
                {
                        _rs.text += item.desc.ToFormattedItemDescription(new Dictionary<string, string>()
                        {
                                {"pA", item.pA.ToString()},
                                {"pB", item.pB.ToString()},
                                {"pC", item.pC.ToString()},
                        });
                        _rs.text += "\n";
                }
        }
}