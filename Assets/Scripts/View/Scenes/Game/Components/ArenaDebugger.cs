using System.Collections;
using System.Collections.Generic;
using NaughtyAttributes;
using UnityEngine;

namespace Game.Components
{
    public class ArenaDebugger : MonoBehaviour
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

            if (GameController.Mode != GameMode.Campaign)
            {
                Destroy(this, 1.0f);
                yield break;
            }
        }
    }
}