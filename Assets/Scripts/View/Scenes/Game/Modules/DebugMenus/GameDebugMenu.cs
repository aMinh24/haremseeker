using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    public enum GameDebugMenuType
    {
        MainMenu,
        CardMenu,
        WaveDefenseMenu,
        CampaignMenu,
        VisualMenu
    }

    [Serializable]
    public class GameDebugButtonData
    {
        public string label;
        public bool isAvailable;

        public GameDebugButtonData(string label, bool isAvailable = true)
        {
            this.label = label;
            this.isAvailable = isAvailable;
        }
    }

    public class GameDebugMenu : MonoBehaviour
    {
        public GameObject buttonPrefab;
        public Action restartGame;
        public Action showCard;
        public Action<GameDebugMenuType> showMenu;
        public Action<bool, int> autoPlaceCard;
        public Action rollbackCard;
        public Action gamePause;
        public Action instantWin;
        public Action instantLose;
        public Action triggerTerrainShard;
        public Action triggerUnitShard;
        public Action lowAllEnemyHP;
        public Action lowAllAlliesHP;
        public Action fillAllAlliesHP;
        public Action lowAllSubUnitHP;
        public Action clearCache;
        [HideInInspector] public Game01 gameController;

        [Header("Sub menus")] public GameObject waveDefendMenu;
        public GameObject campaignMenu;

        public GameDebugMenuType menuType = GameDebugMenuType.MainMenu;

        private void Start()
        {
            Dictionary<GameDebugButtonData, Action> menus = null;
            var width = 280;
            var x = 0;

            switch (menuType)
            {
                // case GameDebugMenuType.VisualMenu:
                // {
                //    menus = new Dictionary<GameDebugButtonData, Action>()
                //    {
                //       { new GameDebugButtonData("Show Victory phase"), () => ExecuteAction(() => gameController.gameHID.TogglePhase(GamePhases.VictoryPhase), true) },
                //       { new GameDebugButtonData("Show Defeat phase"), () => ExecuteAction(() => gameController.gameHID.TogglePhase(GamePhases.DefeatPhase), true) },
                //       { new GameDebugButtonData("Show Command phase"), () => ExecuteAction(() => gameController.gameHID.TogglePhase(GamePhases.CommandPhase), true) },
                //    };
                //    width = 180;
                //    x = 0;
                //    break;
                // }
                case GameDebugMenuType.CardMenu:
                    menus = new Dictionary<GameDebugButtonData, Action>()
                    {
                        {
                            new GameDebugButtonData("Place Card 1"),
                            () => ExecuteAction(() => autoPlaceCard(false, 0), false)
                        },
                        {
                            new GameDebugButtonData("Place Card 2"),
                            () => ExecuteAction(() => autoPlaceCard(false, 1), false)
                        },
                        {
                            new GameDebugButtonData("Place Card 3"),
                            () => ExecuteAction(() => autoPlaceCard(false, 2), false)
                        },
                        {
                            new GameDebugButtonData("Place Card 4"),
                            () => ExecuteAction(() => autoPlaceCard(false, 3), false)
                        },
                        {
                            new GameDebugButtonData("Place All Card"),
                            () => ExecuteAction(() => autoPlaceCard(false, -1), false)
                        },
                        {
                            new GameDebugButtonData("Place All Card (enemy)"),
                            () => ExecuteAction(() => autoPlaceCard(true, -1), false)
                        },
                        { new GameDebugButtonData("Rollback"), () => ExecuteAction(rollbackCard, false) },
                        { new GameDebugButtonData("Skip Cards"), () => ExecuteAction(showCard, false) },
                        { new GameDebugButtonData("Close"), () => ExecuteAction(null) },
                    };
                    width = 180;
                    x = -950;
                    break;
                default:
                case GameDebugMenuType.MainMenu:
                    menus = new Dictionary<GameDebugButtonData, Action>()
                    {
                        { new GameDebugButtonData("Game Pause"), () => ExecuteAction(gamePause) },
                        { new GameDebugButtonData("Restart Game"), () => ExecuteAction(restartGame) },
                        { new GameDebugButtonData("Instant Win"), () => ExecuteAction(instantWin) },
                        { new GameDebugButtonData("Instant Lose"), () => ExecuteAction(instantLose) },
                        { new GameDebugButtonData("Trigger Terrain Shard"), () => ExecuteAction(triggerTerrainShard) },
                        { new GameDebugButtonData("Trigger Unit Shard"), () => ExecuteAction(triggerUnitShard) },
                        { new GameDebugButtonData("Low All Enemy HP"), () => ExecuteAction(lowAllEnemyHP) },
                        { new GameDebugButtonData("Low All Allies HP"), () => ExecuteAction(lowAllAlliesHP) },
                        { new GameDebugButtonData("Fill All Allies HP"), () => ExecuteAction(fillAllAlliesHP) },
                        { new GameDebugButtonData("Low All SubUnit HP"), () => ExecuteAction(lowAllSubUnitHP) },
                        { new GameDebugButtonData("Clear cache"), () => ExecuteAction(clearCache) },
                        {
                            new GameDebugButtonData("Card MENU"),
                            () => ExecuteAction(() => showMenu(GameDebugMenuType.CardMenu))
                        },
                        {
                            new GameDebugButtonData("Game Visual MENU"),
                            () => ExecuteAction(() => showMenu(GameDebugMenuType.VisualMenu))
                        },
                        {
                            new GameDebugButtonData("Wave defense MENU",
                                gameController.Mode == GameMode.WaveDefense),
                            () => ExecuteAction(() =>
                            {
                                menuType = GameDebugMenuType.WaveDefenseMenu;
                                ModalController.Instance.OpenModal(
                                    waveDefendMenu,
                                    onBeforeModalSpawn: modal =>
                                    {
                                        var controller = modal.GetComponent<WaveDefendMenu>();
                                        controller.gameController = gameController;
                                        controller.RefreshData();
                                    }
                                );
                            })
                        },
                        {
                            new GameDebugButtonData("Campaign MENU",
                                gameController.Mode == GameMode.Campaign),
                            () => ExecuteAction(() =>
                            {
                                menuType = GameDebugMenuType.CampaignMenu;
                                ModalController.Instance.OpenModal(
                                    campaignMenu,
                                    onBeforeModalSpawn: modal =>
                                    {
                                        var controller = modal.GetComponent<CampaignMenu>();
                                        controller.gameController = gameController;
                                        controller.RefreshData();
                                    }
                                );
                            })
                        }
                    };
                    break;
            }

            setupMenu(menus, width, x);
        }


        private void setupMenu(Dictionary<GameDebugButtonData, Action> menus, int width = 280, int x = 0)
        {
            var titles = menus.Keys.ToList();

            var parent = buttonPrefab.transform.parent.gameObject;
            for (var i = 0; i < parent.transform.childCount; i++)
            {
                var obj = parent.transform.GetChild(i).gameObject;
                if (obj.Equals(buttonPrefab)) continue;
                Destroy(obj);
            }

            buttonPrefab.SetActive(true);

            for (var i = titles.Count - 1; i >= 0; i--)
            {
                var title = titles[i];
                var action = menus[title];

                var obj = Common.duplicateObject(buttonPrefab, parent: buttonPrefab.transform.parent);
                obj.transform.localScale = Vector3.one;
                var button = obj.GetComponent<Button>();
                var label = obj.transform.GetChild(0).GetComponent<TextMeshProUGUI>();
                label.text = titles[i].label;
                label.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
                button.interactable = titles[i].isAvailable;
                button.onClick.AddListener(() => { action.Invoke(); });
            }

            buttonPrefab.SetActive(false);

            var rectTransform = gameObject.GetComponent<RectTransform>();
            rectTransform.sizeDelta = new Vector2(width, menus.Count * 60);
            rectTransform.anchoredPosition = new Vector2(x, 0);


            var menuScale = Common.IsTablet ? 1.76f : 1.35f;
            gameObject.transform.localScale = new Vector3(menuScale, menuScale, 1);
        }


        private void ExecuteAction(Action action, bool closeModal = true)
        {
            action?.Invoke();
            if (closeModal) ModalController.Instance.CloseModal(gameObject);
        }
    }
}