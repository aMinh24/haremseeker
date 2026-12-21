using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class OfficialStoreContentView : MonoBehaviour
{
    [SerializeField] private GameObject unitMPPrefab;
    [SerializeField] private GameObject runeMPPrefab;
    [SerializeField] private GameObject buildingMPPrefab;
    [SerializeField] private GameObject herosSkinMPPrefab;
    [SerializeField] private GameObject eggMPPrefab;
    [SerializeField] private GameObject chestMPPrefab;

    [SerializeField] private Transform unitMPTrans;
    [SerializeField] private Transform runeMPTrans;
    [SerializeField] private Transform buildingMPTrans;
    [SerializeField] private Transform heroskinMPTrans;
    [SerializeField] private Transform eggMPTrans;
    [SerializeField] private Transform chestMPTrans;

    // Start is called before the first frame update
    private void Start()
    {
        EggRenderer();
        UnitRenderer();
        RuneRenderer();
        ChestRenderer();
    }

    // Update is called once per frame
    private void Update()
    {
        
    }

    private void UnitRenderer()
    {
        List<UnitMPConfig> items = Common.gameConfig.UnitMPs;
        var indexers = new List<string> {
            "141511",
            "141512",
            "141513",
            "141514"
        };

        for (int i = 0; i < indexers.Count; i++)
        {
            var uid = indexers[i];
            UnitMPConfig config = Common.gameConfig.UnitMPs.Where(x => x.unitMPInfo.id == uid).First();

            if (config == null) return;
            GameObject item = Instantiate(unitMPPrefab);
            item.transform.SetParent(unitMPTrans);
            float itemSize = 0.91211f;
            item.transform.localScale = new Vector3(itemSize, itemSize, itemSize);
            UnitMPItem unitMPItem = item.GetComponent<UnitMPItem>();
            unitMPItem.unitMPConfig = config;

        }
    }

    private void RuneRenderer()
    {
        List<RuneMPConfig> items = Common.gameConfig.RuneMPs;
        var indexers = new List<string> {
            "121151",
            "121152",
            "121153"
        };

        for (int i = 0; i < indexers.Count; i++)
        {
            var uid = indexers[i];
            RuneMPConfig config = Common.gameConfig.RuneMPs.Where(x => x.runeMPInfo.id == uid).First();

            if (config == null) return;
            GameObject item = Instantiate(runeMPPrefab);
            item.transform.SetParent(runeMPTrans);
            float itemSize = 0.91211f;
            item.transform.localScale = new Vector3(itemSize, itemSize, itemSize);
            RuneMPItem runeMPItem = item.GetComponent<RuneMPItem>();
            runeMPItem.runeMPConfig = config;

        }
    }

    private void EggRenderer()
    {
        List<EggMPConfig> items = Common.gameConfig.EggMPs;
        var indexers = new List<string> {
            "112341",
            "112342",
            "112343",
            "112344"

        };

        for (int i = 0; i < indexers.Count; i++)
        {
            var uid = indexers[i];
            EggMPConfig config = Common.gameConfig.EggMPs.Where(x => x.eggMPInfo.id == uid).First();

            if (config == null) return;
            GameObject item = Instantiate(eggMPPrefab);
            item.transform.SetParent(eggMPTrans);
            float itemSize = 0.91211f;
            item.transform.localScale = new Vector3(itemSize, itemSize, itemSize);
            EggMPItem eggMPItem = item.GetComponent<EggMPItem>();
            eggMPItem.eggMPConfig = config;

        }
    }

    private void ChestRenderer()
    {
        List<ChestMPConfig> items = Common.gameConfig.ChestMPs;
        var indexers = new List<string> {
            "112341",
            "112342",
            "112343"

        };

        for (int i = 0; i < indexers.Count; i++)
        {
            var uid = indexers[i];
            ChestMPConfig config = Common.gameConfig.ChestMPs.Where(x => x.chestMPInfo.id == uid).First();

            if (config == null) return;
            GameObject item = Instantiate(chestMPPrefab);
            item.transform.SetParent(chestMPTrans);
            float itemSize = 0.91211f;
            item.transform.localScale = new Vector3(itemSize, itemSize, itemSize);
            ChestMPItem chestMPItem = item.GetComponent<ChestMPItem>();
            chestMPItem.chestMPConfig = config;

        }
    }
}
