using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Rougelike.Entities;
using Nakama;
using NaughtyAttributes;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Generator
{
    public class GameGeneratorScene : MonoBehaviour
    {

        [SerializeField] private FormController _loginForm;
        [SerializeField] private InputField _idInput;
        [SerializeField] private InputField _passwordInput;

        [SerializeField] private PlayerDataTile _playerTileTemplate;
        [SerializeField] private RectTransform _playerTileContainerRTF;

        private APICaller _api = new APICaller();
        private PlayerDataTile _p1Tile;
        private PlayerDataTile _p2Tile;
        // private BettingMatch bettingMatch = null;

        [Header("UI")] [SerializeField] private GameObject _waitingPanel;
        [SerializeField] private CountdownTimer _timer;
        [SerializeField] private Button _startDevBtn;
        [SerializeField] private Button _startLiveBtn;
        [SerializeField] private Button _startBothBtn;
        [SerializeField] private Button _startDebugBtn;
        [SerializeField] private Button _startLiveDevDebugBtn;
        [SerializeField] private TextMeshProUGUI _autoLiveText;

        private void Awake()
        {
            Screen.SetResolution(1024, 576, false);
            Application.targetFrameRate = 30;
        }

        private void ToggleButtons(bool shown = false)
        {
            _startDevBtn.gameObject.SetActive(shown);
            _startLiveBtn.gameObject.SetActive(shown);
            _startBothBtn.gameObject.SetActive(shown);
            _startDebugBtn.gameObject.SetActive(shown);
            _startLiveDevDebugBtn.gameObject.SetActive(shown);
        }

        private void Start()
        {
            _waitingPanel.SetActive(false);
            Logger.Info(Common.gameConfig.Units.Count.ToString());
            UnityThread.initUnityThread();

            if (GameConfig.GeneratorPipelines.Any())
            {
                ToggleButtons(false);
                StartCoroutine(StartSimulatingMatch(GameConfig.GeneratorPipelines));
            }
            else
            {
                StartCoroutine(AutoPlayLive());
            }
        }

        private IEnumerator AutoPlayLive()
        {
            var counter = 0;

            _autoLiveText.gameObject.SetActive(true);

            while (counter < 60)
            {
                if (GameConfig.GeneratorPipelines.Any()) break;

                yield return new WaitForSeconds(1);

                counter++;

                _autoLiveText.text = $"Auto generate match (pro server) after {60 - counter}s";
            }

            _autoLiveText.gameObject.SetActive(false);
            if (GameConfig.GeneratorPipelines.Any()) yield break;

            GoLive();
        }

        public void GoDebug()
        {
            GameConfig.GeneratorPipelines.ForceAdd("debug");

            ToggleButtons(false);
            StartCoroutine(StartSimulatingMatch(GameConfig.GeneratorPipelines));
        }
        
        public void GoLiveDevDebug()
        {
            GameConfig.GeneratorPipelines.ForceAdd("live");
            GameConfig.GeneratorPipelines.ForceAdd("dev");
            GameConfig.GeneratorPipelines.ForceAdd("debug");

            ToggleButtons(false);
            StartCoroutine(StartSimulatingMatch(GameConfig.GeneratorPipelines));
        }

        public void GoLive()
        {
            GameConfig.GeneratorPipelines.ForceAdd("live");

            ToggleButtons(false);
            StartCoroutine(StartSimulatingMatch(GameConfig.GeneratorPipelines));
        }

        public void GoDev()
        {
            GameConfig.GeneratorPipelines.ForceAdd("dev");

            ToggleButtons(false);
            StartCoroutine(StartSimulatingMatch(GameConfig.GeneratorPipelines));
        }

        public void GoBoth()
        {
            GameConfig.GeneratorPipelines.ForceAdd("live");
            GameConfig.GeneratorPipelines.ForceAdd("dev");

            ToggleButtons(false);
            StartCoroutine(StartSimulatingMatch(GameConfig.GeneratorPipelines));
        }

        private void OnApplicationQuit()
        {
            Application.Quit();
        }

        public IEnumerator GetBettingMatchFromQueue(
            Action<BettingMatch, RpcResponseOpponentData, RpcResponseOpponentData> onMatchResolved = null)
        {
            BettingMatch bettingMatch = null;

            yield return _api.SendPostRequest($"{GameConfig.GeneratorDomain}/core/v1/betting/get-betting-queue",
                onSuccess: (rs, req) =>
                {
                    var rsObj = JsonConvert.DeserializeObject<RpcResponseBettingMatch>(rs);
                    bettingMatch = rsObj.Data;
                }, onFailed: (error, req) => { bettingMatch = null; }, bodyString: "{}");

            if (bettingMatch == null)
            {
                Logger.InvalidInfo("No match found, resting...");
                onMatchResolved?.Invoke(null, null, null);
                yield break;
            }

            RpcResponseOpponentData p1Data = null;
            RpcResponseOpponentData p2Data = null;

            yield return _api.SendPostRequest($"{GameConfig.GeneratorDomain}/core/v1/betting/get-opponent-data",
                JsonConvert.SerializeObject(new Dictionary<string, object>()
                {
                    {
                        "payload", JsonConvert.SerializeObject(new BettingMatchRequest()
                        {
                            betting_match_id = bettingMatch.Id
                        })
                    }
                }),
                onSuccess: (rs, req) =>
                {
                    var bettingData = JsonConvert.DeserializeObject<RpcResponseBetOpponentData>(rs);
                    p1Data = bettingData.Data1;
                    p2Data = bettingData.Data2;
                },
                onFailed: (rs, req) =>
                {
                    p1Data = null;
                    p2Data = null;
                });

            if (p1Data == null || p2Data == null)
            {
                Logger.InvalidInfo("Invalid data, resting...");
                onMatchResolved?.Invoke(null, null, null);
                yield break;
            }

            onMatchResolved?.Invoke(bettingMatch, p1Data, p2Data);
        }

        public IEnumerator StartSimulatingMatch(List<string> pipelines)
        {
            var domainByPipeline = new Dictionary<string, string>()
            {
                { "dev", "https://server-dev.runeseeker.com" },
                { "live", "https://rs-hcm.runeseeker.com" },
            };

            var shouldRest = false;
            _timer.T_OnTimeOut += () =>
            {
                Logger.Info("Time out!!!");
                shouldRest = false;
            };
            _waitingPanel.SetActive(false);
            while (true)
            {
                foreach (var pipeline in pipelines)
                {
                    shouldRest = true;
                    GameConfig.GeneratorDomain = domainByPipeline.GetValueOrDefault(pipeline);
                    switch (pipeline)
                    {
                        case "dev":
                        case "live":
                        {
                            var p1Data = new RpcResponseOpponentData();
                            var p2Data = new RpcResponseOpponentData();
                            var bettingMatch = new BettingMatch();
                            yield return GetBettingMatchFromQueue((matchBettingMatchData, matchP1Data, matchP2Data) =>
                            {
                                bettingMatch = matchBettingMatchData;
                                p1Data = matchP1Data;
                                p2Data = matchP2Data;
                                shouldRest = matchP1Data is null;
                            });

                            // IF no match found, rest for 1 minute
                            if (shouldRest) continue;

                            // Start simulate
                            var shouldStop = false;
                            yield return StartSimulate(bettingMatch,
                                p1Data,
                                p2Data,
                                pipeline,
                                () => { shouldStop = true; });
                            if (shouldStop) yield break;
                            break;
                        }
                        case "debug":
                        {
                            var shouldStop = false;
                            yield return StartSimulate(Common.GetUniqueId(),
                                pipeline,
                                new Challenger() {id = "debug1"},
                                new Challenger() {id = "debug2"},
                                Common.gameConfig.Simulator.PickUnitFromPool(3).Select(uId =>
                                {
                                    return new UnitInitData()
                                    {
                                        config = Common.gameConfig.Units.First(u => u.unitInfo.id == uId),
                                        id = uId,
                                    };
                                }).ToList(),
                                Common.gameConfig.Simulator.PickUnitFromPool(3).Select(uId =>
                                {
                                    return new UnitInitData()
                                    {
                                        config = Common.gameConfig.Units.First(u => u.unitInfo.id == uId),
                                        id = uId,
                                    };
                                }).ToList(),
                                Common.gameConfig.Simulator.PickCardFromPool(100),
                                Common.gameConfig.Simulator.PickCardFromPool(100),
                                () => { shouldStop = true; });
                            if (shouldStop) yield break;
                            break;
                        }
                    }
                }

                if (shouldRest)
                {
                    _waitingPanel.SetActive(true);
                    _timer.Countdown(DateTime.Now.AddMinutes(1));
                    yield return new WaitUntil(() => !shouldRest);
                    _waitingPanel.SetActive(false);
                }
            }
        }

        public void GetMatchList()
        {
            StartCoroutine(GetBettingMatchFromQueue());
        }

        public IEnumerator StartSimulate(
            string matchId,
            string pipeline,
            Challenger p1,
            Challenger p2,
            List<UnitInitData> p1Units,
            List<UnitInitData> p2Units,
            List<string> p1Cards,
            List<string> p2Cards,
            Action onSuccess = null)
        {
            
            CleanUpContainer();
            //
            _p1Tile = Instantiate(_playerTileTemplate, _playerTileContainerRTF);
            _p1Tile.gameObject.SetActive(true);
            // _p1Tile.Challenger = new Challenger() { id = bettingMatch.UserId1};
            // _p1Tile.Data = p1Data;
            // _p1Tile.Render();
            _p2Tile = Instantiate(_playerTileTemplate, _playerTileContainerRTF);
            _p2Tile.gameObject.SetActive(true);
            // _p2Tile.Challenger = new Challenger() { id = bettingMatch.UserId2};
            // _p2Tile.Data = p2Data;
            // _p2Tile.Render();
            
            _p1Tile.Render(p1, p1Units.Select(u => u.id).ToList(), p1Cards);
            _p2Tile.Render(p2, p2Units.Select(u => u.id).ToList(), p2Cards);

            yield return new WaitForSeconds(3);
            
            Common.gameConfig.Simulator.CurrentMatchId = matchId;

            Common.LoadScene(GameScenes.Game01, new RSLoadSceneData()
            {
                initGameData = new RSInitGameData()
                {
                    gameMode = GameMode.Simulation,
                    simulationData = new RSInitSimulationData()
                    {
                        player1 = p1,
                        player2 = p2,
                        player1Units = p1Units,
                        player2Units = p2Units,
                        player1RuneIds = p1Cards,
                        player2RuneIds = p2Cards,
                        pipeline = pipeline
                    }
                }
            }, forceClearPersistentAddressable: true);
            
            onSuccess?.Invoke();
            yield break;
        }

        public IEnumerator StartSimulate(
            BettingMatch match,
            RpcResponseOpponentData p1Data,
            RpcResponseOpponentData p2Data, 
            string pipeline,
            Action onSuccess = null)
        {
            if (match == null) yield break;

            var p1Units = p1Data.Units.Take(3).Select(uD =>
            {
                return new UnitInitData()
                {
                    config = Common.gameConfig.Units.First(u => u.unitInfo.id == uD.ResourceId),
                    id = uD.ResourceId,
                    starCount = uD.Star,
                };
            }).ToList();
            var p2Units = p2Data.Units.Take(3).Select(uD =>
            {
                return new UnitInitData()
                {
                    unitResourceId = uD.Id,
                    config = Common.gameConfig.Units.First(u => u.unitInfo.id == uD.ResourceId),
                    id = uD.ResourceId,
                    starCount = uD.Star,
                };
            }).ToList();

            var p1Cards = p1Data.UnitCards
                .Where(c => p1Units.Any(u => u.unitResourceId == c.UnitResourceId))
                .Select(cD => { return cD.ResourceId; })
                .ToList();
            var p2Cards = p2Data.UnitCards
                .Where(c => p2Units.Any(u => u.unitResourceId == c.UnitResourceId))
                .Select(cD => { return cD.ResourceId; })
                .ToList();


            yield return StartSimulate(match.Id, 
                pipeline,
                new Challenger() {id = match.UserId1},
                new Challenger() {id = match.UserId2},
                p1Units, p2Units, p1Cards, p2Cards, onSuccess);
        }

        private void CleanUpContainer()
        {
            foreach (Transform child in _playerTileContainerRTF)
            {
                if (child.gameObject.activeSelf) Destroy(child);
            }
        }
    }
}