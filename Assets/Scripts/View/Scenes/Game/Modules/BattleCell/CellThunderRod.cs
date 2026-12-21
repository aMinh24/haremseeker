using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using NaughtyAttributes;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game
{
    public class CellThunderRod : MonoBehaviour
    {
        public GameObject thunderRodPrefab;
        public TextAnimatorMgr textAnim;
        public SkeletonDataAsset initLightSDA;
        private GameObject _spineObj;
        [HideInInspector] public bool IsEnemyProps = false;

        [FormerlySerializedAs("_hp")] [Header("Debug only")] [SerializeField]
        private TextMeshProUGUI _debugHp;

        private List<BattleUnit> _targets = new List<BattleUnit>();
        private TerrainShard _data;
        public string ObjectID = "THUNDER_ROD";

        public BattleCell currentCell { get; private set; }

        private int _hp;

        public int HP
        {
            get => _hp;
            private set
            {
                _hp = value;
                _debugHp.text = _hp.ToString();
            }
        }

        private void Awake()
        {
            _debugHp.gameObject.SetActive(false);
        }

        private async void Start()
        {
            _debugHp.gameObject.SetActive(await GameStorage.IsInDebugMode());
        }

        public IEnumerator InitThunderRod(BattleCell cell, BattleCard card)
        {
            IsEnemyProps = card.isEnemyCard;
            currentCell = cell;
            currentCell.ThunderRod = this;
            Transform transform1;
            (transform1 = transform).SetParent(currentCell.transform);
            transform1.localPosition = Vector3.zero;
            transform1.localScale = Vector3.one;
            _data = card.cardConfig.cardInfo.terrainShard;

            this.Validate();
            yield return ShowObject(true);
        }

        private void Validate()
        {
            Unlink();
            // Nếu một Unit đứng sát cạnh hai Cột, thì Unit đó chỉ được tính là gắn với Cột xuất hiện trước, chứ không gắn với Cột xuất hiện sau.
            // Trường hợp Cột xuất hiện sau nêu trên phát nổ, thì Unit nêu trên cũng không nhận sát thương (vì vốn Unit không được tính là gắn liền với Cột đó).
            _targets = currentCell.GetSurroundingUnits().FindAll(u => u.Links.All(cell => cell.ThunderRod == null));
            _targets.ForEach(item => { Link(item); });
            var oneBlock = currentCell.Element == ElementType.Wind
                ? _data.pB
                : _data.pA;
            HP = (_targets.Count * oneBlock) + oneBlock;
        }

        private void Unlink()
        {
            _targets.ForEach(item =>
            {
                if (item == null || item.IsDead) return;
                var removableIndex = item.Links.FindIndex(cell => cell.location == currentCell.location);
                if (removableIndex < 0) return;
                item.Links.RemoveAt(removableIndex);
            });
            _targets.Clear();
        }

        private void Link(BattleUnit unit)
        {
            if (unit.Links.Any(linkedCell => currentCell.location == linkedCell.location)) return;
            unit.Links.Add(currentCell);
            currentCell.game01?.ActionLogger.Info(
                $"[{currentCell.location.ToString()}][{ObjectID}][LINKED] ~ {unit.UnitConfig.unitInfo.id}");
        }

        private IEnumerator ShowObject(bool isShow)
        {
            if (!isShow)
            {
                if (currentCell != null)
                {
                    StartCoroutine(Common.initEffectSpine(initLightSDA, transform,
                        scale: new Vector3(0.24f, 0.24f, 0.24f), offsetY: 0.75f,
                        layerName: currentCell.LayerName,
                        sortingOrder: 101));
                }

                var currentOpacityValue = 1f;
                DOTween.To(() => currentOpacityValue, x => currentOpacityValue = x, 0f, 0.5f)
                    .OnUpdate(() => { Common.setObjOpacity(_spineObj, currentOpacityValue); })
                    .OnComplete(() => { Destroy(_spineObj); });

                yield break;
            }

            yield return Common.ShowParticleSystemObject(
                isShow,
                thunderRodPrefab,
                transform,
                currentCell.LayerName,
                customName: "thunderRod", onSpawned: objectGO => _spineObj = objectGO);
        }


        public IEnumerator DestroyThunderRod()
        {
            Unlink();
            yield return ShowObject(false);
            if (currentCell != null)
            {
                currentCell.ThunderRod = null;
                currentCell = null;
            }

            Destroy(this.gameObject);
        }

        //=========

        public RSCheckPillarDie IsDamageToDie(int dmg)
        {

            var damageHp = dmg;
            var remainDamage = 0;

            var isDie = damageHp >= HP;

            if (damageHp <= HP)
                return new RSCheckPillarDie() { isDie = isDie, damageHp = damageHp, remainDamage = remainDamage };
            remainDamage = damageHp - HP;
            damageHp = HP;

            return new RSCheckPillarDie() { isDie = isDie, damageHp = damageHp, remainDamage = remainDamage };
        }


        public IEnumerator DamageAnim(int damage, bool isDie)
        {
            StartCoroutine(ShowInfoText("-" + damage, isShaking: false, isNum: true));
            yield return currentCell.game01.Helper.Delay(0.75f);

            if (isDie) StartCoroutine(DestroyThunderRod());
        }

        public IEnumerator DamageBegin(int damage, BattleUnit targetUnit, BattleUnit attackUnit)
        {
            if (HP <= 0) yield break;
            print("Pillar damageBegin HP: " + HP + " damage: " + damage + " final: " + (HP - damage));

            var damageHP = Math.Abs(damage);

            if (damageHP > HP) damageHP = HP;

            HP -= Math.Abs(damage);

            StartCoroutine(ShowInfoText("-" + damageHP, isShaking: false, isNum: true, randomPosition: true));

            yield return currentCell.game01.Helper.Delay(0.25f);
        }

        [Button()]
        private void StartDamage()
        {
            var arrUnits = currentCell.GetSurroundingUnits();
            foreach (var item in arrUnits)
            {
                StartCoroutine(item.DamageBegin(0, null, DamageReason.ThunderRod, isTriggerAttack: true));
            }
        }


        public IEnumerator DamageEnd(BattleUnit targetUnit, BattleUnit attackUnit)
        {
            print("Pillar damageEnd HP: " + HP);

            if (HP > 0) yield break;
            StartCoroutine(ShowObject(false));
            if (HP < 0)
            {
                yield return currentCell.game01.Helper.Delay(0.1f);
                // Attack units around totem
                var remainDamage = Math.Abs(HP);
                foreach (var item in _targets)
                {
                    if (item == null) continue;
                    StartCoroutine(item.DamageBegin(
                        remainDamage,
                        null, DamageReason.ThunderRod, isTriggerAttack: true));
                    yield return currentCell.game01.Helper.Delay(0.2f);
                }

                foreach (var item in new List<BattleUnit>(_targets)) yield return item.DamageEnd();
            }

            StartCoroutine(DestroyThunderRod());
        }

        private IEnumerator ShowInfoText(string text, Color? color = null, bool randomPosition = false,
            float fontSize = 50, bool isShaking = true, bool isNum = false)
        {
            var offset = Vector3.zero;
            if (randomPosition)
            {
                offset = new Vector3(Common.random.Next(50) - Common.random.Next(50),
                    Common.random.Next(50) - Common.random.Next(50));
            }

            if (color.Equals(Color.green)) color = Common.hexColor("0AAB00");

            yield return textAnim.ShowText(text, fontSize, positionOffset: offset, isShaking: isShaking, isNum: isNum,
                color: color ?? Color.red);
        }

        public void MoveToCell(BattleCell cell)
        {
            cell.ThunderRod = this;
            currentCell = cell;
            Validate();
            transform.position = currentCell.transform.position;
        }
    }
}
