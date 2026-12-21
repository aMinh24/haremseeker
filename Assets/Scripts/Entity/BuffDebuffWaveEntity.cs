
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;



[Serializable]
public class BuffDebuffWaveEntity
{
    [JsonProperty("en")] public Dictionary<string, string> en;
    [JsonProperty("es")] public Dictionary<string, string> es;
    [JsonProperty("fr")] public Dictionary<string, string> fr;
    [JsonProperty("ru")] public Dictionary<string, string> ru;
    [JsonProperty("zh")] public Dictionary<string, string> zh;
    [JsonProperty("vi")] public Dictionary<string, string> vi;
    public Dictionary<string, string> GetCurrentLang() =>
        GameSettingsController.Instance.gameSettings.langCode switch
        {
            "en" => en,
            "vi" => vi,
            "fr" => fr,
            "es" => es,
            "ru" => ru,
            "zh" => zh,
            _ => en
        };

    public override string ToString()
    {
        var res = en.Keys.Aggregate("", (current, key) => current + $"en[{key}]: {en[key]}\n");
        res = vi.Keys.Aggregate(res, (current, key) => current + $"vi[{key}]: {vi[key]}\n");
        res = fr.Keys.Aggregate(res, (current, key) => current + $"fr[{key}]: {fr[key]}\n");
        res = es.Keys.Aggregate(res, (current, key) => current + $"es[{key}]: {es[key]}\n");
        res = ru.Keys.Aggregate(res, (current, key) => current + $"ru[{key}]: {ru[key]}\n");
        res = zh.Keys.Aggregate(res, (current, key) => current + $"zh[{key}]: {zh[key]}\n");
        return res;
    }
}
