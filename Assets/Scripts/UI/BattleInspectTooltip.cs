using System;
using System.Collections.Generic;
using System.Text;
using Game.Core;
using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// Raw Clean UI Battle Inspect Tooltip for Unit (Ally/Enemy/SubUnit), Hex Tile (Lv1-2/Lock/Trap/Spirit/Watchtower),
    /// Status effects (all 14 Core statuses), and ENV_TOWER.
    /// </summary>
    public class BattleInspectTooltip : MonoBehaviour
    {
        [SerializeField] private GameObject rootObj;
        [SerializeField] private RectTransform boxRect;
        [SerializeField] private TMPro.TextMeshProUGUI titleText;
        [SerializeField] private TMPro.TextMeshProUGUI subtitleText;
        [SerializeField] private TMPro.TextMeshProUGUI bodyText;
        [SerializeField] private UnityEngine.UI.Button scrimButton;
        [SerializeField] private UnityEngine.UI.Button closeButton;

        public bool IsOpen => rootObj != null && rootObj.activeSelf;

        public void WireRefs(
            GameObject root,
            RectTransform box,
            TMPro.TextMeshProUGUI title,
            TMPro.TextMeshProUGUI subtitle,
            TMPro.TextMeshProUGUI body,
            UnityEngine.UI.Button scrimBtn,
            UnityEngine.UI.Button closeBtn)
        {
            rootObj = root;
            boxRect = box;
            titleText = title;
            subtitleText = subtitle;
            bodyText = body;
            scrimButton = scrimBtn;
            closeButton = closeBtn;
        }

        public void Initialize()
        {
            BindClose(scrimButton);
            BindClose(closeButton);
            Hide();
        }

        private void BindClose(UnityEngine.UI.Button btn)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(Hide);
        }

        public void Hide()
        {
            if (rootObj != null) rootObj.SetActive(false);
        }

        public void ShowUnit(
            BattleUnitSnapshot unit,
            BattleCellSnapshot cell,
            EnemyIntentSnapshot enemyIntent,
            HeroDefinition heroDef)
        {
            if (unit == null) return;
            string sideLabel = unit.Side == BattleSide.Ally ? (unit.IsSubUnit ? "SUBUNIT" : "ALLY") : "ENEMY";
            string title = $"{unit.Name.ToUpperInvariant()}  •  {sideLabel} ({unit.Element.ToString().ToUpperInvariant()})";
            string subtitle = $"HP {unit.LiveHp}/{unit.MaxHp}  •  BLK {unit.Block}  •  ATK {unit.EffectiveAtk}  •  SPD {unit.EffectiveSpd}";

            var sb = new StringBuilder();
            if (enemyIntent != null)
            {
                sb.AppendLine($"<b>INTENT:</b> {FormatIntentFull(enemyIntent)}");
            }

            if (heroDef != null)
            {
                if (heroDef.PassiveSkill != null)
                    sb.AppendLine($"<b>PASSIVE ({heroDef.PassiveSkill.Name}):</b> {heroDef.PassiveSkill.Description}");
                if (heroDef.StarSkill != null)
                    sb.AppendLine($"<b>STAR SKILL ({heroDef.StarSkill.Name}):</b> {heroDef.StarSkill.Description}");
                if (heroDef.SunSkill != null)
                    sb.AppendLine($"<b>ULTIMATE ({heroDef.SunSkill.Name}):</b> {heroDef.SunSkill.Description}");
            }

            sb.AppendLine();
            sb.Append("<b>STATUSES:</b> ");
            if (unit.Statuses == null || unit.Statuses.Count == 0)
            {
                sb.AppendLine("None");
            }
            else
            {
                sb.AppendLine();
                for (int i = 0; i < unit.Statuses.Count; i++)
                {
                    StatusSnapshot st = unit.Statuses[i];
                    sb.AppendLine($"• {DescribeStatus(st.Type, st.RemainingTurns, st.Value)}");
                }
            }

            if (cell != null)
            {
                sb.AppendLine();
                sb.AppendLine($"<b>HEX ({cell.Coord.X},{cell.Coord.Y}):</b> {FormatCellSummary(cell)}");
            }

            ShowRaw(title, subtitle, sb.ToString().TrimEnd());
        }

        public void ShowDeployHero(HeroDefinition heroDef, HexCoord coord)
        {
            if (heroDef == null) return;
            string title = $"{heroDef.Name.ToUpperInvariant()}  •  {heroDef.Role.ToUpperInvariant()} ({heroDef.Element.ToString().ToUpperInvariant()})";
            string subtitle = $"HP {heroDef.MaxHp}  •  BLK {heroDef.StartingBlock}  •  ATK {heroDef.Atk}  •  SPD {heroDef.Spd}  •  HEX ({coord.X},{coord.Y})";

            var sb = new StringBuilder();
            if (heroDef.PassiveSkill != null)
                sb.AppendLine($"<b>PASSIVE ({heroDef.PassiveSkill.Name}):</b> {heroDef.PassiveSkill.Description}");
            if (heroDef.StarSkill != null)
                sb.AppendLine($"<b>STAR SKILL ({heroDef.StarSkill.Name}):</b> {heroDef.StarSkill.Description}");
            if (heroDef.SunSkill != null)
                sb.AppendLine($"<b>ULTIMATE ({heroDef.SunSkill.Name}):</b> {heroDef.SunSkill.Description}");

            ShowRaw(title, subtitle, sb.ToString().TrimEnd());
        }

        public void ShowHex(BattleCellSnapshot cell, BattleUnitSnapshot occupant)
        {
            if (cell == null) return;
            string side = cell.Coord.IsAllySide ? "ALLY SIDE" : "ENEMY SIDE";
            string elemStr = cell.Element == ElementType.None
                ? "PLAIN"
                : $"{cell.Element.ToString().ToUpperInvariant()} LV{cell.Level}";
            string title = $"HEX ({cell.Coord.X}, {cell.Coord.Y})  •  {elemStr}";
            string subtitle = $"{side}  •  RESONANCE CHAIN: {cell.ResonanceChainLength}";

            var sb = new StringBuilder();
            sb.AppendLine($"<b>TERRAIN BONUS:</b> {DescribeTerrainBonus(cell.Element, cell.Level, cell.ResonanceChainLength)}");

            if (cell.IsLocked)
                sb.AppendLine("• <b>SEALED / LOCKED:</b> Blocks cards, displacement, and unit actions onto this tile.");
            if (cell.PreventCardTurns > 0)
                sb.AppendLine($"• <b>NO-CARD ({cell.PreventCardTurns}t):</b> Prevents playing cards on this tile.");
            if (cell.HasTrap)
                sb.AppendLine("• <b>BOMB TRAP:</b> Detonates when stepped on or on expiry, dealing 16 AoE DMG to adjacent units.");
            if (cell.HasSpirit)
                sb.AppendLine($"• <b>ELEMENTAL SPIRIT ({cell.Element}):</b> Grants turn-end elemental blessing to adjacent units.");
            if (cell.HasStructure)
                sb.AppendLine("• <b>WATCHTOWER:</b> Fires at nearby enemies and shields adjacent allies each turn end.");

            if (occupant != null && occupant.IsAlive)
            {
                sb.AppendLine();
                sb.AppendLine($"<b>OCCUPANT:</b> {occupant.Name} ({occupant.LiveHp}/{occupant.MaxHp} HP, {occupant.Block} BLK)");
                if (occupant.Statuses != null && occupant.Statuses.Count > 0)
                {
                    for (int i = 0; i < occupant.Statuses.Count; i++)
                        sb.AppendLine($"• {DescribeStatus(occupant.Statuses[i].Type, occupant.Statuses[i].RemainingTurns, occupant.Statuses[i].Value)}");
                }
            }

            ShowRaw(title, subtitle, sb.ToString().TrimEnd());
        }

        public void ShowTower(int turnsUntilTick)
        {
            string title = "ENV_TOWER  •  RESONANCE SPIRE";
            string subtitle = turnsUntilTick <= 1
                ? "TRIGGERS AT END OF THIS TURN (EVERY 2 TURNS)"
                : $"NEXT PULSE IN {turnsUntilTick} TURNS";
            string body =
                "• Targets <b>2 random hexes/units</b> on the 20-hex arena every 2 turns.\n" +
                "• <b>If occupied by a Unit:</b> randomly deals 10% MaxHP DMG, heals 20% MaxHP, or cleanses all debuffs.\n" +
                "• <b>If empty:</b> transforms the tile into a random Lv1 Elemental Terrain (Earth / Fire / Water / Wind).";
            ShowRaw(title, subtitle, body);
        }

        private void ShowRaw(string title, string subtitle, string body)
        {
            if (titleText != null) titleText.text = title;
            if (subtitleText != null) subtitleText.text = subtitle;
            if (bodyText != null) bodyText.text = body;
            if (rootObj != null) rootObj.SetActive(true);
        }

        public static string FormatShortStatusCode(BattleStatusType type)
        {
            switch (type)
            {
                case BattleStatusType.Cover:      return "COVER";
                case BattleStatusType.Taunt:      return "TAUNT";
                case BattleStatusType.Haste:      return "HASTE";
                case BattleStatusType.Warcry:     return "WARCRY";
                case BattleStatusType.Critical:   return "CRIT";
                case BattleStatusType.Regen:      return "REGEN";
                case BattleStatusType.Reflect:    return "REFL";
                case BattleStatusType.Invincible: return "INVINC";
                case BattleStatusType.Slow:       return "SLOW";
                case BattleStatusType.Weak:       return "WEAK";
                case BattleStatusType.Poison:     return "POISON";
                case BattleStatusType.Daze:       return "DAZE";
                default:                          return type.ToString().ToUpperInvariant();
            }
        }

        public static string DescribeStatus(BattleStatusType type, int turns, int value)
        {
            string t = turns > 0 ? $" ({turns}t)" : "";
            switch (type)
            {
                case BattleStatusType.Block:      return $"<b>BLOCK{t}:</b> Absorbs {value} incoming damage.";
                case BattleStatusType.Cover:      return $"<b>COVER{t}:</b> Intercepts single-target hits aimed at allies.";
                case BattleStatusType.Taunt:      return $"<b>TAUNT{t}:</b> Forces single-target enemies to attack this unit.";
                case BattleStatusType.Haste:      return $"<b>HASTE{t}:</b> +{value}% SPD for faster turn order & SPD scaling.";
                case BattleStatusType.Warcry:     return $"<b>WARCRY{t}:</b> +{value} ATK bonus on attacks.";
                case BattleStatusType.Critical:   return $"<b>CRITICAL{t}:</b> Next hit deals 1.5x critical damage.";
                case BattleStatusType.Regen:      return $"<b>REGEN{t}:</b> Restores +{value} HP at end of turn.";
                case BattleStatusType.Reflect:    return $"<b>REFLECT{t}:</b> Reflects {value}% incoming attack damage.";
                case BattleStatusType.Invincible: return $"<b>INVINCIBLE{t}:</b> Blocks all incoming damage.";
                case BattleStatusType.Slow:       return $"<b>SLOW{t}:</b> -{value}% SPD.";
                case BattleStatusType.Weak:       return $"<b>WEAK{t}:</b> -{value}% outgoing attack damage.";
                case BattleStatusType.Poison:     return $"<b>POISON{t}:</b> Deals {value} damage per turn.";
                case BattleStatusType.Daze:       return $"<b>DAZE{t}:</b> Stunned — skips next turn action.";
                default:                          return $"<b>{type}{t}:</b> Value {value}";
            }
        }

        private static string FormatIntentFull(EnemyIntentSnapshot intent)
        {
            if (intent.IsStunned) return "STUNNED (Daze) — Skips action this turn.";
            var parts = new List<string>();
            if (intent.Damage > 0) parts.Add(intent.IsAoe ? $"AoE {intent.Damage} DMG" : $"Attack {intent.Damage} DMG");
            if (intent.Block > 0) parts.Add($"+{intent.Block} Block");
            if (intent.StatusToApply.HasValue)
                parts.Add($"Apply {FormatShortStatusCode(intent.StatusToApply.Value)} ({intent.StatusDuration}t)");
            return parts.Count > 0 ? string.Join(" + ", parts) : intent.Kind.ToString();
        }

        private static string FormatCellSummary(BattleCellSnapshot cell)
        {
            string baseText = cell.Element == ElementType.None
                ? "Plain tile (no bonus)"
                : $"{cell.Element} Lv{cell.Level} (Chain {cell.ResonanceChainLength})";
            var flags = new List<string>();
            if (cell.IsLocked) flags.Add("LOCKED");
            if (cell.HasTrap) flags.Add("BOMB TRAP");
            if (cell.HasSpirit) flags.Add("SPIRIT");
            if (cell.HasStructure) flags.Add("WATCHTOWER");
            return flags.Count > 0 ? $"{baseText} [{string.Join(", ", flags)}]" : baseText;
        }

        private static string DescribeTerrainBonus(ElementType element, int level, int chain)
        {
            string standBonus;
            switch (element)
            {
                case ElementType.Earth: standBonus = level >= 2 ? "+8 Block/turn (Lv2)" : "+4 Block/turn (Lv1)"; break;
                case ElementType.Fire:  standBonus = level >= 2 ? "+35% ATK (Lv2)" : "+20% ATK (Lv1)"; break;
                case ElementType.Water: standBonus = level >= 2 ? "+15% MaxHP (Lv2)" : "+8% MaxHP (Lv1)"; break;
                case ElementType.Wind:  standBonus = level >= 2 ? "+35% SPD (Lv2)" : "+20% SPD (Lv1)"; break;
                default:                standBonus = "No elemental bonus (Plain tile)."; break;
            }
            if (element != ElementType.None && chain >= 2)
                standBonus += $"  •  Chain x{chain} (+{(chain - 1) * 10}% bonus)";
            return standBonus;
        }
    }
}
