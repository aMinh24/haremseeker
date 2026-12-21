using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using Resources = Game.Constants.Resources;

namespace Game.WaveDefense.UI
{
    public class TicketCounter : MonoBehaviour
    {
        [SerializeField] private CountdownTimer _timer;
        [SerializeField] private TextMeshProUGUI _counter;
        [SerializeField] private Transform _timerGroupTF;
        [SerializeField] private float _delayBetweenGetter = 10f;
        
        private Coroutine _runningGetter = null;

        private async void Start()
        {
            try
            {
                Common.gameConfig.WaveDefense.SetTicket(GameStorage.GetResourceQuantity(Resources.WaveDefenseTicket));
              
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                Common.gameConfig.WaveDefense.SetTicket(Application.isEditor ? 999 : 0);
            }

            _counter.text = Common.FormatTextMeshResource(
                Common.gameConfig.WaveDefense.TicketCount,
                GameConfig.MAX_WAVE_DEFENSE_TICKET, false, false);
            GameStorage.AddRefreshEvent(HandleOnResourceChanged);

            if (_timer != null)
            {
                await GetWaitTime();
                _timer.T_OnTimeOut += HandleOnTimeOut;
                if (!WaveDefenseController.HasEnoughTicket && !_timer.IsCoutingDown) 
                    _runningGetter = StartCoroutine(Common.IntervalCoroutine(() => GetWaitTime(), _delayBetweenGetter));
            }
            // Get wait time
            
        }

        private async Task GetWaitTime()
        {
            DateTime? waitUntil = null;
            var shouldCountdown = true;
            try
            {
                var rs = await ServerController.Instance.Rpc.WaveDefenseTicket(Common.gameConfig.Session);
                Logger.Info("TicketCounter -> WaveDefenseTicket", JsonConvert.SerializeObject(rs));
                var firstTime = rs.LastOrDefault();
                Logger.Info("TicketCounter -> firstTime", firstTime);
                if (firstTime != null)
                {
                    waitUntil = DateTime.Parse(firstTime).AddSeconds(5);
                }
                
                shouldCountdown = waitUntil != null && waitUntil > DateTime.Now;
                Logger.ConditionalInfo("TicketCounter -> shouldCountdown", isTrue: shouldCountdown);
                // else if (Application.isEditor)
                // {
                //     waitUntil = DateTime.Now.AddHours(1);
                // }
                
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                // if (Application.isEditor)
                // {
                //     waitUntil = DateTime.Now.AddHours(1);
                // }
            }
            
            _timerGroupTF.gameObject.SetActive(shouldCountdown);
            if (shouldCountdown)
            {
                _timer.T_OnTimeOut += HandleOnTimeOut;
                _timer.Countdown(waitUntil.Value);
            }   
            else
            {
                _timer.Reset(true);
            }
            
            if ((WaveDefenseController.HasEnoughTicket || _timer.IsCoutingDown) && _runningGetter != null)
            {
                StopCoroutine(_runningGetter);
                _runningGetter = null;
            }
        }


        private void HandleOnResourceChanged(List<ResourceCategories> resourceCategories)
        {
            if (!resourceCategories.Contains(ResourceCategories.Resource)) return;
            Common.gameConfig.WaveDefense.SetTicket(GameStorage.GetResourceQuantity(Resources.WaveDefenseTicket));
            if ((WaveDefenseController.HasEnoughTicket || _timer.IsCoutingDown) && _runningGetter != null)
            {
                StopCoroutine(_runningGetter);
                _runningGetter = null;
            }
        }

        private void OnDestroy()
        {
            GameStorage.RemoveRefreshEvent(HandleOnResourceChanged);
            if (_timer == null) return;
            _timer.T_OnTimeOut -= HandleOnTimeOut;
        }

        private async void HandleOnTimeOut()
        {
            Logger.Info("Time out!!");
            // reload resource
            await Task.WhenAll(
                GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
                {
                    ResourceCategories.Resource
                }),
                GetWaitTime()
            );
        }
    }
}