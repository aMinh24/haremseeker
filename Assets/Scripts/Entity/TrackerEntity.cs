using System;
using System.Collections.Generic;
using System.Drawing;
using Game;

// This Class Collection stores modified Entity class for tracking purpose

public class UnitConfigListTrack
{
    public List<UnitConfigTrack> unitConfigs { get; set; }

    public UnitConfigListTrack()
    {
        unitConfigs = new List<UnitConfigTrack>();
    }
}

public class UnitConfigTrack
{
    public UnitInfoTrack unitInfo { get; set; }
    public List<CardConfigTrack> cards { get; set; }
    
    public UnitConfigTrack(UnitInfoTrack _unitInfo)
    {
        unitInfo = _unitInfo;
        cards = new List<CardConfigTrack>();
    }
}

public class UnitInfoTrack
{
    public string id;
    // public float height = 1;
    // public string name;
    // public int type;
    // public ElementType element;
    public bool isBoss = false;
    // public ActionType action = ActionType.BasicAtk;
    // public int atk;
    // public int hp;
    // public int spd;
    // public int eql;
    // public List<string> skills;
    public List<string> items;
    public List<string> gears;
    
    public UnitInfoTrack(
         string _id,
         // float _height,
         // string _name,
         // int _type,
         // ElementType _element,
         bool _isBoss ,
         // ActionType _action,
         // int _atk,
         // int _hp,
         // int _spd,
         // int _eql,
         // List<string> _skills,
         List<string> _items,
         List<string> _gears
    )
    {
        id =  _id;
        // height = _height;
        // name =  _name;
        // type =  _type;
        // element =  _element;
        isBoss =  _isBoss ;
        //     action =  _action;
        // atk =  _atk;
        // hp = _hp;
        // spd = _spd;
        // eql =  _eql;
        //     skills = _skills;
        items =  _items;
        gears =  _gears;
    }
}

public class CardConfigTrack
{
    public string cardId;
    
    public CardConfigTrack(string _cardId)
    {
        cardId = _cardId;
    }
}

public class MatchResultInfoTrack
{    
    public bool isVictory;
    public CampaignRank rank;
    public TimeSpan gameTime;
    
    public MatchResultInfoTrack(
        bool _isVictory,
        CampaignRank _rank,
        TimeSpan _gameTime
    )
    {
        isVictory = _isVictory;
        rank = _rank;
        gameTime = _gameTime;
    }
}

// public class BattleCellTrack
// {
//     public BattleCellInfoTrack battleCellInfo;
//
//     public BattleCellTrack()
//     {
//         battleCellInfo = _cellInfo;
//     }
// }

public class BattleCellInfoTrack
{
    public string id;
    public List<RSPoint> locations;

    public BattleCellInfoTrack(string _id, List<RSPoint> _locations)
    {
        id = _id;
        locations = _locations;
    }
}

public class BattleUnitListTrack
{
    public List<BattleUnitData> battleUnits { get; set; }

    public BattleUnitListTrack()
    {
        battleUnits = new List<BattleUnitData>();
    }
}

// public class BattleUnitListTrack
// {
//     public List<BattleUnitTrack> battleUnits { get; set; }
//
//     public BattleUnitListTrack()
//     {
//         battleUnits = new List<BattleUnitTrack>();
//     }
// }
//
// public class BattleUnitTrack
// {
//     public UnitConfigTrack unitConfigTrack;
//     public RSPoint location;
//     public bool IsEnemy;
//
//     public BattleUnitTrack(UnitConfigTrack _unitConfigTrack, RSPoint _location, bool _isEnemy)
//     {
//         unitConfigTrack = _unitConfigTrack;
//         location = _location;
//         IsEnemy = _isEnemy;
//     }
// }

