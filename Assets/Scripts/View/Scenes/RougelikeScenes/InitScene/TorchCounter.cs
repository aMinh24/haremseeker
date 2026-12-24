using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Core.Messaging;
using NaughtyAttributes;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using Resources = Game.Constants.Resources;

namespace Game.Rougelike.UI
{
    public class TorchCounter : MonoBehaviour
    {
        [SerializeField] private CountdownTimer _timer;
        [SerializeField] private TextMeshProUGUI _counter;
        [SerializeField] private float _delayBetweenGetter = 10f;

        private Coroutine _runningGetter = null;

        private void Awake()
        {
            _timer.gameObject.SetActive(false);
            _timer.T_OnTimeOut += () => Refresh();
        }

        [Button]
        private void Refresh(){
                      _counter.text = Common.FormatTextMeshResource(
                Common.gameConfig.Rougelike.PlayerData.lightFuel, 
                GameConfig.Roguelike.MAX_TORCH, false, false);
        }
        private void Start()
        {
            
            _counter.text = Common.FormatTextMeshResource(
                Common.gameConfig.Rougelike.PlayerData?.lightFuel ?? 0, 
                GameConfig.Roguelike.MAX_TORCH, false, false);
            
            Common.gameConfig.Rougelike.OnResourceChanged += HandleOnTorchChanged;
            _refreshSub?.Dispose();
            _refreshSub = GameMessenger.Global.Subscribe<ResourcesRefreshedMessage, TorchCounter>(
                this,
                static (self, msg) => self.HandleOnResourceChanged(msg.Categories));
            if (!RougelikeController.HasMaxTorch && !_timer.IsCoutingDown) 
                _runningGetter = StartCoroutine(Common.IntervalCoroutine(() => GetWaitTime(), _delayBetweenGetter));
        }

        private ISubscription _refreshSub;

        private async void HandleOnResourceChanged(IReadOnlyList<ResourceCategories> resourceCategories)
        {
            if (resourceCategories == null || !resourceCategories.Contains(ResourceCategories.Resource)) return;
            var lightFuelCount = GameStorage.GetResourceQuantity(Resources.LightFuel);
            await Common.gameConfig.Rougelike.AdjustTorchByAmount(lightFuelCount, false, true);
        }

        private void OnDestroy()
        {
            _refreshSub?.Dispose();
            _refreshSub = null;
            if (Common.gameConfig?.Rougelike != null)
            {
                Common.gameConfig.Rougelike.OnResourceChanged -= HandleOnTorchChanged;
            }
            if (_runningGetter != null)
            {
                StopCoroutine(_runningGetter);
                _runningGetter = null;
            }
        }


        private async Task GetWaitTime()
        {
            if (ServerController.Instance?.RpcClient == null) return;
            var rs = await ServerController.Instance.RpcClient.LightFuelTicket(Common.gameConfig.Session);
            Logger.Info("TorchCount -> LightFuelTicket", JsonConvert.SerializeObject(rs));
            var firstTime = rs?.LastOrDefault();
            Logger.Info("TorchCounter -> firstTime", firstTime);
            DateTime? waitUntil = null;
            if (!string.IsNullOrEmpty(firstTime) && DateTime.TryParse(firstTime, out var parsedTime))
            {
                waitUntil = parsedTime.AddSeconds(5);
            }


            var shouldCountdown = waitUntil != null && waitUntil > DateTime.Now;
            Logger.ConditionalInfo("TorchCounter -> shouldCountdown", isTrue: shouldCountdown);
            _timer.gameObject.SetActive(shouldCountdown);
            if (shouldCountdown)
            {
                _timer.T_OnTimeOut += HandleOnTimeOut;
                _timer.Countdown(waitUntil.Value);
            }
            else
            {
                _timer.Reset(true);
            }

            if ((RougelikeController.HasMaxTorch || _timer.IsCoutingDown) && _runningGetter != null)
            {
                StopCoroutine(_runningGetter);
                _runningGetter = null;
            }
        }

        private void HandleOnTorchChanged()
        {
            Logger.Info("Torch changed, re-rendering");
            _counter.text = Common.FormatTextMeshResource(
                Common.gameConfig.Rougelike.PlayerData.lightFuel, 
                GameConfig.Roguelike.MAX_TORCH, false, false);
            if (!RougelikeController.HasMaxTorch && !_timer.IsCoutingDown)
            {
                if (_runningGetter != null) StopCoroutine(_runningGetter);
                _runningGetter = StartCoroutine(Common.IntervalCoroutine(() => GetWaitTime(), _delayBetweenGetter));
            }
        }

        private async void HandleOnTimeOut()
        {
            Logger.Info("Time out!!");
            
            // reload resource
            await Task.WhenAll(
                GetWaitTime(),
                GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
                {
                    ResourceCategories.Resource
                }));
        }
    }
}