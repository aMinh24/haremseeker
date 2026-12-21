using System;
using System.Collections.Generic;
using Game.Rougelike.Entities;
using NaughtyAttributes;
using UnityEngine;

namespace Game.Rougelike.UI
{
    public class MiniMap : MonoBehaviour
    {
        [Button]
        private void TestAction()
        {
            RenderMap();
        }
        
        [Header("Modals")] [SerializeField] private GameObject _minimapModalTemplate;
        [SerializeField] private GameObject _boxRed;
        [SerializeField] private GameObject _boxNormal;
        [SerializeField] private GameObject _boxMini;
        [SerializeField] private GameObject _lineNormal;
        [SerializeField] private GameObject _lineRed;
        [SerializeField] private GameObject _container;
        public void OpenModal()
        {
            ModalController.Instance?.OpenModal(_minimapModalTemplate);
        }

        private void OnEnable()
        {
            RenderMap();
        }

        
        /// <summary>
        /// Render current map
        /// </summary>
        public void RenderMap()
        {
            clearChild(_container);
            var gates = new Dictionary<MapPos, Dictionary<string,MapPos>>();
            var unlockedMaps = new List<MapPos>();


            var currentPos = Common.gameConfig.Rougelike.PlayerData.currentMapPos;
            foreach (var mapPos in RougelikeController.WorldMapData.maps.Keys)
            {
                // print($"==== Map {mapPos}====");
                var mapData = RougelikeController.WorldMapData.maps[mapPos];
                if(!mapData.isEntered) continue;
                unlockedMaps.Add(mapPos);
                
                var mapGates = new Dictionary<string, MapPos>();
                foreach (var cellPos in mapData.cells.Keys)
                {
                    var cellData = mapData.cells[cellPos];
                    if(cellData.type != MapCellType.EngageNode) continue;
                    if(cellData.engageData.type is not (MapEngageCellType.Gate or MapEngageCellType.Boss)) continue;
                    if (cellData.engageData.gateDestinationMapPos == new MapPos(mapPos.x, mapPos.y + 1))
                        mapGates.Add("B", cellData.engageData.gateDestinationMapPos);
                    if (cellData.engageData.gateDestinationMapPos == new MapPos(mapPos.x+1, mapPos.y))
                        mapGates.Add("R", cellData.engageData.gateDestinationMapPos);
                }
                gates.Add(mapPos, mapGates);
                
                var isCurrentPos = currentPos == mapPos;
                var box = Common.duplicateObject( isCurrentPos ? _boxRed : _boxNormal, null, _container.transform);
                box.SetActive(true);
                box.transform.localPosition = new Vector3(mapPos.x * 60, -mapPos.y * 60, 0);
                
            }

            foreach (var mapPos in gates.Keys)
            {
                if(!unlockedMaps.Contains(mapPos)) continue;
                foreach (var item in gates[mapPos])
                {
                    if(!unlockedMaps.Contains(item.Value)) continue;
                    var isNextToCurrentPos = currentPos == item.Value;
                    var isCurrentPos = currentPos == mapPos || isNextToCurrentPos;
                    var lineBox = Common.duplicateObject( isCurrentPos ? _lineRed : _lineNormal, null, _container.transform);
                    lineBox.SetActive(true);
                    lineBox.transform.localPosition = item.Key.Equals("R") ? new Vector3((mapPos.x * 60) + 29, -mapPos.y * 60, 0) : 
                        new Vector3((mapPos.x * 60), (-mapPos.y * 60) - 30, 0);
                    if(item.Key == "B") lineBox.transform.rotation = Quaternion.Euler(0,0,currentPos == item.Value ? 90 : -90);
                    else if(isNextToCurrentPos) lineBox.transform.rotation = Quaternion.Euler(0,0,180);
                }
            }

            var offset = new Vector3(-6.6f, 16.5f);
            _container.transform.localPosition = new Vector3(-currentPos.x * 50, currentPos.y*50) + offset;
            
            // print($"Render map done {currentPos}");
        }

        private void clearChild(GameObject container)
        {
            for (var i = 0; i < container.transform.childCount; i++)
            {
                var child = container.transform.GetChild(i).gameObject;
                if(!child.activeSelf) continue;
                Destroy(child);
            }
        }
    }
}