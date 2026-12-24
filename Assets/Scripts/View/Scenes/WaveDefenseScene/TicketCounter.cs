using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Core.Messaging;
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
            if (Common.gameConfig?.WaveDefense == null) return;
            try
            {
                Common.gameConfig.WaveDefense.SetTicket(GameStorage.GetResourceQuantity(Resources.WaveDefenseTicket));
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                Common.gameConfig.WaveDefense.SetTicket(Application.isEditor ? 999 : 0);
            }

            if (_counter != null)
            {
                _counter.text = Common.FormatTextMeshResource(
                    Common.gameConfig.WaveDefense.TicketCount,
                    GameConfig.MAX_WAVE_DEFENSE_TICKET, false, false);
            }
            _refreshSub?.Dispose();
            _refreshSub = GameMessenger.Global.Subscribe<ResourcesRefreshedMessage, TicketCounter>(
                this,
                static (self, msg) => self.HandleOnResourceChanged(msg.Categories));

            if (_timer != null)
            {
                await GetWaitTime();
                _timer.T_OnTimeOut += HandleOnTimeOut;
                if (!WaveDefenseController.HasEnoughTicket && !_timer.IsCoutingDown)
                    _runningGetter = StartCoroutine(Common.IntervalCoroutine(() => GetWaitTime(), _delayBetweenGetter));
            }
        }

        private async Task GetWaitTime()
        {
            DateTime? waitUntil = null;
            var shouldCountdown = false;
            try
            {
                if (ServerController.Instance?.RpcClient != null && Common.gameConfig?.Session != null)
                {
                    var rs = await ServerController.Instance.RpcClient.WaveDefenseTicket(Common.gameConfig.Session);
                    Logger.Info("TicketCounter -> WaveDefenseTicket", JsonConvert.SerializeObject(rs));
                    var firstTime = rs?.LastOrDefault();
                    Logger.Info("TicketCounter -> firstTime", firstTime);
                    if (!string.IsNullOrEmpty(firstTime) && DateTime.TryParse(firstTime, out var parsedTime))
                    {
                        waitUntil = parsedTime.AddSeconds(5);
                    }

                    shouldCountdown = waitUntil != null && waitUntil > DateTime.Now;
                    Logger.ConditionalInfo("TicketCounter -> shouldCountdown", isTrue: shouldCountdown);
                }
            }
            catch (Exception e)
            {
                Logger.Exception(e);
            }

            if (_timerGroupTF != null) _timerGroupTF.gameObject.SetActive(shouldCountdown);
            if (_timer != null)
            {
                if (shouldCountdown)
                {
                    _timer.T_OnTimeOut += HandleOnTimeOut;
                    _timer.Countdown(waitUntil.Value);
                }
                else
                {
                    _timer.Reset(true);
                }
            }

            if ((WaveDefenseController.HasEnoughTicket || (_timer != null && _timer.IsCoutingDown)) && _runningGetter != null)
            {
                StopCoroutine(_runningGetter);
                _runningGetter = null;
            }
        }


        private ISubscription _refreshSub;

        private void HandleOnResourceChanged(IReadOnlyList<ResourceCategories> resourceCategories)
        {
            if (resourceCategories == null || !resourceCategories.Contains(ResourceCategories.Resource)) return;
            Common.gameConfig.WaveDefense.SetTicket(GameStorage.GetResourceQuantity(Resources.WaveDefenseTicket));
            if ((WaveDefenseController.HasEnoughTicket || _timer.IsCoutingDown) && _runningGetter != null)
            {
                StopCoroutine(_runningGetter);
                _runningGetter = null;
            }
        }

        private void OnDestroy()
        {
            _refreshSub?.Dispose();
            _refreshSub = null;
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