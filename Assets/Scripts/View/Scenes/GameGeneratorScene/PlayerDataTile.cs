using System.Collections.Generic;
using System.Linq;
using HaremSeeker.Offline;
using TMPro;
using UnityEngine;

namespace Game.Generator
{
    public class PlayerDataTile : MonoBehaviour
    {
        
        [SerializeField] private TextMeshProUGUI _username;
        [SerializeField] private UnitAvatar _avatarTemplate;
        [SerializeField] private RectTransform _avatarContainer;
        [SerializeField] private TextMeshProUGUI _cardIds;

        private Challenger _challenger;

        public Challenger Challenger
        {
            get => _challenger;
            set
            {
                _challenger = value;
            }
        }

        // private RpcResponseOpponentData _data;
        // public RpcResponseOpponentData Data
        // {
        //     get => _data;
        //     set
        //     {
        //         _data = value;
        //         Render();
        //     }
        // }
        
        public void Render(Challenger challenger, 
            List<string> unitIds, 
            List<string> cardIds )
        { 
            _challenger = challenger;
            
            Logger.Info("Rendering");
            _username.text = _challenger.name;
            foreach (var id in unitIds)
            {
                var avatar = Instantiate(_avatarTemplate, _avatarContainer);
                avatar.gameObject.SetActive(true);
                avatar.unitId = id;
            }
            foreach (var id in cardIds)
            {
                _cardIds.text += "\n";
                _cardIds.text += id;
            }
        }
    }
}