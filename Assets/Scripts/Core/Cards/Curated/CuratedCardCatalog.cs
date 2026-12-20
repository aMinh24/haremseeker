using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Static catalog of the 12 curated cross-paired Dual-Purpose Cards (CUR_01..CUR_12),
    /// organized into 3 tactical groups x 4 cards and combined with <see cref="CardCatalog.DefaultCards"/>
    /// to form the 24-card suggested library.
    /// </summary>
    public static class CuratedCardCatalog
    {
        // Group 1: Defense / Sustain (4 cards)
        public static readonly CuratedCardDefinition Cur01 = new CuratedCardDefinition(
            curatedId: "CUR_01",
            group: CuratedCardGroup.DefenseSustain,
            unitHalfId: "UH_01",
            terrainHalfId: "TH_12",
            nameEn: "Citadel Bastion",
            nameVi: "Pháo Đài Hộ Vệ",
            unitEffectEn: "Grant +10 Block to 1 Ally Hero.",
            unitEffectVi: "Cấp +10 Giáp cho 1 Tướng Đồng Minh.",
            terrainEffectEn: "Place a Watchtower on an empty tile for 2 turns (10 DMG to adjacent Enemies, or +6 carry-over Block to adjacent Allies).",
            terrainEffectVi: "Đặt Tháp Canh lên ô trống trong 2 lượt (10 sát thương lên Địch kề, hoặc +6 Giáp tích lũy cho Đồng Minh kề).");

        public static readonly CuratedCardDefinition Cur02 = new CuratedCardDefinition(
            curatedId: "CUR_02",
            group: CuratedCardGroup.DefenseSustain,
            unitHalfId: "UH_03",
            terrainHalfId: "TH_01",
            nameEn: "Earthen Renewal",
            nameVi: "Đất Mẹ Hồi Sinh",
            unitEffectEn: "Heal 15% MaxHP for 1 Ally Hero.",
            unitEffectVi: "Hồi 15% Máu Tối Đa cho 1 Tướng Đồng Minh.",
            terrainEffectEn: "Transform an empty tile into Earth terrain (Lv1).",
            terrainEffectVi: "Biến 1 ô trống thành địa hình Đất (Cấp 1).");

        public static readonly CuratedCardDefinition Cur03 = new CuratedCardDefinition(
            curatedId: "CUR_03",
            group: CuratedCardGroup.DefenseSustain,
            unitHalfId: "UH_07",
            terrainHalfId: "TH_03",
            nameEn: "Tidal Aegis",
            nameVi: "Thủy Thuẫn Phản Đòn",
            unitEffectEn: "Grant +14 Block and Reflect (30% for 1 turn) to 1 Ally Hero.",
            unitEffectVi: "Cấp +14 Giáp và Phản Đòn (30% trong 1 lượt) cho 1 Tướng Đồng Minh.",
            terrainEffectEn: "Transform an empty tile into Water terrain (Lv1).",
            terrainEffectVi: "Biến 1 ô trống thành địa hình Nước (Cấp 1).");

        public static readonly CuratedCardDefinition Cur04 = new CuratedCardDefinition(
            curatedId: "CUR_04",
            group: CuratedCardGroup.DefenseSustain,
            unitHalfId: "UH_09",
            terrainHalfId: "TH_08",
            nameEn: "Sanctuary Rescue",
            nameVi: "Giải Cứu Thánh Vực",
            unitEffectEn: "Cleanse all debuffs and grant Invincible for 1 turn to 1 Ally Hero.",
            unitEffectVi: "Thanh tẩy mọi hiệu ứng bất lợi và cấp Bất Tử trong 1 lượt cho 1 Tướng Đồng Minh.",
            terrainEffectEn: "Move an Ally Hero to an empty tile or swap positions with another Ally Hero.",
            terrainEffectVi: "Di chuyển Tướng Đồng Minh sang ô trống hoặc hoán đổi vị trí với Tướng Đồng Minh khác.");

        // Group 2: Control / Poison (4 cards)
        public static readonly CuratedCardDefinition Cur05 = new CuratedCardDefinition(
            curatedId: "CUR_05",
            group: CuratedCardGroup.ControlPoison,
            unitHalfId: "UH_08",
            terrainHalfId: "TH_05",
            nameEn: "Snaring Surge",
            nameVi: "Gió Trói Nâng Địa",
            unitEffectEn: "Deal 7 elemental damage and apply Slow (30%) and Weak (25%) for 2 turns to 1 Enemy.",
            unitEffectVi: "Gây 7 sát thương nguyên tố và áp Làm Chậm (30%) cùng Suy Yếu (25%) trong 2 lượt lên 1 Kẻ Địch.",
            terrainEffectEn: "Upgrade an elemental Lv1 terrain tile to Lv2.",
            terrainEffectVi: "Nâng cấp 1 ô địa hình nguyên tố từ Cấp 1 lên Cấp 2.");

        public static readonly CuratedCardDefinition Cur06 = new CuratedCardDefinition(
            curatedId: "CUR_06",
            group: CuratedCardGroup.ControlPoison,
            unitHalfId: "UH_12",
            terrainHalfId: "TH_06",
            nameEn: "Blight Detonation",
            nameVi: "Bẫy Độc Bùng Nổ",
            unitEffectEn: "Apply Poison (2) for 3 turns to the target Enemy and adjacent Enemies (AoE).",
            unitEffectVi: "Áp Độc (2) trong 3 lượt lên Kẻ Địch mục tiêu và các Kẻ Địch ở ô kề (diện rộng).",
            terrainEffectEn: "Place a Bomb Trap on an empty tile (16 AoE damage on detonate after 2 turns).",
            terrainEffectVi: "Đặt Bẫy Bom lên ô trống (gây 16 sát thương diện rộng khi nổ sau 2 lượt).");

        public static readonly CuratedCardDefinition Cur07 = new CuratedCardDefinition(
            curatedId: "CUR_07",
            group: CuratedCardGroup.ControlPoison,
            unitHalfId: "UH_12",
            terrainHalfId: "TH_07",
            nameEn: "Miasma Seal",
            nameVi: "Phong Ấn Chướng Khí",
            unitEffectEn: "Apply Poison (2) for 3 turns to the target Enemy and adjacent Enemies (AoE).",
            unitEffectVi: "Áp Độc (2) trong 3 lượt lên Kẻ Địch mục tiêu và các Kẻ Địch ở ô kề (diện rộng).",
            terrainEffectEn: "Lock an empty tile for 2 turns, blocking cards, movement, and Resonance chains.",
            terrainEffectVi: "Khóa 1 ô trống trong 2 lượt, chặn chọn thẻ, di chuyển và cắt chuỗi Cộng Hưởng.");

        public static readonly CuratedCardDefinition Cur08 = new CuratedCardDefinition(
            curatedId: "CUR_08",
            group: CuratedCardGroup.ControlPoison,
            unitHalfId: "UH_08",
            terrainHalfId: "TH_11",
            nameEn: "Tempest Raze",
            nameVi: "Cuồng Phong Oanh Tạc",
            unitEffectEn: "Deal 7 elemental damage and apply Slow (30%) and Weak (25%) for 2 turns to 1 Enemy.",
            unitEffectVi: "Gây 7 sát thương nguyên tố và áp Làm Chậm (30%) cùng Suy Yếu (25%) trong 2 lượt lên 1 Kẻ Địch.",
            terrainEffectEn: "Deal 20 AoE damage on the target tile and adjacent tiles, then flatten the tile to None.",
            terrainEffectVi: "Gây 20 sát thương diện rộng tại ô mục tiêu và các ô kề, rồi san phẳng ô về Thường.");

        // Group 3: Terrain / Resonance (4 cards)
        public static readonly CuratedCardDefinition Cur09 = new CuratedCardDefinition(
            curatedId: "CUR_09",
            group: CuratedCardGroup.TerrainResonance,
            unitHalfId: "UH_05",
            terrainHalfId: "TH_08",
            nameEn: "Astral Shift",
            nameVi: "Tinh Tú Hoán Vị",
            unitEffectEn: "Immediately trigger 1 Ally Hero's Star Skill.",
            unitEffectVi: "Kích hoạt ngay Kỹ Năng Sao của 1 Tướng Đồng Minh.",
            terrainEffectEn: "Move an Ally Hero to an empty tile or swap positions with another Ally Hero.",
            terrainEffectVi: "Di chuyển Tướng Đồng Minh sang ô trống hoặc hoán đổi vị trí với Tướng Đồng Minh khác.");

        public static readonly CuratedCardDefinition Cur10 = new CuratedCardDefinition(
            curatedId: "CUR_10",
            group: CuratedCardGroup.TerrainResonance,
            unitHalfId: "UH_04",
            terrainHalfId: "TH_02",
            nameEn: "Blazing Tempo",
            nameVi: "Nhịp Hỏa Tốc",
            unitEffectEn: "Apply Critical (+25%) and Haste (+30% SPD) for 1 turn to 1 Ally Hero.",
            unitEffectVi: "Áp Chí Mạng (+25%) và Tăng Tốc (+30% Tốc Độ) trong 1 lượt cho 1 Tướng Đồng Minh.",
            terrainEffectEn: "Transform an empty tile into Fire terrain (Lv1).",
            terrainEffectVi: "Biến 1 ô trống thành địa hình Lửa (Cấp 1).");

        public static readonly CuratedCardDefinition Cur11 = new CuratedCardDefinition(
            curatedId: "CUR_11",
            group: CuratedCardGroup.TerrainResonance,
            unitHalfId: "UH_06",
            terrainHalfId: "TH_09",
            nameEn: "Harmonic Conduit",
            nameVi: "Cộng Hưởng Dẫn Lực",
            unitEffectEn: "Deal 12 elemental damage (+5 per adjacent tile matching source Ally's element) to 1 Enemy.",
            unitEffectVi: "Gây 12 sát thương nguyên tố (+5 mỗi ô kề cùng nguyên tố với Tướng thi triển) lên 1 Kẻ Địch.",
            terrainEffectEn: "Align the target tile to an adjacent Hero's element (Lv1), or flatten to None if no Hero is adjacent.",
            terrainEffectVi: "Chuyển đổi ô mục tiêu sang nguyên tố của Tướng kề (Cấp 1), hoặc về Thường nếu không có Tướng kề.");

        public static readonly CuratedCardDefinition Cur12 = new CuratedCardDefinition(
            curatedId: "CUR_12",
            group: CuratedCardGroup.TerrainResonance,
            unitHalfId: "UH_11",
            terrainHalfId: "TH_10",
            nameEn: "Elemental Zenith",
            nameVi: "Đỉnh Cao Nguyên Tố",
            unitEffectEn: "Immediately trigger 1 Ally Hero's Sun Skill (Ultimate).",
            unitEffectVi: "Kích hoạt ngay Tuyệt Kỹ Mặt Trời của 1 Tướng Đồng Minh.",
            terrainEffectEn: "Summon an Elemental Spirit matching a non-plain empty tile for 2 turns.",
            terrainEffectVi: "Triệu hồi Tinh Linh nguyên tố tương ứng trên 1 ô trống không phải Thường trong 2 lượt.");

        private static readonly CuratedCardDefinition[] _all =
        {
            Cur01, Cur02, Cur03, Cur04,
            Cur05, Cur06, Cur07, Cur08,
            Cur09, Cur10, Cur11, Cur12
        };

        private static readonly CuratedCardDefinition[] _defenseSustain = { Cur01, Cur02, Cur03, Cur04 };
        private static readonly CuratedCardDefinition[] _controlPoison = { Cur05, Cur06, Cur07, Cur08 };
        private static readonly CuratedCardDefinition[] _terrainResonance = { Cur09, Cur10, Cur11, Cur12 };

        private static readonly DualPurposeCardDefinition[] _curatedCards = BuildCuratedCards();
        private static readonly DualPurposeCardDefinition[] _suggested24Cards = BuildSuggested24Cards();
        private static readonly Dictionary<string, CuratedCardDefinition> _byCuratedId = BuildMap(c => c.CuratedId);
        private static readonly Dictionary<string, CuratedCardDefinition> _byPairKey = BuildMap(c => c.PairKey);
        private static readonly Dictionary<string, CuratedCardDefinition> _byCardId = BuildMap(c => c.CardId);

        public static IReadOnlyList<CuratedCardDefinition> All => _all;
        public static IReadOnlyList<DualPurposeCardDefinition> CuratedCards => _curatedCards;
        public static IReadOnlyList<DualPurposeCardDefinition> Suggested24Cards => _suggested24Cards;
        public static IReadOnlyList<CuratedCardDefinition> DefenseSustainCards => _defenseSustain;
        public static IReadOnlyList<CuratedCardDefinition> ControlPoisonCards => _controlPoison;
        public static IReadOnlyList<CuratedCardDefinition> TerrainResonanceCards => _terrainResonance;

        public static IReadOnlyList<CuratedCardDefinition> GetByGroup(CuratedCardGroup group)
        {
            switch (group)
            {
                case CuratedCardGroup.DefenseSustain:
                    return _defenseSustain;
                case CuratedCardGroup.ControlPoison:
                    return _controlPoison;
                case CuratedCardGroup.TerrainResonance:
                    return _terrainResonance;
                default:
                    throw new ArgumentOutOfRangeException(nameof(group), group, "Unknown CuratedCardGroup.");
            }
        }

        public static string GetGroupNameEn(CuratedCardGroup group)
        {
            switch (group)
            {
                case CuratedCardGroup.DefenseSustain:
                    return "Defense / Sustain";
                case CuratedCardGroup.ControlPoison:
                    return "Control / Poison";
                case CuratedCardGroup.TerrainResonance:
                    return "Terrain / Resonance";
                default:
                    throw new ArgumentOutOfRangeException(nameof(group), group, "Unknown CuratedCardGroup.");
            }
        }

        public static string GetGroupNameVi(CuratedCardGroup group)
        {
            switch (group)
            {
                case CuratedCardGroup.DefenseSustain:
                    return "Phòng thủ / Hồi phục";
                case CuratedCardGroup.ControlPoison:
                    return "Khống chế / Độc";
                case CuratedCardGroup.TerrainResonance:
                    return "Địa hình / Cộng hưởng";
                default:
                    throw new ArgumentOutOfRangeException(nameof(group), group, "Unknown CuratedCardGroup.");
            }
        }

        public static bool TryGetByCuratedId(string curatedId, out CuratedCardDefinition curatedCard)
        {
            if (string.IsNullOrEmpty(curatedId))
            {
                curatedCard = null;
                return false;
            }
            return _byCuratedId.TryGetValue(curatedId, out curatedCard);
        }

        public static bool TryGetByPairKey(string pairKey, out CuratedCardDefinition curatedCard)
        {
            if (string.IsNullOrEmpty(pairKey))
            {
                curatedCard = null;
                return false;
            }
            return _byPairKey.TryGetValue(pairKey, out curatedCard);
        }

        public static bool TryGetByCardId(string cardId, out CuratedCardDefinition curatedCard)
        {
            if (string.IsNullOrEmpty(cardId))
            {
                curatedCard = null;
                return false;
            }
            return _byCardId.TryGetValue(cardId, out curatedCard);
        }

        private static DualPurposeCardDefinition[] BuildCuratedCards()
        {
            var cards = new DualPurposeCardDefinition[_all.Length];
            for (int i = 0; i < _all.Length; i++)
            {
                cards[i] = _all[i].Card;
            }
            return cards;
        }

        private static DualPurposeCardDefinition[] BuildSuggested24Cards()
        {
            IReadOnlyList<DualPurposeCardDefinition> defaults = CardCatalog.DefaultCards;
            var combined = new DualPurposeCardDefinition[defaults.Count + _all.Length];
            for (int i = 0; i < defaults.Count; i++)
            {
                combined[i] = defaults[i];
            }
            for (int i = 0; i < _all.Length; i++)
            {
                combined[defaults.Count + i] = _all[i].Card;
            }
            return combined;
        }

        private static Dictionary<string, CuratedCardDefinition> BuildMap(Func<CuratedCardDefinition, string> keySelector)
        {
            var dict = new Dictionary<string, CuratedCardDefinition>(_all.Length, StringComparer.Ordinal);
            for (int i = 0; i < _all.Length; i++)
            {
                dict.Add(keySelector(_all[i]), _all[i]);
            }
            return dict;
        }
    }
}
