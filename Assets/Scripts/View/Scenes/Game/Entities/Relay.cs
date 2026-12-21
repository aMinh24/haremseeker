using System;
using System.Collections.Generic;
using UnityEngine.Serialization;

namespace Game
{
    
    public enum RSGameSocketMessageTarget
    {
        Any,
        Players,
        Watchers,
        Client,
        Host
    }

    public enum RSGameSocketMessageType
    {
        CmdReady,
        CmdOpponentQuit,
        DataInitUnitSpec,
        DataInitUnitSpecClient,
        DataInitUnitSpecServer,
        DataInitUnitSpecRequest,
        DataInitCardData,
        DataInitCardDataRequest,
        DataInitCardDataClient,
        DataInitCardDataServer,
        DataInitCellData,
        DataInitCellDataRequest,
        DataInitUnitData,
        DataInitUnitDataClient,
        DataInitUnitDataServer,
        DataInitUnitDataRequest,
        DataInitTransformCellData,
        DataInitTransformCellDataRequest,
        ActionData,
        CmdActionPhase,
        CmdPing,
        CmdAckMessage,
    }

    public enum RSGameSocketActionType
    {
        ActionPhase = 0,
        ActionCardShow = 1,
        ActionCardPlace = 2,
        ActionCardTransform = 3,
        ActionCellTransform = 4,
        ActionCardProcess = 5,
        ActionUnitActionText = 6,
        ActionUnitApplySkillRuneFx = 7,
        ActionUnitBattle = 8,
        ActionUnitDamage = 9,
        ActionUnitRecover = 10,
        ActionSpiritAction = 11,
        ActionCellMerge = 12,
        ActionCellUnlocked = 13,
        ActionCellHideEnergyBlock = 14,
        ActionUnitApplyStatusFx = 15,
        ActionCardVersus = 16,
        ActionClearDebuff = 17,
        ActionAstronomyLightUp = 18,
        ActionAstronomyLightDown = 19,
        ActionSleepWakeup = 20,
        ActionUnitTeleport = 21,
        ActionProcessRune = 22,
        ActionThunderRodDamage = 23,
        ActionCellHideWolfTotem = 24,
        ActionUnitRemoveStatus = 25,
        ActionTriggerEvent = 26,
        ActionGameOver = 27,
        ActionCellObject = 28,
        ActionSwap = 29,
        ActionConfirmDeath = 30,
        ActionSetStackingStatusesData = 31,
        ActionProtectTarget = 32,
        ActionApplyPoisonBomb = 33,
        ActionGameStart = 34,
        ActionDelay = 35,
        ActionSpawnTroop  =36,
        ActionClearBuff = 37,
        ActionShowOverplayingAlert =38,
        ActionClearSkillFx = 39,
        ActionStartOverplayingAction =40,
        ActionGameForfeit = 41,
        ActionUnitAnimation=42
    }

    public enum RSGameSocketTriggerEventType
    {
        HealingBuff
    }
    
    [Serializable]
    public class RSGameSocketMessage
    {
        public RSGameSocketMessageType messageType;

        public string clientId;
        public string messageId;
        public bool isAckRequired;
        public string createdDate;
        public GameMode clientGameMode;
        public RSGameSocketMessageTarget messageTarget = RSGameSocketMessageTarget.Any;


        public PublicStorage unitSpecData;
        public List<Dictionary<string, string>> cardData;
        public List<RSPointString> cellData;
        public List<BattleUnitData> unitData;
        public RSGameTransformCell transformCellData;
        public List<RSPointString> cardPlacedData;
        public RSGameSocketActionData actionData;
    }


//ACTION CLASSES =====
    [Serializable]
    public class RSPointString
    {
        public RSPoint location;
        public string content;
    }


    [Serializable]
    public class RSGameSocketActionData
    {
        public RSGameSocketActionType actionType;
        public float delayAfterAction = 0f;

        public int turn = 1;
        public List<BattleUnitData> unitStates;

        public RSGameSocketActionPhase phase;
        public RSGameSocketActionCardShow cardShow;
        public RSGameSocketActionCardPlace cardPlace;
        public RSGameSocketActionCardTransform cardTransform;
        public RSGameSocketActionCellTransform cellTransform;
        public RSGameSocketActionCardProcess cardProcess;
        public RSGameSocketActionUnitActionText unitActionText;
        public RSGameSocketActionUnitBattle unitBattle;
        public RSGameSocketActionUnitDamage unitDamage;
        public RSGameSocketActionUnitRecover unitRecover;
        public RSGameSocketActionSpiritAction spiritAction;
        public RSGameSocketActionCellMerge cellMerge;
        public RSGameSocketActionCellUnlocked cellUnlocked;
        public RSGameSocketActionCellHideEnergyBlock cellHideEnergyBlock;
        public RSGameSocketActionUnitApplyStatusFx unitApplyStatusFx;
        public RSGameSocketActionGameOver gameOver;
        public RSGameSocketActionCardVersus cardVersus;
        public RSGameSocketActionClearBuffDebuff clearDebuff;
        public RSGameSocketActionClearBuffDebuff clearBuff;
        public RSGameSocketActionSleepWakeup sleepWakeup;
        public RSGameSocketActionUnitTeleport unitTeleport;
        public RSGameSocketActionThunderRodDamage thunderRodDamage;
        public RSGameSocketActionProcessRune processRune;
        public RSGameSocketActionUnitRemoveStatus unitRemoveStatus;
        public RSGameSocketActionAstronomyLightDown astronomyLightDown;
        public RSGameSocketActionCellHideWolfTotem cellHideWolfTotem;
        public RSGameSocketActionTriggerEvent triggerEvent;
        public RSGameSocketCellObjectActionData cellObjectAction;
        public RSGameSocketActionSwap swapAction;
        public RSGameSocketActionSetStackableStatuses setStackabkeepStatuses;
        public RSGameSocketActionProtectTarget protectTarget;
        public RSGameSocketActionUnitApplyStatusFx poisonBomb;
        public RSGameSocketActionUnitApplySkillRuneFx skillFx;
        public RSGameSocketActionConfirmDeath death;
        public RSGameSocketSpawnTroopActionData spawnTroop;
        public RSGameSocketShowOverplayingAlertData showOverplayingAlertData;
        public RSGameSocketClearSKillFx clearSkillFx;
        public RSGameSocketUnitAnimation unitAnimation;

    }

    public class RSGameSocketClearSKillFx
    {
        public string unitId;
    }

    public class RSGameSocketShowOverplayingAlertData
    {
        public int turnLeft = 0;
    }

    public class RSGameSocketActionUnitApplySkillRuneFx
    {
        public string runeId;
        public string unitId;
        public bool failed = false;
    }

    public enum ProtectTargetActionType
    {
        Set,
        Action
    }

    [Serializable]
    public class RSGameSocketActionProtectTarget
    {
        public ProtectTargetActionType actionType;
        public string protectorId;
        public string targetId;
    }

    [Serializable]
    public class RSGameSocketActionSetStackableStatuses
    {
        public string unitId;
        public StackableStatusData data = null;
        [FormerlySerializedAs("statusType")] public UnitStackableStatus status;
        public StackableStatusActionType actionType;
    }

    [Serializable]
    public class RSGameSocketCellObjectActionData
    {
        public string objectId = null;
        public string data = null;
    }

    [Serializable]
    public class RSGameSocketSpawnTroopActionData
    {
        public RSPoint location;
        public string troopId;
        public bool isEnemyProps;
        public bool fxSummon;
    }

    [Serializable]
    public class RSGameSocketActionCardVersus
    {
        public RSPoint location;
        public RSCardVersusData versusData;
        public bool isRandomResult;
    }

    [Serializable]
    public class RSGameSocketActionTriggerEvent
    {
        public RSGameSocketTriggerEventType triggerType;
    }

    [Serializable]
    public class RSGameSocketActionPhase
    {
        public GamePhases phase;
    }

    [Serializable]
    public class RSGameSocketActionCardShow
    {
        public List<string> cards;
        public bool isEnemyCard;
    }


    [Serializable]
    public class RSGameSocketActionCardPlace
    {
        public string cardId;
        public RSPoint location;
        public bool isUnitShard;
        public bool isEnemyCard;
    }

    [Serializable]
    public class RSGameSocketActionCardTransform
    {
        public List<RSPointString> transformCells;
        public RSPoint location;
    }

    [Serializable]
    public class RSGameSocketActionCellTransform
    {
        public string cellInfoId;
        public RSPoint location;
    }

    [Serializable]
    public class RSGameSocketActionCardProcess
    {
        public string cardId;
        public RSPoint location;
        public string shardId;
        public bool isEnemyCard;
        public List<RSUnitDamageData> damageTargets;
    }

    [Serializable]
    public class RSGameSocketActionUnitActionText
    {
        public string text;
        public ColorSer color;
        public string unitId;
        public bool randomPosition = false;
        public float fontSize = 50;
        public bool isShaking = true;
        public bool isNum = false;
    }

    [Serializable]
    public class RSGameSocketActionUnitBattle
    {
        public string attackId;
        public RSCheckDamageDie damageDie;
        public int attackIndex;
        public List<string> targetIds;
    }

    [Serializable]
    public class RSGameSocketActionUnitDamage
    {
        public DamageReason reason;
        public List<RSUnitDamageData> damageTargets;
    }

    [Serializable]
    public class RSGameSocketActionUnitRecover
    {
        public int recoverHP;
        public string unitId;
        public bool isRevival;
        public bool allowExceedMaxHp;
        public bool showFx;
        public bool playSound;
    }

    [Serializable]
    public class RSGameSocketActionSpiritAction
    {
        public List<RSUnitDamageData> damageTargets;
        public RSPoint location;
        public bool isKilled = false;
    }

    [Serializable]
    public class RSGameSocketActionCellMerge
    {
        public List<Dictionary<string, List<RSPoint>>> cellMergeData;
    }

    [Serializable]
    public class RSGameSocketActionCellUnlocked
    {
        public RSPoint location;
    }

    [Serializable]
    public class RSGameSocketActionCellHideEnergyBlock
    {
        public RSPoint location;
    }

    [Serializable]
    public class RSGameSocketActionCellHideWolfTotem
    {
        public RSPoint location;
    }


    [Serializable]
    public class RSGameSocketActionUnitApplyStatusFx
    {
        public string unitId;
        public string owner;
        public int turn;
        public int value;
        public float atk;
        public UnitStatusFXs status;
        public bool showTitle;
    }

    [Serializable]
    public class RSGameSocketActionGameOver
    {
        public string result;
        public string WinPlayer;
        public string LosePlayer;
    }


// OTHER =====

    [Serializable]
    public class RSGameTransformCell
    {
        public List<RSPointString> cellTransforms;
        public List<List<RSPointString>> cellTransforms3;
        public List<RSPoint> unusedCells;
    }

    [Serializable]
    public class RSBattleUnitApplyingStatus
    {
        public bool isBuff = true;
        public string ownerId;
        public int turn;
        public int value;
        public float atk;
        public List<UnitStatusFXs> immuneStatus = null;
        public int coverDamage;
    }

    [Serializable]
    public class RSCardVersusData
    {
        public RSPoint location;
        public string cardId;
        public string createdTime;
        public string displayTime;
        public bool isUnitShard;
        public bool isCardPlacedByAI;
        public bool isEnemyCard;


        public string loseCardId;
        public string loseCreatedTime;
        public string loseDisplayTime;
    }

    [Serializable]
    public class RSGameSocketActionClearBuffDebuff
    {
        public string unitId;
    }

    [Serializable]
    public class RSGameSocketActionSleepWakeup
    {
        public string unitId;
    }

    [Serializable]
    public class RSGameSocketActionSwap
    {
        public RSPoint triggeredCellLocation;
        public List<RSPoint> prevCellsLocation;
        public List<RSPoint> nextCellsLocation;
    }

    [Serializable]
    public class RSGameSocketActionConfirmDeath
    {
        public string unitId;
    }

    [Serializable]
    public class RSGameSocketActionUnitTeleport
    {
        public RSPoint location;
        public string unitId;
        [FormerlySerializedAs("targetCell")] public RSPoint targetLocation;
        public bool swapUnits;
    }

    [Serializable]
    public class RSGameSocketActionThunderRodDamage
    {
        public RSPoint location;
        public int damage;
        public bool isDie;
    }

    [Serializable]
    public class RSGameSocketActionProcessRune
    {
        public RSPoint location;
    }

    [Serializable]
    public class RSGameSocketActionUnitRemoveStatus
    {
        public string unitId;
        public List<UnitStatusFXs> removeStatus;
    }

    [Serializable]
    public class RSGameSocketActionAstronomyLightDown
    {
        public RSPoint location;
    }

    [Serializable]
    public class RSCheckDamageDie
    {
        [FormerlySerializedAs("isDie")] public bool isDead;
        public bool isEvaded;
        public bool isCritical;
        public int damageHp;
        public int liveBlk;
        public int baseDamageHp = 0;
        public bool isTriggerAttack = false;
        public DateTime createdAt = DateTime.Now;

        public RSCheckDamageDie(
            bool isDie,
            int damageHp,
            int liveBlk,
            bool isEvaded,
            bool isCritical,
            int baseDamageHp = 0,
            bool isTriggerAttack = false)
        {
            isDead = isDie;
            this.damageHp = damageHp;
            this.liveBlk = liveBlk;
            this.isEvaded = isEvaded;
            this.isCritical = isCritical;
            this.baseDamageHp = baseDamageHp;
            this.isTriggerAttack = isTriggerAttack;
        }
    }

    public class RSCheckPillarDie
    {
        public bool isDie;
        public int damageHp;
        public int remainDamage;
        public CellThunderRod thunderRod;
    }

    [Serializable]
    public class RSUnitDamageData
    {
        public string attackerId = null;
        public string unitId;
        public RSCheckDamageDie damageDie;

        public static RSUnitDamageData Init(string unitId, RSCheckDamageDie rs, BattleUnit attacker = null)
        {
            var item = new RSUnitDamageData
            {
                unitId = unitId,
                damageDie = rs,
                attackerId = attacker?.UniqueId
            };
            return item;
        }
    }
    [Serializable]
    public class RSGameSocketUnitAnimation
    {
        public string unitId;
        public int  indextAnimate;
    }
}