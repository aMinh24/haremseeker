using System;
using System.Collections.Generic;
using System.Linq;

[Serializable]
public class CampaignData
{
    public List<CampaignMapV2> mapsV2;
    public List<CampaignMapData> maps;
    public List<CampaignLevel> campaigns;
    public List<UnitScript> unitScripts;
}

[Serializable]
public class CampaignMapData
{
    public string id;
    public List<CampaignLevel> stages = new List<CampaignLevel>();
}


[Serializable]
public class CampaignLevel
{
    public int mapIndex = 0;
    public int gold;
    public int level;
    public string crystalId;
    public string boss;
    public int ironDrop;
    public int crystalDrop;
    public string enemy2;
    public string enemy3;
    public string enemy1;
    public string id;
    public string ironId;
    public int stageId;
    public CampaignScripts scripts = null;

    public List<Enemy> GetEnemies()
    {
        var enemyIds = new List<string>() { enemy1, enemy2, enemy3 };
        var enemies = new List<Enemy>();


        enemyIds.ForEach(id =>
        {
            UnitInfo config = Common.unitInfoData.unitEnemyTroop.First(unit => unit.id == id);
            enemies.Add(new Enemy(config.id, (ElementType)config.element, false, config.LocaleDisplayData.name, 0));
        });

        return enemies;
    }

    public Enemy GetBoss()
    {
        if (this.boss == "") { return null; }

        UnitInfo config = Common.unitInfoData.unitEnemyTroop.First(unit => unit.id == boss);
        return new Enemy(config.id, (ElementType)config.element, true, config.LocaleDisplayData.name, 21, "Lorem ipsum dolor sit amet, consectetur adipiscing elit. Donec vitae leo sapien. Etiam iaculis at leo non elementum. Donec ut purus lorem. Nunc efficitur faucibus nisl, a tincidunt lorem lobortis vitae. Vestibulum volutpat tellus in augue pellentesque, quis facilisis dui ultricies. Suspendisse potenti. Etiam congue diam lacus, vel pulvinar dolor ultrices a. Aliquam finibus elementum finibus. Suspendisse at risus sit amet justo interdum ornare. Morbi erat diam, pharetra vitae sagittis eget, accumsan ac ligula.\nPellentesque dignissim massa placerat, convallis enim ut, commodo ex. Aliquam rutrum elit ac lacus ultricies egestas. Sed lectus nisi, hendrerit nec justo a, laoreet vestibulum mi. Donec viverra mollis ante ut aliquet. Phasellus sed metus sit amet neque ultrices dignissim. Proin bibendum non magna eu dictum. Maecenas sed mi ac velit vulputate consequat varius et lacus. Sed dui dui, fringilla a libero eu, tincidunt consequat odio. Nunc malesuada sed neque id efficitur. Vivamus dictum libero eu nibh iaculis fringilla. Nunc elementum volutpat turpis vitae aliquam. Integer dignissim nisl libero, eget semper nunc tincidunt eget.");
    }
}

[Serializable]
public class UnitScript
{
    public string id;
    public List<string> dieScripts = new List<string>();
    public List<string> dieScripts_vi = new List<string>();
    public List<string> dieScripts_fr = new List<string>();
    public List<string> dieScripts_es = new List<string>();
    public List<string> dieScripts_ru = new List<string>();
    public List<string> dieScripts_zh = new List<string>();
    public Dictionary<string, DisplayData> LocaleData = new();
    public DisplayData LocaleDisplayData => LocaleData[GameSettingsController.Instance.gameSettings.langCode];
}

[Serializable]
public class CampaignScripts
{
    public int stageIndex;
    public List<CampaignScriptItem> stageScripts = new List<CampaignScriptItem>();
    public List<CampaignScriptItem> bossScripts = new List<CampaignScriptItem>();
}

[Serializable]
public class CampaignScriptItem
{
    public string unitId;
    public string script;
    public bool isAutoScript;
}