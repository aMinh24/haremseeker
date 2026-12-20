using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using Game.Core.Run;

namespace Game.Core.Replay
{
    /// <summary>
    /// Zero-dependency Pure C# JSON serializer and safe parser for <see cref="BattleReplayLog"/>.
    /// Designed to never throw unhandled exceptions on truncated, malformed, or corrupted JSON payloads.
    /// </summary>
    public static class ReplayJsonSerializer
    {
        public static string Serialize(BattleReplayLog log)
        {
            if (log == null) throw new ArgumentNullException(nameof(log));

            var sb = new StringBuilder(4096);
            var w = new JsonWriter(sb);
            w.BeginObject();
            w.PropString("schemaVersion", log.SchemaVersion);
            w.PropString("matchId", log.MatchId);
            w.PropString("createdAtUtcTicks", log.CreatedAtUtcTicks.ToString(CultureInfo.InvariantCulture));
            w.PropString("initialStateHash", log.InitialStateHash.ToString(CultureInfo.InvariantCulture));
            w.PropString("finalOutcome", log.FinalOutcome.ToString());
            w.PropInt("finalTurn", log.FinalTurn);
            w.PropString("finalStateHash", log.FinalStateHash.ToString(CultureInfo.InvariantCulture));

            w.PropName("initialConfig");
            if (log.InitialConfig == null)
            {
                w.Null();
            }
            else
            {
                WriteInitialConfig(w, log.InitialConfig);
            }

            w.PropName("actions");
            w.BeginArray();
            if (log.Actions != null)
            {
                for (int i = 0; i < log.Actions.Count; i++)
                {
                    ReplayActionRecord a = log.Actions[i];
                    if (a == null)
                    {
                        w.Null();
                        continue;
                    }

                    w.BeginObject();
                    w.PropInt("sequenceIndex", a.SequenceIndex);
                    w.PropInt("turn", a.Turn);
                    w.PropString("commandType", a.CommandType.ToString());
                    w.PropString("cardInstanceId", a.CardInstanceId);
                    w.PropString("cardId", a.CardId);
                    w.PropString("playedHalf", a.PlayedHalf.HasValue ? a.PlayedHalf.Value.ToString() : null);
                    w.PropInt("targetX", a.TargetCoord.X);
                    w.PropInt("targetY", a.TargetCoord.Y);
                    w.PropString("sourceUnitId", a.SourceUnitId);
                    w.PropString("expectedPostCommandHash", a.ExpectedPostCommandHash.ToString(CultureInfo.InvariantCulture));
                    w.PropString("postCommandOutcome", a.PostCommandOutcome.ToString());
                    w.EndObject();
                }
            }
            w.EndArray();

            w.PropName("turnCheckpoints");
            w.BeginArray();
            if (log.TurnCheckpoints != null)
            {
                for (int i = 0; i < log.TurnCheckpoints.Count; i++)
                {
                    ReplayTurnCheckpoint cp = log.TurnCheckpoints[i];
                    if (cp == null)
                    {
                        w.Null();
                        continue;
                    }

                    w.BeginObject();
                    w.PropInt("turn", cp.Turn);
                    w.PropString("outcomeAfterTurn", cp.OutcomeAfterTurn.ToString());
                    w.PropString("postTurnHash", cp.PostTurnHash.ToString(CultureInfo.InvariantCulture));
                    w.PropInt("commandEndIndex", cp.CommandEndIndex);
                    w.EndObject();
                }
            }
            w.EndArray();

            w.PropName("finalUnitStates");
            w.BeginArray();
            if (log.FinalUnitStates != null)
            {
                for (int i = 0; i < log.FinalUnitStates.Count; i++)
                {
                    ReplayUnitEndState u = log.FinalUnitStates[i];
                    if (u == null)
                    {
                        w.Null();
                        continue;
                    }

                    w.BeginObject();
                    w.PropString("unitId", u.UnitId);
                    w.PropString("side", u.Side.ToString());
                    w.PropInt("liveHp", u.LiveHp);
                    w.PropInt("maxHp", u.MaxHp);
                    w.PropInt("block", u.Block);
                    w.PropBool("isAlive", u.IsAlive);
                    w.PropInt("coordX", u.Coord.X);
                    w.PropInt("coordY", u.Coord.Y);
                    w.EndObject();
                }
            }
            w.EndArray();

            w.EndObject();
            return sb.ToString();
        }

        public static bool TryDeserialize(
            string json,
            out BattleReplayLog log,
            out ReplayFailureReason failureReason,
            out string errorMessage)
        {
            log = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                failureReason = ReplayFailureReason.EmptyOrMalformedJson;
                errorMessage = "Replay JSON payload is null or empty.";
                return false;
            }

            try
            {
                var parser = new JsonParser(json);
                if (!parser.TryParseRootObject(out Dictionary<string, object> root, out string parseError))
                {
                    failureReason = ReplayFailureReason.EmptyOrMalformedJson;
                    errorMessage = parseError;
                    return false;
                }

                if (!TryGetString(root, "schemaVersion", out string schemaVersion) ||
                    !TryGetString(root, "matchId", out string matchId))
                {
                    failureReason = ReplayFailureReason.CorruptedLog;
                    errorMessage = "Replay JSON is missing required header fields (schemaVersion / matchId).";
                    return false;
                }

                TryGetInt64(root, "createdAtUtcTicks", out long createdAt);
                if (!TryGetUInt64(root, "initialStateHash", out ulong initialStateHash) ||
                    !TryGetEnum(root, "finalOutcome", out BattleOutcome finalOutcome) ||
                    !TryGetInt32(root, "finalTurn", out int finalTurn) ||
                    !TryGetUInt64(root, "finalStateHash", out ulong finalStateHash))
                {
                    failureReason = ReplayFailureReason.CorruptedLog;
                    errorMessage = "Replay JSON contains invalid or missing outcome/hash metadata.";
                    return false;
                }

                if (!TryGetObject(root, "initialConfig", out Dictionary<string, object> cfgObj))
                {
                    failureReason = ReplayFailureReason.InvalidInitialConfig;
                    errorMessage = "Replay JSON is missing 'initialConfig' object.";
                    return false;
                }

                if (!TryReadInitialConfig(cfgObj, out ReplayInitialConfig initialConfig, out string cfgErr))
                {
                    failureReason = ReplayFailureReason.InvalidInitialConfig;
                    errorMessage = cfgErr;
                    return false;
                }

                if (!TryGetArray(root, "actions", out List<object> actionObjs))
                {
                    failureReason = ReplayFailureReason.CorruptedLog;
                    errorMessage = "Replay JSON is missing 'actions' array.";
                    return false;
                }

                var actions = new List<ReplayActionRecord>(actionObjs.Count);
                for (int i = 0; i < actionObjs.Count; i++)
                {
                    if (!(actionObjs[i] is Dictionary<string, object> aObj))
                    {
                        failureReason = ReplayFailureReason.InvalidCommand;
                        errorMessage = $"Action entry at index {i} is null or not an object.";
                        return false;
                    }

                    if (!TryGetInt32(aObj, "sequenceIndex", out int seqIdx) ||
                        !TryGetInt32(aObj, "turn", out int turn) ||
                        !TryGetEnum(aObj, "commandType", out ReplayCommandType cmdType) ||
                        !TryGetInt32(aObj, "targetX", out int targetX) ||
                        !TryGetInt32(aObj, "targetY", out int targetY) ||
                        !TryGetUInt64(aObj, "expectedPostCommandHash", out ulong expHash) ||
                        !TryGetEnum(aObj, "postCommandOutcome", out BattleOutcome postOutcome))
                    {
                        failureReason = ReplayFailureReason.InvalidCommand;
                        errorMessage = $"Action entry at index {i} contains corrupted or missing fields.";
                        return false;
                    }

                    TryGetString(aObj, "cardInstanceId", out string cardInstanceId);
                    TryGetString(aObj, "cardId", out string cardId);
                    TryGetString(aObj, "sourceUnitId", out string sourceUnitId);

                    CardHalfType? playedHalf = null;
                    if (aObj.TryGetValue("playedHalf", out object halfRaw) && halfRaw != null)
                    {
                        if (!(halfRaw is string halfStr) || !Enum.TryParse(halfStr, false, out CardHalfType parsedHalf) || !Enum.IsDefined(typeof(CardHalfType), parsedHalf))
                        {
                            failureReason = ReplayFailureReason.InvalidCommand;
                            errorMessage = $"Action entry at index {i} has invalid playedHalf.";
                            return false;
                        }
                        playedHalf = parsedHalf;
                    }

                    actions.Add(new ReplayActionRecord(
                        seqIdx,
                        turn,
                        cmdType,
                        cardInstanceId,
                        cardId,
                        playedHalf,
                        new HexCoord(targetX, targetY),
                        sourceUnitId,
                        expHash,
                        postOutcome));
                }

                var checkpoints = new List<ReplayTurnCheckpoint>();
                if (TryGetArray(root, "turnCheckpoints", out List<object> cpObjs))
                {
                    for (int i = 0; i < cpObjs.Count; i++)
                    {
                        if (!(cpObjs[i] is Dictionary<string, object> cpObj) ||
                            !TryGetInt32(cpObj, "turn", out int cpTurn) ||
                            !TryGetEnum(cpObj, "outcomeAfterTurn", out BattleOutcome cpOutcome) ||
                            !TryGetUInt64(cpObj, "postTurnHash", out ulong cpHash) ||
                            !TryGetInt32(cpObj, "commandEndIndex", out int cmdEnd))
                        {
                            failureReason = ReplayFailureReason.CorruptedLog;
                            errorMessage = $"Turn checkpoint at index {i} is corrupted.";
                            return false;
                        }
                        checkpoints.Add(new ReplayTurnCheckpoint(cpTurn, cpOutcome, cpHash, cmdEnd));
                    }
                }

                var unitStates = new List<ReplayUnitEndState>();
                if (TryGetArray(root, "finalUnitStates", out List<object> unitObjs))
                {
                    for (int i = 0; i < unitObjs.Count; i++)
                    {
                        if (!(unitObjs[i] is Dictionary<string, object> uObj) ||
                            !TryGetString(uObj, "unitId", out string uId) ||
                            !TryGetEnum(uObj, "side", out BattleSide side) ||
                            !TryGetInt32(uObj, "liveHp", out int liveHp) ||
                            !TryGetInt32(uObj, "maxHp", out int maxHp) ||
                            !TryGetInt32(uObj, "block", out int block) ||
                            !TryGetBool(uObj, "isAlive", out bool isAlive) ||
                            !TryGetInt32(uObj, "coordX", out int cx) ||
                            !TryGetInt32(uObj, "coordY", out int cy))
                        {
                            failureReason = ReplayFailureReason.CorruptedLog;
                            errorMessage = $"Final unit state at index {i} is corrupted.";
                            return false;
                        }
                        unitStates.Add(new ReplayUnitEndState(uId, side, liveHp, maxHp, block, isAlive, new HexCoord(cx, cy)));
                    }
                }

                log = new BattleReplayLog(
                    matchId,
                    initialConfig,
                    initialStateHash,
                    actions.ToArray(),
                    checkpoints.ToArray(),
                    finalOutcome,
                    finalTurn,
                    finalStateHash,
                    unitStates.ToArray(),
                    null,
                    schemaVersion,
                    createdAt);

                failureReason = ReplayFailureReason.None;
                errorMessage = string.Empty;
                return true;
            }
            catch (Exception ex)
            {
                failureReason = ReplayFailureReason.CorruptedLog;
                errorMessage = $"Unexpected replay parse error: {ex.Message}";
                return false;
            }
        }

        private static void WriteInitialConfig(JsonWriter w, ReplayInitialConfig cfg)
        {
            w.BeginObject();
            w.PropString("mode", cfg.Mode.ToString());
            w.PropString("seed", cfg.Seed.ToString(CultureInfo.InvariantCulture));
            w.PropInt("energyPerTurn", cfg.EnergyPerTurn);
            w.PropInt("cardsDrawnPerTurn", cfg.CardsDrawnPerTurn);
            w.PropInt("maxHandSize", cfg.MaxHandSize);
            w.PropInt("envTowerIntervalTurns", cfg.EnvTowerIntervalTurns);
            w.PropInt("envTowerTargetCount", cfg.EnvTowerTargetCount);
            w.PropInt("maxTurns", cfg.MaxTurns);
            w.PropBool("enableHeroPassives", cfg.EnableHeroPassives);
            w.PropBool("shuffleInitialDeck", cfg.ShuffleInitialDeck);

            w.PropName("initialCells");
            w.BeginArray();
            if (cfg.InitialCells != null)
            {
                for (int i = 0; i < cfg.InitialCells.Count; i++)
                {
                    ReplayBoardCellConfig c = cfg.InitialCells[i];
                    w.BeginObject();
                    w.PropInt("x", c.Coord.X);
                    w.PropInt("y", c.Coord.Y);
                    w.PropString("cellId", c.CellId);
                    w.PropString("element", c.Element.ToString());
                    w.PropInt("level", c.Level);
                    w.PropBool("isLocked", c.IsLocked);
                    w.PropInt("preventCardTurns", c.PreventCardTurns);
                    w.PropInt("doubleEffectTurns", c.DoubleEffectTurns);
                    if (c.Trap != null)
                    {
                        w.PropName("trap");
                        w.BeginObject();
                        w.PropString("trapId", c.Trap.TrapId);
                        w.PropInt("ownerSide", c.Trap.OwnerSide);
                        w.PropInt("turnsRemaining", c.Trap.TurnsRemaining);
                        w.PropInt("baseDamage", c.Trap.BaseDamage);
                        w.PropInt("bonusElementDamage", c.Trap.BonusElementDamage);
                        w.EndObject();
                    }
                    if (c.Spirit != null)
                    {
                        w.PropName("spirit");
                        w.BeginObject();
                        w.PropString("element", c.Spirit.Element.ToString());
                        w.PropInt("ownerSide", c.Spirit.OwnerSide);
                        w.PropInt("turnsRemaining", c.Spirit.TurnsRemaining);
                        w.EndObject();
                    }
                    if (c.Structure != null)
                    {
                        w.PropName("structure");
                        w.BeginObject();
                        w.PropString("structureId", c.Structure.StructureId);
                        w.PropInt("ownerSide", c.Structure.OwnerSide);
                        w.PropInt("turnsRemaining", c.Structure.TurnsRemaining);
                        w.EndObject();
                    }
                    w.EndObject();
                }
            }
            w.EndArray();

            w.PropName("allyDeployments");
            w.BeginArray();
            if (cfg.AllyDeployments != null)
            {
                for (int i = 0; i < cfg.AllyDeployments.Count; i++)
                {
                    DeploymentSlot s = cfg.AllyDeployments[i];
                    w.BeginObject();
                    w.PropString("heroId", s.HeroId);
                    w.PropInt("x", s.Coord.X);
                    w.PropInt("y", s.Coord.Y);
                    w.EndObject();
                }
            }
            w.EndArray();

            w.PropName("enemyDeployments");
            w.BeginArray();
            if (cfg.EnemyDeployments != null)
            {
                for (int i = 0; i < cfg.EnemyDeployments.Count; i++)
                {
                    EnemyDeploymentSlot s = cfg.EnemyDeployments[i];
                    w.BeginObject();
                    w.PropString("enemyId", s.EnemyId);
                    w.PropInt("x", s.Coord.X);
                    w.PropInt("y", s.Coord.Y);
                    w.EndObject();
                }
            }
            w.EndArray();

            w.PropName("deckCards");
            w.BeginArray();
            if (cfg.DeckCards != null)
            {
                for (int i = 0; i < cfg.DeckCards.Count; i++)
                {
                    WriteCardDefinition(w, cfg.DeckCards[i]);
                }
            }
            w.EndArray();

            w.PropName("excludedTowerCoords");
            w.BeginArray();
            if (cfg.ExcludedTowerCoords != null)
            {
                for (int i = 0; i < cfg.ExcludedTowerCoords.Count; i++)
                {
                    w.BeginObject();
                    w.PropInt("x", cfg.ExcludedTowerCoords[i].X);
                    w.PropInt("y", cfg.ExcludedTowerCoords[i].Y);
                    w.EndObject();
                }
            }
            w.EndArray();

            if (cfg.HeroCatalogOverride != null)
            {
                w.PropName("heroCatalogOverride");
                w.BeginArray();
                foreach (KeyValuePair<string, HeroDefinition> kvp in cfg.HeroCatalogOverride)
                {
                    WriteHeroDefinition(w, kvp.Value);
                }
                w.EndArray();
            }

            if (cfg.EnemyCatalogOverride != null)
            {
                w.PropName("enemyCatalogOverride");
                w.BeginArray();
                foreach (KeyValuePair<string, EnemyDefinition> kvp in cfg.EnemyCatalogOverride)
                {
                    WriteEnemyDefinition(w, kvp.Value);
                }
                w.EndArray();
            }

            if (cfg.RunContext != null)
            {
                w.PropName("runContext");
                WriteRunContext(w, cfg.RunContext);
            }

            if (cfg.ActivePowerIds != null && cfg.ActivePowerIds.Count > 0)
            {
                w.PropName("activePowerIds");
                w.BeginArray();
                for (int i = 0; i < cfg.ActivePowerIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(cfg.ActivePowerIds[i]))
                    {
                        w.String(cfg.ActivePowerIds[i]);
                    }
                }
                w.EndArray();
            }

            if (cfg.InitialAllyHpOverrides != null && cfg.InitialAllyHpOverrides.Count > 0)
            {
                w.PropName("initialAllyHpOverrides");
                w.BeginObject();
                foreach (KeyValuePair<string, int> kvp in cfg.InitialAllyHpOverrides)
                {
                    if (!string.IsNullOrEmpty(kvp.Key))
                    {
                        w.PropInt(kvp.Key, kvp.Value);
                    }
                }
                w.EndObject();
            }

            w.EndObject();
        }

        private static void WriteCardDefinition(JsonWriter w, DualPurposeCardDefinition card)
        {
            w.BeginObject();
            w.PropString("cardId", card.CardId);
            w.PropString("title", card.Title);
            w.PropBool("isDefaultPair", card.IsDefaultPair);
            w.PropInt("energyCost", card.EnergyCost);
            w.PropBool("burnOnResolve", card.BurnOnResolve);

            w.PropName("unitHalf");
            w.BeginObject();
            w.PropString("halfId", card.UnitHalf.HalfId);
            w.PropString("name", card.UnitHalf.Name);
            w.PropString("description", card.UnitHalf.Description);
            w.PropString("iconKey", card.UnitHalf.IconKey);
            w.PropInt("star", card.UnitHalf.Star);
            w.PropInt("energyCost", card.UnitHalf.EnergyCost);
            w.PropString("targetSide", card.UnitHalf.TargetSide.ToString());
            w.PropString("effectKind", card.UnitHalf.EffectKind.ToString());
            w.PropBool("activationAttack", card.UnitHalf.ActivationAttack);
            w.PropBool("triggersStarSkill", card.UnitHalf.TriggersStarSkill);
            w.PropBool("triggersSunSkill", card.UnitHalf.TriggersSunSkill);
            w.PropBool("isAoe", card.UnitHalf.IsAoe);
            w.PropBool("triggersDoubleAction", card.UnitHalf.TriggersDoubleAction);
            w.PropBool("cleanseDebuffs", card.UnitHalf.CleanseDebuffs);
            w.PropBool("scalesWithAdjacentTerrain", card.UnitHalf.ScalesWithAdjacentTerrain);
            w.PropInt("paramA", card.UnitHalf.ParamA);
            w.PropInt("paramB", card.UnitHalf.ParamB);
            w.PropInt("paramC", card.UnitHalf.ParamC);
            w.PropString("statusId", card.UnitHalf.StatusId);
            w.PropInt("statusDurationTurns", card.UnitHalf.StatusDurationTurns);
            w.EndObject();

            w.PropName("terrainHalf");
            w.BeginObject();
            w.PropString("halfId", card.TerrainHalf.HalfId);
            w.PropString("name", card.TerrainHalf.Name);
            w.PropString("description", card.TerrainHalf.Description);
            w.PropString("iconKey", card.TerrainHalf.IconKey);
            w.PropInt("star", card.TerrainHalf.Star);
            w.PropInt("energyCost", card.TerrainHalf.EnergyCost);
            w.PropString("targetMode", card.TerrainHalf.TargetMode.ToString());
            w.PropString("actionCategory", card.TerrainHalf.ActionCategory.ToString());
            w.PropString("transformElement", card.TerrainHalf.TransformElement.ToString());
            w.PropBool("disallowPlainCell", card.TerrainHalf.DisallowPlainCell);
            w.PropBool("locksCell", card.TerrainHalf.LocksCell);
            w.PropBool("isAoe", card.TerrainHalf.IsAoe);
            w.PropInt("durationTurns", card.TerrainHalf.DurationTurns);
            w.PropInt("paramA", card.TerrainHalf.ParamA);
            w.PropInt("paramB", card.TerrainHalf.ParamB);
            w.PropInt("paramC", card.TerrainHalf.ParamC);
            w.EndObject();

            w.EndObject();
        }

        private static void WriteHeroDefinition(JsonWriter w, HeroDefinition h)
        {
            w.BeginObject();
            w.PropString("id", h.Id);
            w.PropString("name", h.Name);
            w.PropString("role", h.Role);
            w.PropString("element", h.Element.ToString());
            w.PropInt("stars", h.Stars);
            w.PropInt("maxHp", h.MaxHp);
            w.PropInt("atk", h.Atk);
            w.PropInt("spd", h.Spd);
            w.PropInt("eql", h.Eql);
            w.PropInt("startingBlock", h.StartingBlock);
            w.PropString("defaultAction", h.DefaultAction.ToString());
            w.PropString("attackType", h.AttackType.ToString());
            w.PropString("lore", h.Lore);
            WriteSkillIfNotNull(w, "passiveSkill", h.PassiveSkill);
            WriteSkillIfNotNull(w, "starSkill", h.StarSkill);
            WriteSkillIfNotNull(w, "sunSkill", h.SunSkill);
            w.EndObject();
        }

        private static void WriteSkillIfNotNull(JsonWriter w, string name, HeroSkillDefinition s)
        {
            if (s == null) return;
            w.PropName(name);
            w.BeginObject();
            w.PropString("skillId", s.SkillId);
            w.PropString("name", s.Name);
            w.PropString("description", s.Description);
            w.PropString("kind", s.Kind.ToString());
            w.PropString("targetSide", s.TargetSide.ToString());
            w.PropString("attackType", s.AttackType.ToString());
            w.PropInt("baseDamage", s.BaseDamage);
            w.PropInt("blockAmount", s.BlockAmount);
            w.PropInt("healAmount", s.HealAmount);
            w.PropInt("healPercentMaxHp", s.HealPercentMaxHp);
            w.PropString("statusId", s.StatusId);
            w.PropInt("statusTurns", s.StatusTurns);
            w.PropInt("statusValue", s.StatusValue);
            w.PropInt("hitCount", s.HitCount);
            w.PropInt("secondaryParam", s.SecondaryParam);
            w.EndObject();
        }

        private static void WriteEnemyDefinition(JsonWriter w, EnemyDefinition e)
        {
            w.BeginObject();
            w.PropString("id", e.Id);
            w.PropString("name", e.Name);
            w.PropString("role", e.Role);
            w.PropString("element", e.Element.ToString());
            w.PropInt("stars", e.Stars);
            w.PropInt("maxHp", e.MaxHp);
            w.PropInt("atk", e.Atk);
            w.PropInt("spd", e.Spd);
            w.PropInt("startingBlock", e.StartingBlock);
            w.PropBool("isBoss", e.IsBoss);
            w.PropName("intentPattern");
            w.BeginArray();
            for (int i = 0; i < e.IntentPattern.Count; i++)
            {
                EnemyIntentStep st = e.IntentPattern[i];
                w.BeginObject();
                w.PropString("kind", st.Kind.ToString());
                w.PropInt("damage", st.Damage);
                w.PropInt("block", st.Block);
                w.PropString("statusType", st.StatusType.HasValue ? st.StatusType.Value.ToString() : null);
                w.PropInt("statusValue", st.StatusValue);
                w.PropInt("statusTurns", st.StatusTurns);
                w.PropBool("isAoe", st.IsAoe);
                w.EndObject();
            }
            w.EndArray();
            w.EndObject();
        }

        private static void WriteRunContext(JsonWriter w, ReplayRunContext r)
        {
            w.BeginObject();
            w.PropString("runSeed", r.RunSeed.ToString(CultureInfo.InvariantCulture));
            w.PropInt("nodeIndex", r.NodeIndex);
            w.PropString("nodeType", r.NodeType.ToString());
            w.PropString("encounterId", r.EncounterId);
            w.PropString("encounterTitle", r.EncounterTitle);
            w.PropBool("isElite", r.IsElite);
            w.PropBool("isBoss", r.IsBoss);

            w.PropName("heroStates");
            w.BeginArray();
            if (r.HeroStates != null)
            {
                for (int i = 0; i < r.HeroStates.Count; i++)
                {
                    ReplayRunHeroState h = r.HeroStates[i];
                    w.BeginObject();
                    w.PropString("heroId", h.HeroId);
                    w.PropInt("x", h.DeploymentCoord.X);
                    w.PropInt("y", h.DeploymentCoord.Y);
                    w.PropInt("initialHp", h.InitialHp);
                    w.PropInt("trueMaxHp", h.TrueMaxHp);
                    w.EndObject();
                }
            }
            w.EndArray();

            w.PropName("acquiredPowers");
            w.BeginArray();
            if (r.AcquiredPowers != null)
            {
                for (int i = 0; i < r.AcquiredPowers.Count; i++)
                {
                    PowerDefinition p = r.AcquiredPowers[i];
                    w.BeginObject();
                    w.PropString("powerId", p.PowerId);
                    w.PropString("name", p.Name);
                    w.PropString("displayKey", p.DisplayKey);
                    w.PropString("trigger", p.Trigger.ToString());
                    w.PropString("triggerCondition", p.TriggerCondition);
                    w.PropString("effectSummary", p.EffectSummary);
                    w.PropInt("paramValue", p.ParamValue);
                    w.EndObject();
                }
            }
            w.EndArray();

            w.EndObject();
        }

        private static bool TryReadInitialConfig(
            Dictionary<string, object> obj,
            out ReplayInitialConfig config,
            out string error)
        {
            config = null;

            if (!TryGetEnum(obj, "mode", out ReplayBattleMode mode) ||
                !TryGetUInt64(obj, "seed", out ulong seed) ||
                !TryGetInt32(obj, "energyPerTurn", out int energyPerTurn) ||
                !TryGetInt32(obj, "cardsDrawnPerTurn", out int cardsDrawn) ||
                !TryGetInt32(obj, "maxHandSize", out int maxHand) ||
                !TryGetInt32(obj, "envTowerIntervalTurns", out int towerInterval) ||
                !TryGetInt32(obj, "envTowerTargetCount", out int towerTargets) ||
                !TryGetInt32(obj, "maxTurns", out int maxTurns) ||
                !TryGetBool(obj, "enableHeroPassives", out bool passives) ||
                !TryGetBool(obj, "shuffleInitialDeck", out bool shuffleDeck))
            {
                error = "InitialConfig is missing or has invalid core parameters.";
                return false;
            }

            var cells = new List<ReplayBoardCellConfig>();
            if (TryGetArray(obj, "initialCells", out List<object> cellObjs))
            {
                for (int i = 0; i < cellObjs.Count; i++)
                {
                    if (!(cellObjs[i] is Dictionary<string, object> cObj) ||
                        !TryGetInt32(cObj, "x", out int x) ||
                        !TryGetInt32(cObj, "y", out int y) ||
                        !TryGetString(cObj, "cellId", out string cellId) ||
                        !TryGetEnum(cObj, "element", out ElementType elem) ||
                        !TryGetInt32(cObj, "level", out int level) ||
                        !TryGetBool(cObj, "isLocked", out bool isLocked) ||
                        !TryGetInt32(cObj, "preventCardTurns", out int preventTurns) ||
                        !TryGetInt32(cObj, "doubleEffectTurns", out int doubleTurns))
                    {
                        error = $"InitialCells entry at index {i} is corrupted.";
                        return false;
                    }

                    HexTrapState trap = null;
                    if (TryGetObject(cObj, "trap", out Dictionary<string, object> tObj))
                    {
                        if (!TryGetString(tObj, "trapId", out string tid) ||
                            !TryGetInt32(tObj, "ownerSide", out int os) ||
                            !TryGetInt32(tObj, "turnsRemaining", out int tr) ||
                            !TryGetInt32(tObj, "baseDamage", out int bd) ||
                            !TryGetInt32(tObj, "bonusElementDamage", out int bed))
                        {
                            error = $"Trap entry on cell {i} is corrupted.";
                            return false;
                        }
                        trap = new HexTrapState(tid, os, tr, bd, bed);
                    }

                    HexSpiritState spirit = null;
                    if (TryGetObject(cObj, "spirit", out Dictionary<string, object> sObj))
                    {
                        if (!TryGetEnum(sObj, "element", out ElementType se) ||
                            !TryGetInt32(sObj, "ownerSide", out int sos) ||
                            !TryGetInt32(sObj, "turnsRemaining", out int str))
                        {
                            error = $"Spirit entry on cell {i} is corrupted.";
                            return false;
                        }
                        spirit = new HexSpiritState(se, sos, str);
                    }

                    HexStructureState structure = null;
                    if (TryGetObject(cObj, "structure", out Dictionary<string, object> stObj))
                    {
                        if (!TryGetString(stObj, "structureId", out string stid) ||
                            !TryGetInt32(stObj, "ownerSide", out int stos) ||
                            !TryGetInt32(stObj, "turnsRemaining", out int sttr))
                        {
                            error = $"Structure entry on cell {i} is corrupted.";
                            return false;
                        }
                        structure = new HexStructureState(stid, stos, sttr);
                    }

                    cells.Add(new ReplayBoardCellConfig(new HexCoord(x, y), cellId, elem, level, isLocked, preventTurns, doubleTurns, trap, spirit, structure));
                }
            }

            if (!TryGetArray(obj, "allyDeployments", out List<object> allyObjs))
            {
                error = "InitialConfig is missing 'allyDeployments'.";
                return false;
            }
            var allies = new List<DeploymentSlot>(allyObjs.Count);
            for (int i = 0; i < allyObjs.Count; i++)
            {
                if (!(allyObjs[i] is Dictionary<string, object> aObj) ||
                    !TryGetString(aObj, "heroId", out string heroId) ||
                    !TryGetInt32(aObj, "x", out int x) ||
                    !TryGetInt32(aObj, "y", out int y))
                {
                    error = $"Ally deployment at index {i} is corrupted.";
                    return false;
                }
                allies.Add(new DeploymentSlot(heroId, new HexCoord(x, y)));
            }

            if (!TryGetArray(obj, "enemyDeployments", out List<object> enemyObjs))
            {
                error = "InitialConfig is missing 'enemyDeployments'.";
                return false;
            }
            var enemies = new List<EnemyDeploymentSlot>(enemyObjs.Count);
            for (int i = 0; i < enemyObjs.Count; i++)
            {
                if (!(enemyObjs[i] is Dictionary<string, object> eObj) ||
                    !TryGetString(eObj, "enemyId", out string enemyId) ||
                    !TryGetInt32(eObj, "x", out int x) ||
                    !TryGetInt32(eObj, "y", out int y))
                {
                    error = $"Enemy deployment at index {i} is corrupted.";
                    return false;
                }
                enemies.Add(new EnemyDeploymentSlot(enemyId, new HexCoord(x, y)));
            }

            if (!TryGetArray(obj, "deckCards", out List<object> cardObjs))
            {
                error = "InitialConfig is missing 'deckCards'.";
                return false;
            }
            var deck = new List<DualPurposeCardDefinition>(cardObjs.Count);
            for (int i = 0; i < cardObjs.Count; i++)
            {
                if (!(cardObjs[i] is Dictionary<string, object> cObj) || !TryReadCard(cObj, out DualPurposeCardDefinition card, out string cardErr))
                {
                    error = $"Deck card at index {i} is corrupted.";
                    return false;
                }
                deck.Add(card);
            }

            var excluded = new List<HexCoord>();
            if (TryGetArray(obj, "excludedTowerCoords", out List<object> exObjs))
            {
                for (int i = 0; i < exObjs.Count; i++)
                {
                    if (!(exObjs[i] is Dictionary<string, object> xObj) ||
                        !TryGetInt32(xObj, "x", out int x) ||
                        !TryGetInt32(xObj, "y", out int y))
                    {
                        error = $"ExcludedTowerCoord at index {i} is corrupted.";
                        return false;
                    }
                    excluded.Add(new HexCoord(x, y));
                }
            }

            Dictionary<string, HeroDefinition> heroOverride = null;
            if (TryGetArray(obj, "heroCatalogOverride", out List<object> heroObjs))
            {
                heroOverride = new Dictionary<string, HeroDefinition>(heroObjs.Count, StringComparer.Ordinal);
                for (int i = 0; i < heroObjs.Count; i++)
                {
                    if (!(heroObjs[i] is Dictionary<string, object> hObj) || !TryReadHero(hObj, out HeroDefinition h))
                    {
                        error = $"HeroCatalogOverride entry at index {i} is corrupted.";
                        return false;
                    }
                    heroOverride[h.Id] = h;
                }
            }

            Dictionary<string, EnemyDefinition> enemyOverride = null;
            if (TryGetArray(obj, "enemyCatalogOverride", out List<object> enemyCatObjs))
            {
                enemyOverride = new Dictionary<string, EnemyDefinition>(enemyCatObjs.Count, StringComparer.Ordinal);
                for (int i = 0; i < enemyCatObjs.Count; i++)
                {
                    if (!(enemyCatObjs[i] is Dictionary<string, object> eObj) || !TryReadEnemy(eObj, out EnemyDefinition e))
                    {
                        error = $"EnemyCatalogOverride entry at index {i} is corrupted.";
                        return false;
                    }
                    enemyOverride[e.Id] = e;
                }
            }

            ReplayRunContext runContext = null;
            if (TryGetObject(obj, "runContext", out Dictionary<string, object> rcObj))
            {
                if (!TryReadRunContext(rcObj, out runContext, out string rcErr))
                {
                    error = rcErr;
                    return false;
                }
            }

            List<string> activePowerIds = null;
            if (obj.TryGetValue("activePowerIds", out object rawPowerIds) && rawPowerIds != null)
            {
                if (!(rawPowerIds is List<object> powerIdObjs))
                {
                    error = "InitialConfig 'activePowerIds' must be an array.";
                    return false;
                }
                activePowerIds = new List<string>(powerIdObjs.Count);
                for (int i = 0; i < powerIdObjs.Count; i++)
                {
                    if (!(powerIdObjs[i] is string pId))
                    {
                        error = $"ActivePowerIds entry at index {i} is not a string.";
                        return false;
                    }
                    if (!string.IsNullOrEmpty(pId))
                    {
                        activePowerIds.Add(pId);
                    }
                }
            }

            Dictionary<string, int> hpOverrides = null;
            if (obj.TryGetValue("initialAllyHpOverrides", out object rawHpOverrides) && rawHpOverrides != null)
            {
                if (!(rawHpOverrides is Dictionary<string, object> hpObj))
                {
                    error = "InitialConfig 'initialAllyHpOverrides' must be an object.";
                    return false;
                }
                hpOverrides = new Dictionary<string, int>(hpObj.Count, StringComparer.Ordinal);
                foreach (KeyValuePair<string, object> kvp in hpObj)
                {
                    if (!TryGetInt32(hpObj, kvp.Key, out int hpVal))
                    {
                        error = $"InitialAllyHpOverrides entry '{kvp.Key}' is not a valid integer.";
                        return false;
                    }
                    hpOverrides[kvp.Key] = hpVal;
                }
            }

            config = new ReplayInitialConfig(
                mode,
                seed,
                energyPerTurn,
                cardsDrawn,
                maxHand,
                towerInterval,
                towerTargets,
                maxTurns,
                passives,
                shuffleDeck,
                cells,
                allies,
                enemies,
                deck,
                heroOverride,
                enemyOverride,
                excluded,
                runContext,
                activePowerIds,
                hpOverrides);

            error = string.Empty;
            return true;
        }

        private static bool TryReadCard(Dictionary<string, object> obj, out DualPurposeCardDefinition card, out string error)
        {
            card = null;
            if (!TryGetString(obj, "cardId", out string cardId) ||
                !TryGetString(obj, "title", out string title) ||
                !TryGetBool(obj, "isDefaultPair", out bool isDefault) ||
                !TryGetInt32(obj, "energyCost", out int cost) ||
                !TryGetBool(obj, "burnOnResolve", out bool burn) ||
                !TryGetObject(obj, "unitHalf", out Dictionary<string, object> uObj) ||
                !TryGetObject(obj, "terrainHalf", out Dictionary<string, object> tObj))
            {
                error = "Missing card fields.";
                return false;
            }

            if (!TryGetString(uObj, "halfId", out string uhId) ||
                !TryGetString(uObj, "name", out string uName) ||
                !TryGetString(uObj, "description", out string uDesc) ||
                !TryGetString(uObj, "iconKey", out string uIcon) ||
                !TryGetInt32(uObj, "star", out int uStar) ||
                !TryGetInt32(uObj, "energyCost", out int uCost) ||
                !TryGetEnum(uObj, "targetSide", out CombatTargetSide uSide) ||
                !TryGetEnum(uObj, "effectKind", out UnitHalfEffectKind uKind) ||
                !TryGetBool(uObj, "activationAttack", out bool actAtk) ||
                !TryGetBool(uObj, "triggersStarSkill", out bool trigStar) ||
                !TryGetBool(uObj, "triggersSunSkill", out bool trigSun) ||
                !TryGetBool(uObj, "isAoe", out bool uAoe) ||
                !TryGetBool(uObj, "triggersDoubleAction", out bool trigDouble) ||
                !TryGetBool(uObj, "cleanseDebuffs", out bool cleanse) ||
                !TryGetBool(uObj, "scalesWithAdjacentTerrain", out bool scales) ||
                !TryGetInt32(uObj, "paramA", out int uA) ||
                !TryGetInt32(uObj, "paramB", out int uB) ||
                !TryGetInt32(uObj, "paramC", out int uC) ||
                !TryGetString(uObj, "statusId", out string uStatus) ||
                !TryGetInt32(uObj, "statusDurationTurns", out int uDur))
            {
                error = "Invalid UnitHalf fields.";
                return false;
            }

            if (!TryGetString(tObj, "halfId", out string thId) ||
                !TryGetString(tObj, "name", out string tName) ||
                !TryGetString(tObj, "description", out string tDesc) ||
                !TryGetString(tObj, "iconKey", out string tIcon) ||
                !TryGetInt32(tObj, "star", out int tStar) ||
                !TryGetInt32(tObj, "energyCost", out int tCost) ||
                !TryGetEnum(tObj, "targetMode", out CardTargetMode tMode) ||
                !TryGetEnum(tObj, "actionCategory", out TerrainActionCategory tCat) ||
                !TryGetEnum(tObj, "transformElement", out ElementType tElem) ||
                !TryGetBool(tObj, "disallowPlainCell", out bool disallowPlain) ||
                !TryGetBool(tObj, "locksCell", out bool locksCell) ||
                !TryGetBool(tObj, "isAoe", out bool tAoe) ||
                !TryGetInt32(tObj, "durationTurns", out int tDur) ||
                !TryGetInt32(tObj, "paramA", out int tA) ||
                !TryGetInt32(tObj, "paramB", out int tB) ||
                !TryGetInt32(tObj, "paramC", out int tC))
            {
                error = "Invalid TerrainHalf fields.";
                return false;
            }

            if (tMode != CardTargetMode.Tile && tMode != CardTargetMode.EmptyTile)
            {
                error = "Invalid TerrainHalf TargetMode.";
                return false;
            }

            var uh = new UnitHalfDefinition(uhId, uName, uDesc, uIcon, uStar, uCost, uSide, uKind, actAtk, trigStar, trigSun, uAoe, trigDouble, cleanse, scales, uA, uB, uC, uStatus, uDur);
            var th = new TerrainHalfDefinition(thId, tName, tDesc, tIcon, tStar, tCost, tMode, tCat, tElem, disallowPlain, locksCell, tAoe, tDur, tA, tB, tC);
            card = new DualPurposeCardDefinition(cardId, title, uh, th, isDefault, cost, burn);
            error = string.Empty;
            return true;
        }

        private static bool TryReadHero(Dictionary<string, object> obj, out HeroDefinition hero)
        {
            hero = null;
            if (!TryGetString(obj, "id", out string id) ||
                !TryGetString(obj, "name", out string name) ||
                !TryGetString(obj, "role", out string role) ||
                !TryGetEnum(obj, "element", out ElementType elem) ||
                !TryGetInt32(obj, "stars", out int stars) ||
                !TryGetInt32(obj, "maxHp", out int maxHp) ||
                !TryGetInt32(obj, "atk", out int atk) ||
                !TryGetInt32(obj, "spd", out int spd) ||
                !TryGetInt32(obj, "eql", out int eql) ||
                !TryGetInt32(obj, "startingBlock", out int block) ||
                !TryGetEnum(obj, "defaultAction", out ActionType defAction) ||
                !TryGetEnum(obj, "attackType", out AttackType atkType))
            {
                return false;
            }

            TryGetString(obj, "lore", out string lore);
            HeroSkillDefinition passive = null;
            HeroSkillDefinition star = null;
            HeroSkillDefinition sun = null;
            if (TryGetObject(obj, "passiveSkill", out Dictionary<string, object> ps) && !TryReadSkill(ps, out passive)) return false;
            if (TryGetObject(obj, "starSkill", out Dictionary<string, object> ss) && !TryReadSkill(ss, out star)) return false;
            if (TryGetObject(obj, "sunSkill", out Dictionary<string, object> us) && !TryReadSkill(us, out sun)) return false;

            hero = new HeroDefinition(id, name, role, elem, stars, maxHp, atk, spd, eql, block, defAction, atkType, passive, star, sun, lore);
            return true;
        }

        private static bool TryReadSkill(Dictionary<string, object> obj, out HeroSkillDefinition skill)
        {
            skill = null;
            if (!TryGetString(obj, "skillId", out string id) ||
                !TryGetString(obj, "name", out string name) ||
                !TryGetString(obj, "description", out string desc) ||
                !TryGetEnum(obj, "kind", out HeroSkillKind kind) ||
                !TryGetEnum(obj, "targetSide", out CombatTargetSide side) ||
                !TryGetEnum(obj, "attackType", out AttackType atkType) ||
                !TryGetInt32(obj, "baseDamage", out int dmg) ||
                !TryGetInt32(obj, "blockAmount", out int blk) ||
                !TryGetInt32(obj, "healAmount", out int heal) ||
                !TryGetInt32(obj, "healPercentMaxHp", out int healPct) ||
                !TryGetString(obj, "statusId", out string statusId) ||
                !TryGetInt32(obj, "statusTurns", out int stTurns) ||
                !TryGetInt32(obj, "statusValue", out int stVal) ||
                !TryGetInt32(obj, "hitCount", out int hits) ||
                !TryGetInt32(obj, "secondaryParam", out int sec))
            {
                return false;
            }

            skill = new HeroSkillDefinition(id, name, desc, kind, side, atkType, dmg, blk, heal, statusId, stTurns, healPct, stVal, hits, sec);
            return true;
        }

        private static bool TryReadEnemy(Dictionary<string, object> obj, out EnemyDefinition enemy)
        {
            enemy = null;
            if (!TryGetString(obj, "id", out string id) ||
                !TryGetString(obj, "name", out string name) ||
                !TryGetString(obj, "role", out string role) ||
                !TryGetEnum(obj, "element", out ElementType elem) ||
                !TryGetInt32(obj, "stars", out int stars) ||
                !TryGetInt32(obj, "maxHp", out int maxHp) ||
                !TryGetInt32(obj, "atk", out int atk) ||
                !TryGetInt32(obj, "spd", out int spd) ||
                !TryGetInt32(obj, "startingBlock", out int block) ||
                !TryGetBool(obj, "isBoss", out bool isBoss) ||
                !TryGetArray(obj, "intentPattern", out List<object> patternObjs) ||
                patternObjs.Count == 0)
            {
                return false;
            }

            var steps = new EnemyIntentStep[patternObjs.Count];
            for (int i = 0; i < patternObjs.Count; i++)
            {
                if (!(patternObjs[i] is Dictionary<string, object> pObj) ||
                    !TryGetEnum(pObj, "kind", out EnemyIntentKind kind) ||
                    !TryGetInt32(pObj, "damage", out int dmg) ||
                    !TryGetInt32(pObj, "block", out int blk) ||
                    !TryGetInt32(pObj, "statusValue", out int stVal) ||
                    !TryGetInt32(pObj, "statusTurns", out int stTurns) ||
                    !TryGetBool(pObj, "isAoe", out bool isAoe))
                {
                    return false;
                }

                BattleStatusType? stType = null;
                if (pObj.TryGetValue("statusType", out object stRaw) && stRaw != null)
                {
                    if (!(stRaw is string stStr) || !Enum.TryParse(stStr, false, out BattleStatusType parsedSt) || !Enum.IsDefined(typeof(BattleStatusType), parsedSt))
                    {
                        return false;
                    }
                    stType = parsedSt;
                }

                steps[i] = new EnemyIntentStep(kind, dmg, blk, stType, stVal, stTurns, isAoe);
            }

            enemy = new EnemyDefinition(id, name, role, elem, stars, maxHp, atk, spd, block, isBoss, steps);
            return true;
        }

        private static bool TryReadRunContext(Dictionary<string, object> obj, out ReplayRunContext ctx, out string error)
        {
            ctx = null;
            if (!TryGetUInt64(obj, "runSeed", out ulong runSeed) ||
                !TryGetInt32(obj, "nodeIndex", out int nodeIndex) ||
                !TryGetEnum(obj, "nodeType", out RunNodeType nodeType) ||
                !TryGetString(obj, "encounterId", out string encId) ||
                !TryGetString(obj, "encounterTitle", out string encTitle) ||
                !TryGetBool(obj, "isElite", out bool isElite) ||
                !TryGetBool(obj, "isBoss", out bool isBoss))
            {
                error = "RunContext is corrupted.";
                return false;
            }

            var heroes = new List<ReplayRunHeroState>();
            if (TryGetArray(obj, "heroStates", out List<object> heroObjs))
            {
                for (int i = 0; i < heroObjs.Count; i++)
                {
                    if (!(heroObjs[i] is Dictionary<string, object> hObj) ||
                        !TryGetString(hObj, "heroId", out string hId) ||
                        !TryGetInt32(hObj, "x", out int x) ||
                        !TryGetInt32(hObj, "y", out int y) ||
                        !TryGetInt32(hObj, "initialHp", out int initHp) ||
                        !TryGetInt32(hObj, "trueMaxHp", out int maxHp))
                    {
                        error = $"RunContext heroState at index {i} is corrupted.";
                        return false;
                    }
                    heroes.Add(new ReplayRunHeroState(hId, new HexCoord(x, y), initHp, maxHp));
                }
            }

            var powers = new List<PowerDefinition>();
            if (TryGetArray(obj, "acquiredPowers", out List<object> pwrObjs))
            {
                for (int i = 0; i < pwrObjs.Count; i++)
                {
                    if (!(pwrObjs[i] is Dictionary<string, object> pObj) ||
                        !TryGetString(pObj, "powerId", out string pId) ||
                        !TryGetString(pObj, "name", out string pName) ||
                        !TryGetString(pObj, "displayKey", out string pKey) ||
                        !TryGetEnum(pObj, "trigger", out PowerTriggerType trigger) ||
                        !TryGetString(pObj, "triggerCondition", out string cond) ||
                        !TryGetString(pObj, "effectSummary", out string sum) ||
                        !TryGetInt32(pObj, "paramValue", out int param))
                    {
                        error = $"RunContext power at index {i} is corrupted.";
                        return false;
                    }
                    powers.Add(new PowerDefinition(pId, pName, pKey, trigger, cond, sum, param));
                }
            }

            ctx = new ReplayRunContext(runSeed, nodeIndex, nodeType, encId, encTitle, isElite, isBoss, heroes, powers);
            error = string.Empty;
            return true;
        }

        private static bool TryGetString(Dictionary<string, object> obj, string key, out string val)
        {
            val = string.Empty;
            if (!obj.TryGetValue(key, out object raw)) return false;
            if (raw == null) { val = string.Empty; return true; }
            if (raw is string s) { val = s; return true; }
            return false;
        }

        private static bool TryGetBool(Dictionary<string, object> obj, string key, out bool val)
        {
            val = false;
            if (!obj.TryGetValue(key, out object raw) || !(raw is bool b)) return false;
            val = b;
            return true;
        }

        private static bool TryGetInt32(Dictionary<string, object> obj, string key, out int val)
        {
            val = 0;
            if (!obj.TryGetValue(key, out object raw) || raw == null) return false;
            if (raw is long l && l >= int.MinValue && l <= int.MaxValue) { val = (int)l; return true; }
            if (raw is string s && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)) { val = parsed; return true; }
            return false;
        }

        private static bool TryGetInt64(Dictionary<string, object> obj, string key, out long val)
        {
            val = 0;
            if (!obj.TryGetValue(key, out object raw) || raw == null) return false;
            if (raw is long l) { val = l; return true; }
            if (raw is string s && long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed)) { val = parsed; return true; }
            return false;
        }

        private static bool TryGetUInt64(Dictionary<string, object> obj, string key, out ulong val)
        {
            val = 0;
            if (!obj.TryGetValue(key, out object raw) || raw == null) return false;
            if (raw is long l && l >= 0) { val = (ulong)l; return true; }
            if (raw is string s && ulong.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong parsed)) { val = parsed; return true; }
            return false;
        }

        private static bool TryGetEnum<TEnum>(Dictionary<string, object> obj, string key, out TEnum val) where TEnum : struct
        {
            val = default(TEnum);
            if (!obj.TryGetValue(key, out object raw)) return false;
            if (raw is string s && Enum.TryParse(s, false, out TEnum parsed) && Enum.IsDefined(typeof(TEnum), parsed))
            {
                val = parsed;
                return true;
            }
            return false;
        }

        private static bool TryGetObject(Dictionary<string, object> obj, string key, out Dictionary<string, object> val)
        {
            val = null;
            if (!obj.TryGetValue(key, out object raw) || !(raw is Dictionary<string, object> d)) return false;
            val = d;
            return true;
        }

        private static bool TryGetArray(Dictionary<string, object> obj, string key, out List<object> val)
        {
            val = null;
            if (!obj.TryGetValue(key, out object raw) || !(raw is List<object> list)) return false;
            val = list;
            return true;
        }

        private sealed class JsonWriter
        {
            private readonly StringBuilder _sb;
            private readonly Stack<bool> _needsComma = new Stack<bool>();
            private bool _justWrotePropName;

            public JsonWriter(StringBuilder sb)
            {
                _sb = sb;
            }

            public void BeginObject()
            {
                PrepareValue();
                _sb.Append('{');
                _needsComma.Push(false);
            }

            public void EndObject()
            {
                _needsComma.Pop();
                _sb.Append('}');
            }

            public void BeginArray()
            {
                PrepareValue();
                _sb.Append('[');
                _needsComma.Push(false);
            }

            public void EndArray()
            {
                _needsComma.Pop();
                _sb.Append(']');
            }

            public void PropName(string name)
            {
                if (_needsComma.Count > 0 && _needsComma.Peek())
                {
                    _sb.Append(',');
                }
                if (_needsComma.Count > 0)
                {
                    _needsComma.Pop();
                    _needsComma.Push(true);
                }
                WriteEscapedString(name);
                _sb.Append(':');
                _justWrotePropName = true;
            }

            public void PropString(string name, string value)
            {
                PropName(name);
                if (value == null) Null();
                else String(value);
            }

            public void PropInt(string name, int value)
            {
                PropName(name);
                PrepareValue();
                _sb.Append(value.ToString(CultureInfo.InvariantCulture));
            }

            public void PropBool(string name, bool value)
            {
                PropName(name);
                PrepareValue();
                _sb.Append(value ? "true" : "false");
            }

            public void Null()
            {
                PrepareValue();
                _sb.Append("null");
            }

            public void String(string value)
            {
                PrepareValue();
                WriteEscapedString(value);
            }

            private void PrepareValue()
            {
                if (_justWrotePropName)
                {
                    _justWrotePropName = false;
                    return;
                }

                if (_needsComma.Count > 0)
                {
                    if (_needsComma.Peek())
                    {
                        _sb.Append(',');
                    }
                    else
                    {
                        _needsComma.Pop();
                        _needsComma.Push(true);
                    }
                }
            }

            private void WriteEscapedString(string s)
            {
                _sb.Append('"');
                for (int i = 0; i < s.Length; i++)
                {
                    char c = s[i];
                    switch (c)
                    {
                        case '"': _sb.Append("\\\""); break;
                        case '\\': _sb.Append("\\\\"); break;
                        case '\b': _sb.Append("\\b"); break;
                        case '\f': _sb.Append("\\f"); break;
                        case '\n': _sb.Append("\\n"); break;
                        case '\r': _sb.Append("\\r"); break;
                        case '\t': _sb.Append("\\t"); break;
                        default:
                            if (c < ' ')
                            {
                                _sb.Append("\\u");
                                _sb.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                            }
                            else
                            {
                                _sb.Append(c);
                            }
                            break;
                    }
                }
                _sb.Append('"');
            }
        }

        private sealed class JsonParser
        {
            private const int MaxDepth = 64;
            private readonly string _src;
            private int _pos;

            public JsonParser(string src)
            {
                _src = src;
            }

            public bool TryParseRootObject(out Dictionary<string, object> root, out string error)
            {
                root = null;
                SkipWhitespace();
                if (_pos >= _src.Length || _src[_pos] != '{')
                {
                    error = "Expected JSON root object '{'.";
                    return false;
                }

                if (!TryParseObject(0, out root, out error))
                {
                    return false;
                }

                SkipWhitespace();
                if (_pos < _src.Length)
                {
                    error = $"Unexpected trailing characters at position {_pos}.";
                    root = null;
                    return false;
                }

                error = string.Empty;
                return true;
            }

            private bool TryParseValue(int depth, out object val, out string error)
            {
                val = null;
                if (depth > MaxDepth)
                {
                    error = "JSON nesting depth exceeded.";
                    return false;
                }

                SkipWhitespace();
                if (_pos >= _src.Length)
                {
                    error = "Unexpected end of JSON input.";
                    return false;
                }

                char c = _src[_pos];
                switch (c)
                {
                    case '{':
                        if (!TryParseObject(depth + 1, out Dictionary<string, object> obj, out error)) return false;
                        val = obj;
                        return true;
                    case '[':
                        if (!TryParseArray(depth + 1, out List<object> arr, out error)) return false;
                        val = arr;
                        return true;
                    case '"':
                        if (!TryParseString(out string str, out error)) return false;
                        val = str;
                        return true;
                    case 't':
                        if (!TryConsumeLiteral("true")) { error = $"Invalid literal at {_pos}."; return false; }
                        val = true;
                        error = string.Empty;
                        return true;
                    case 'f':
                        if (!TryConsumeLiteral("false")) { error = $"Invalid literal at {_pos}."; return false; }
                        val = false;
                        error = string.Empty;
                        return true;
                    case 'n':
                        if (!TryConsumeLiteral("null")) { error = $"Invalid literal at {_pos}."; return false; }
                        val = null;
                        error = string.Empty;
                        return true;
                    default:
                        if (c == '-' || (c >= '0' && c <= '9'))
                        {
                            if (!TryParseInteger(out long num, out error)) return false;
                            val = num;
                            return true;
                        }
                        error = $"Unexpected character '{c}' at position {_pos}.";
                        return false;
                }
            }

            private bool TryParseObject(int depth, out Dictionary<string, object> dict, out string error)
            {
                dict = new Dictionary<string, object>(StringComparer.Ordinal);
                _pos++; // '{'
                SkipWhitespace();
                if (_pos < _src.Length && _src[_pos] == '}')
                {
                    _pos++;
                    error = string.Empty;
                    return true;
                }

                while (true)
                {
                    SkipWhitespace();
                    if (_pos >= _src.Length || _src[_pos] != '"')
                    {
                        error = $"Expected object property key at position {_pos}.";
                        return false;
                    }

                    if (!TryParseString(out string key, out error)) return false;
                    SkipWhitespace();
                    if (_pos >= _src.Length || _src[_pos] != ':')
                    {
                        error = $"Expected ':' after property '{key}' at position {_pos}.";
                        return false;
                    }
                    _pos++;

                    if (!TryParseValue(depth, out object val, out error)) return false;
                    dict[key] = val;

                    SkipWhitespace();
                    if (_pos >= _src.Length)
                    {
                        error = "Truncated JSON object.";
                        return false;
                    }

                    if (_src[_pos] == '}')
                    {
                        _pos++;
                        error = string.Empty;
                        return true;
                    }

                    if (_src[_pos] != ',')
                    {
                        error = $"Expected ',' or '}}' at position {_pos}.";
                        return false;
                    }
                    _pos++;
                }
            }

            private bool TryParseArray(int depth, out List<object> list, out string error)
            {
                list = new List<object>();
                _pos++; // '['
                SkipWhitespace();
                if (_pos < _src.Length && _src[_pos] == ']')
                {
                    _pos++;
                    error = string.Empty;
                    return true;
                }

                while (true)
                {
                    if (!TryParseValue(depth, out object val, out error)) return false;
                    list.Add(val);

                    SkipWhitespace();
                    if (_pos >= _src.Length)
                    {
                        error = "Truncated JSON array.";
                        return false;
                    }

                    if (_src[_pos] == ']')
                    {
                        _pos++;
                        error = string.Empty;
                        return true;
                    }

                    if (_src[_pos] != ',')
                    {
                        error = $"Expected ',' or ']' at position {_pos}.";
                        return false;
                    }
                    _pos++;
                }
            }

            private bool TryParseString(out string result, out string error)
            {
                result = null;
                if (_pos >= _src.Length || _src[_pos] != '"')
                {
                    error = $"Expected '\"' at position {_pos}.";
                    return false;
                }
                _pos++;

                var sb = new StringBuilder();
                while (_pos < _src.Length)
                {
                    char c = _src[_pos++];
                    if (c == '"')
                    {
                        result = sb.ToString();
                        error = string.Empty;
                        return true;
                    }

                    if (c == '\\')
                    {
                        if (_pos >= _src.Length)
                        {
                            error = "Truncated escape sequence in JSON string.";
                            return false;
                        }

                        char esc = _src[_pos++];
                        switch (esc)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                if (_pos + 4 > _src.Length)
                                {
                                    error = "Truncated unicode escape in JSON string.";
                                    return false;
                                }
                                string hex = _src.Substring(_pos, 4);
                                if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int codePoint))
                                {
                                    error = $"Invalid unicode escape '\\u{hex}'.";
                                    return false;
                                }
                                sb.Append((char)codePoint);
                                _pos += 4;
                                break;
                            default:
                                error = $"Invalid escape character '\\{esc}'.";
                                return false;
                        }
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }

                error = "Unterminated JSON string.";
                return false;
            }

            private bool TryParseInteger(out long number, out string error)
            {
                number = 0;
                int start = _pos;
                if (_src[_pos] == '-') _pos++;
                int digitsStart = _pos;
                while (_pos < _src.Length && _src[_pos] >= '0' && _src[_pos] <= '9')
                {
                    _pos++;
                }

                if (_pos == digitsStart)
                {
                    error = $"Invalid number at position {start}.";
                    return false;
                }

                string token = _src.Substring(start, _pos - start);
                if (!long.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                {
                    error = $"Invalid integer '{token}' at position {start}.";
                    return false;
                }

                error = string.Empty;
                return true;
            }

            private bool TryConsumeLiteral(string literal)
            {
                if (_pos + literal.Length > _src.Length) return false;
                for (int i = 0; i < literal.Length; i++)
                {
                    if (_src[_pos + i] != literal[i]) return false;
                }
                _pos += literal.Length;
                return true;
            }

            private void SkipWhitespace()
            {
                while (_pos < _src.Length && char.IsWhiteSpace(_src[_pos]))
                {
                    _pos++;
                }
            }
        }
    }
}
