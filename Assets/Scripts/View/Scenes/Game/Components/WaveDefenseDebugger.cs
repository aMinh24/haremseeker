using System;
using System.Collections;
using NaughtyAttributes;
using UnityEngine;

namespace Game.Components
{
    public class WaveDefenseDebugger : MonoBehaviour
    {
        
        [SerializeField, ReadOnly] public Game01 GameController;

        private void Awake()
        {
            if (GameController == null)
            {
                GameController = GetComponentInChildren<Game01>();
            }
        }
        
        private IEnumerator Start()
        {
            yield return new WaitUntil(() =>
            {
                return GameController.Mode != GameMode.None;
            });

            if (GameController.Mode != GameMode.WaveDefense)
            {
                Destroy(this, 1.0f);
                yield break;
            }
        }

        [Button]
        private void StartNextWave()
        {
            StartCoroutine(GameController.StartNextWave(force: true));
        }
        
        [Button]
        private void SetWave(int wave)
        {
            GameController.CurrentWave = Math.Max(wave - 1, GameController.CurrentWave);
            StartCoroutine(GameController.StartNextWave(force: true));
        }
        
    }
}