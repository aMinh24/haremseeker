using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum BgAudios
{
    Main,
    Game,
    Boss,
}

public enum SfxClips
{
    Click = 0,
    CardDragUp = 1,
    CardDragDown = 2,
    UnitDragUp = 3,
    UnitDragDown = 4,
    VictorySound = 5,
    TerrainTransform = 6,
    Healing = 7,
    Hover = 8,
    GlassBreak = 9,
    UnitDead = 10,
    BuffEffect = 11,
    RuneEffect = 12,
    Poison = 13,
    Damage = 14,
    CommandPhase = 15,
    ActionPhase = 16,
    DefeatSound = 17,
    CardMove = 18,
    PhoenixSkill = 19,
    PhoenixExplodeCell = 20,
    DropBuilding = 21,
    SelectUnit = 22,
    HoverMain = 23,
    ClickMain = 24,
    BossWanderer = 25,
    BossTurtle = 26,
    GriffinFly = 27,
    BookRoar = 28,
    BearIceDamage = 29,
    BearSkill = 30,
    UnitSkillEffect = 31,
    FireManSkill = 32,
    WandererFireDamage = 33,
    CampaignMode = 34,
    FireBallDrop = 35,
    NinjaMoving = 36,
    FireManAttack = 37,
    Jump = 38,
    LaserLoad = 39,
    WindSwoosh = 40,
    // WandererJumpDown = 40,
    U_01_NormalAtk = 41,
    NebulaSword = 42,
    Bomb = 43,
    LightningBolt = 44,
    LightningRuneFight = 45,
    U_02_NormalAtk = 46,
    U_67_Atk3 = 47,
    U_67_Atk2 = 48,
    AstronomyLightDown = 49,
    AstronomyLightUp = 50,
    CardBattle = 51,
    HealingAll = 52,
    ArrowDown = 53,
    ArrowHit = 54,
    M_12_NormalAtk = 55,
    M_12_Atk2 = 56,
    U_03_Atk3 = 57,
    U_17_Atk3 = 58,
    U_68_Atk3 = 59,
    M_01_NormalAtk = 60,
    U_11_Cell_Skill2 = 61,
    U_19_Cell_NormalAtk = 62,
    U_11_Skill2 = 63,
    WaterImpact = 64,
    M_06_Cell_NormalAtk = 65,
    Purify = 66,
    FireTornado = 67,
    NaturalGrowth =68,
    MoTrung= 72,
    MoRune= 73, 
    Revival = 74,
    SprayDown = 77,
    Paper = 79,
    ClaimReward = 80,
    ClaimResource = 81,
    UnLockChain=82,
    CompleteMission=83,
    CompleteTask=84,
    NewMission=85,
    ClaimRewardTutorial=86,
    QuickBuff=87
}

public class SoundManager : MonoBehaviour
{

    public List<AudioSource> bgSources;
    public List<AudioSource> efxSources;
    public List<AudioClip> bgAudioClips;
    public List<AudioClip> sfxAudioClips;

    public float lowPitchRange = .95f;        //The lowest a sound effect will be randomly pitched.
    public float highPitchRange = 1.05f;      //The highest a sound effect will be randomly pitched.
    public bool isBgSoundPlaying { get; private set; }
    public BgAudios currentAudio { get; private set; }

    // Static singleton property
    public static SoundManager Instance { get; private set; }
    private int efxSourceIndex = 0;
    private int bgSourceIndex = 0;
    public AudioSource bgSource;

    public float bgVolume = 1.0f;
    public float fxVolume = 1.0f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        GetFromLocal();
        PlayBgMusic(BgAudios.Main);
        isBgSoundPlaying = true;
    }

    public bool ToggleBGSound()
    {
        if (bgSource == null) bgSource = GetBgSource();

        isBgSoundPlaying = !isBgSoundPlaying;

        if (isBgSoundPlaying)
        {
            bgSource.Play();
        }
        else
        {
            bgSource.Pause();
        }

        return isBgSoundPlaying;
    }
    private float GetBaseVolumeByBg(BgAudios src)
    {
        switch (src)
        {
            case BgAudios.Main:
                return 0.35f;
            default:
                return 0.4f;
        }
    }
    public void StopBgMusic()
    {
        if (bgSource == null) bgSource = GetBgSource();

        bgSource.Stop();
        isBgSoundPlaying = false;
    }
    public void PlayBgMusic(BgAudios bgAudio, bool newInstance = false)
    {
        if (bgSource == null || newInstance) bgSource = GetBgSource();

        if (bgAudio == currentAudio && isBgSoundPlaying) return;

        currentAudio = bgAudio;
        bgSource.clip = bgAudioClips[(int)currentAudio];
        bgSource.volume = GetBaseVolumeByBg(bgAudio) * bgVolume;
        bgSource.loop = true;
        bgSource.Play();
        isBgSoundPlaying = true;
    }
    public void SetBGVolume(float value, bool shouldSave = true)
    {
        bgVolume = value;
        if (shouldSave) {
            SaveToLocal();
        }

        if (bgSource == null) bgSource = GetBgSource();
        bgSource.volume = GetBaseVolumeByBg(currentAudio) * bgVolume;
    }
    
    
    public void SetFxVolume(float value, bool shouldSave = true)
    {
        fxVolume = value;
        if (shouldSave) {
            SaveToLocal();
        }
    }
    public void SaveToLocal() {
        PlayerPrefs.SetFloat("soundBgVolume", bgVolume);
        PlayerPrefs.SetFloat("soundFxVolume", fxVolume);
    }
    private void GetFromLocal()
    {
        // if (GameSettingsController.instance is null) return;
        // bgVolume = GameSettingsController.instance.gameSettings.bgVolume;
        // fxVolume = GameSettingsController.instance.gameSettings.fxVolume;
        bgVolume = PlayerPrefs.GetFloat("soundBgVolume", 1);
        fxVolume = PlayerPrefs.GetFloat("soundFxVolume", 0.8f);

        Logger.Info("GetFromLocal", bgVolume.ToString());
        Logger.Info("GetFromLocal", fxVolume.ToString());
    }
    public void SetBgVolumeFade(float volume, float duration)
    {
        StartCoroutine(setBgVolumeFade(volume, duration));
    }

    public void FadeInBgVolume(float duration)
    {
        SetBgVolumeFade(bgVolume, duration);
    }
    private IEnumerator setBgVolumeFade(float volume, float duration)
    {
        var tempSrc = bgSources[bgSourceIndex];
        var anim = new AnimateHelper(duration, tempSrc.volume, volume);
        while (anim.update())
        {
            tempSrc.volume = anim.value;
            yield return new WaitForEndOfFrame();
        }

        tempSrc.volume = volume;
    }
    //Used to play single sound clips.
    public void PlaySingle(AudioClip clip, float volume = 1.0f)
    {
        var efxSource = GetAudioSource();

        // efxSource.clip = clip;
        // efxSource.Play();

        efxSource.PlayOneShot(clip, volume * fxVolume);
    }
    public void PlaySfx(SfxClips clip)
    {
        var volume = 1.0f;

        if (clip == SfxClips.Hover) volume = 0.35f;
        else if (clip == SfxClips.HoverMain) volume = 0.25f;
        else if (clip == SfxClips.GlassBreak) volume = 0.4f;
        else if (clip == SfxClips.UnitSkillEffect) volume = 0.8f;

        PlaySingle(sfxAudioClips[(int)clip], volume);
    }
    public void PlaySfx(SfxClips clip, float delay)
    {
        if (delay == 0) PlaySfx(clip);
        else StartCoroutine(processPlaySfx(clip, delay));
    }

    private IEnumerator processPlaySfx(SfxClips clip, float delay)
    {
        yield return new WaitForSeconds(delay);
        PlaySfx(clip);
    }




    //RandomizeSfx chooses randomly between various audio clips and slightly changes their pitch.
    public void PlayRandomSfx(params AudioClip[] clips)
    {
        //Generate a random number between 0 and the length of our array of clips passed in.
        var randomIndex = Random.Range(0, clips.Length);

        //Choose a random pitch to play back our clip at between our high and low pitch ranges.
        var randomPitch = Random.Range(lowPitchRange, highPitchRange);

        //Set the pitch of the audio source to the randomly chosen pitch.
        var efxSource = GetAudioSource();
        efxSource.pitch = randomPitch;

        PlaySingle(clips[randomIndex]);
    }

    private AudioSource GetAudioSource()
    {
        efxSourceIndex++;
        if (efxSourceIndex >= efxSources.Count) efxSourceIndex = 0;
        return efxSources[efxSourceIndex];
    }

    private AudioSource GetBgSource()
    {
        bgSourceIndex++;
        if (bgSourceIndex >= bgSources.Count) bgSourceIndex = 0;
        // Common.print("GetBgSource " + bgSourceIndex);
        return bgSources[bgSourceIndex];
    }
}
