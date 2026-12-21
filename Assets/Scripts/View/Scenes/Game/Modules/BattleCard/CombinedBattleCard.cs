using UnityEngine;



namespace Game
{
    public class CombinedBattleCard : MonoBehaviour
    {
        [Header("Materials")] public Material grayScaleMaterial;
        public Material defaultMaterial;

        [Header("Colors")] public Color disabledFrameColor;
        public Color disabledShardColor;

        [Header("Sprite renderers")] public SpriteRenderer leftFrame;
        public SpriteRenderer rightFrame;
        public SpriteRenderer leftShard;
        public SpriteRenderer rightShard;

        public void RenderShard(CardShard shardIndex, Sprite sprite)
        {
            switch (shardIndex)
            {
                case CardShard.Unit:
                    leftShard.sprite = sprite;
                    break;
                case CardShard.Terrain:
                    rightShard.sprite = sprite;
                    break;
            }

        }

        public void ToggleShard(CardShard shardIndex)
        {
            SetCardActive(CardShard.Unit, shardIndex == CardShard.Unit);
            SetCardActive(CardShard.Terrain, shardIndex == CardShard.Terrain);
        }

        public void SetCardActive(CardShard shardIndex, bool isActive)
        {
            var sideFrame = shardIndex == CardShard.Unit ? leftFrame : rightFrame;
            var sideShard = shardIndex == CardShard.Unit ? leftShard : rightShard;

            if (!isActive)
            {
                sideFrame.color = disabledFrameColor;
                sideShard.color = disabledShardColor;
                sideFrame.material = grayScaleMaterial;
                sideShard.material = grayScaleMaterial;
            }
            else
            {
                sideFrame.color = new Color(1f, 1f, 1f, 1f);
                sideShard.color = new Color(1f, 1f, 1f, 1f);
                sideFrame.material = defaultMaterial;
                sideShard.material = defaultMaterial;
            }
        }
    }
}