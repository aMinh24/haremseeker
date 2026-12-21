using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game
{
    public enum GameBattleUnitActionType
    {
        Delay,
        Audio,
        Effect,
        DimBackground,
        ShakingCamera
    }

    [Serializable]
    public class GameBattleLog
    {
    }


    [Serializable]
    public class GameBattleUnitLog
    {
        public string unitId;
        public bool isEnemy;
        public bool attackAlone;
        public Vector3Ser scale;
        public Vector3Ser localPosition;
        public Vector3Ser targetLocalPosition;


        public int attackIndex;
        public bool attackIdle;
        public bool showDamage;
        public bool playDamageSound;
        public int? overrideDamageSound = null;
        public DamageReason damageReason;
        public List<GameBattleUnitAction> unitActions;
        public float startActionDelay;
        public float endActionDelay;
        public List<Dictionary<int, float>> damages;
        public float waitDelay;


        public Vector3Ser cameraStartPosition;
        public Vector3Ser cameraEndPosition;
        public float cameraMoveDelay;
        public bool isMoveCamera;
        public bool isSpecial = false;
        public float positionDifference = 0;

        public GameBattleUnitLog()
        {
            unitActions = new List<GameBattleUnitAction>();
        }
    }


    [Serializable]
    public class GameBattleUnitAction
    {
        public float delay;
        public GameBattleUnitActionType actionType; //0 delay, 1 audio, 2 effect, 3 dimbg, 4 shaking camera

        public SfxClips audioClip;

        public GameBattleEffect effectType;
        public int sortingLayer; //10 battle
        public bool isSortingLayerOffset;
        public Vector3Ser localPosition;
        public Vector3Ser localScale;
        public QuaternionSer rotation;

        public float dimBackgroundFadeInDuration;
        public float dimBackgroundDuration;
        public float dimBackgroundDelay;

         public float shakingCameraDuration;
        public int shakingCameraFrame;
        public int shakingCameraFrequency = 15;
    }

    [Serializable]
    public class Vector3Ser
    {
        public float x, y, z;

        public Vector3Ser(Vector3 obj)
        {
            x = obj.x;
            y = obj.y;
            z = obj.z;
        }

        public Vector3 ToVector3()
        {
            return new Vector3(x: x, y: y, z: z);
        }
        
        public override string ToString()
        {
            return $"({x}, {y}, {z})";
        }
    }

    [Serializable]
    public class QuaternionSer
    {
        public float x, y, z;
        public float? w = null;

        public QuaternionSer(Quaternion obj)
        {
            x = obj.x;
            y = obj.y;
            z = obj.z;
            w = obj.w;
        }

        public Quaternion ToQuaternion()
        {
            return new Quaternion(x: x, y: y, z: z, w: w ?? 0);
        }

        public Quaternion ToEuler()
        {
            return Quaternion.Euler(x, y, z);
        }

        public Vector3 ToVector3()
        {
            return new Vector3(x, y, z);
        }
    }


    [Serializable]
    public class GameBattleUnitConfig
    {
        public GameBattleUnitSideConfig left;
        public GameBattleUnitSideConfig right;
    }

    public class GameBattleUnitSideConfig
    {
        public GameBattleUnitLog attacked;
        public GameBattleUnitLog attack;
        public GameBattleUnitLog attack1;
        public GameBattleUnitLog attack2;
        public GameBattleUnitLog attack3;
        public GameBattleUnitLog buff;
        public GameBattleUnitLog damage;
    }

    public class GameBattleMapData
    {
        public List<GameBattleMap> maps;
    }

    public class GameBattleMap
    {
        public int index;
        public List<GameBattleMapPosition> positions;
    }

    public class GameBattleMapPosition
    {
        public float offsetX;
        public float offsetY;
        public float multiplier;
    }
    
    
    [Serializable]
    public class GameBattleDamage
    {
        [JsonProperty("attack_index")] 
        public AttackActionType attackType;
        
        [JsonProperty("damage_reason")] 
        public DamageReason damageReason;
    }
}