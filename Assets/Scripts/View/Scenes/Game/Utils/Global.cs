using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game
{
    public class GameHelper
    {
        public GameGlobalConfig config;
        
        public GameHelper()
        {
            config = new GameGlobalConfig();
        }
        
        public RSPoint ReversePoint(RSPoint point)
        {
            var rs = new RSPoint(point.X * -1, point.Y);
            // Logger.Info("Reversed",$"{point.ToString()} -> {rs.ToString()}");
            return new RSPoint(point.X * -1, point.Y);
        }

        public BattleCell createBattleCell(GameObject gameObject, RSPoint point, CellInfo cellInfo,
            Transform parentTf = null)
        {
            var objgameObject = Object.Instantiate(gameObject, parentTf, false);
            if (parentTf != null) objgameObject.transform.SetParent(parentTf);
            objgameObject.transform.localPosition = getCellPosition(point);
            var cell = objgameObject.GetComponent<BattleCell>();
            cell.location = point;
            cell.Info = cellInfo;
            return cell;
        }


        public Vector3 getCellPosition(RSPoint point)
        {
            var isOddColumn = point.X % 2 == 0;

            var x = point.X * config.boxSideX;
            var y = point.Y * (config.boxSideY * 2);

            if (!isOddColumn)
            {
                y = y + config.boxSideY;
            }

            y = y + config.offsetY;
            x = x + config.offsetX;
            return new Vector3(x, y);
        }
        
        public  int GetCommandPhaseDelay(GameMode mode) {
            switch(mode) {
                case GameMode.Tutorial:
                {
                    return 0;
                }
                case GameMode.Campaign: 
                case GameMode.RogueLike:
                case GameMode.WaveDefense:
                case GameMode.Tower:
                    // return 40;
                    return 0;
                case GameMode.Playback:
                    return 2;
                case GameMode.Simulation:
                    return 5;
                default:
                    return 20;
            }
        }

        public IEnumerator DelayCoroutine(float seconds = 0, Action cb = null)
        {
            yield return Delay(seconds);
            cb?.Invoke();

        }
        
        public IEnumerator Delay(float seconds)
        {
            // if (GameConfig.ShouldSkipVisual) yield break;
            yield return new WaitForSeconds(seconds);
        }


        public IEnumerator DelayRealtime(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);

        }
        
        public  int GetInitPhaseDelay(GameMode mode) {
            switch(mode) {
                case GameMode.Tutorial:
                {
                    return 0;
                }
                case GameMode.Campaign: 
                case GameMode.RogueLike:
                case GameMode.WaveDefense:
                case GameMode.Tower:
                    // return 40;
                    return 0;
                case GameMode.Playback:
                    return 2;
                case GameMode.Simulation:
                    return 5;
                default:
                    return 20;
            }
        }
        
        public Dictionary<string, object> GetCell3LocationData(List<RSPoint> locations)
        {

            var center = RSPoint.Empty;
            var bottomPoint = RSPoint.Empty;
            var isCellUp = false;
            var position = Vector3.zero;

            for (var i = 0; i < 3; i++)
            {
                var item = locations[i];
                var item1 = locations[i + 1 < 3 ? i + 1 : i - 2];
                var item2 = locations[i + 2 < 3 ? i + 2 : i - 1];
                if ((item.X >= item1.X || item.X <= item2.X) && (item.X <= item1.X || item.X >= item2.X)) continue;
                center = item;
                if (item.Y == item1.Y)
                {
                    isCellUp = item.X % 2 != 0;
                }
                else
                {
                    isCellUp = item.Y > item1.Y;
                }

                bottomPoint = item1;

                var point = getCellPosition(item);
                var point1 = getCellPosition(item1);
                var point2 = getCellPosition(item2);

                var centerX = point1.x > point2.x
                    ? ((point1.x - point2.x) / 2) + point2.x
                    : ((point2.x - point1.x) / 2) + point1.x;
                var centerY = point.y > point2.y
                    ? ((point.y - point2.y) / 2) + point2.y
                    : ((point2.y - point.y) / 2) + point.y;

                position = new Vector3(centerX, centerY);
                break;
            }

            return new Dictionary<string, object>()
            {
                { "center", center },
                { "bottomPoint", bottomPoint },
                { "isCellUp", isCellUp },
                { "position", position },
            };
        }
    }
}