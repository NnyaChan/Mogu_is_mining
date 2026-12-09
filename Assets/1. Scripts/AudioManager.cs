using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

//배경음과 효과음을 상황에 맞게 재생한다. 소리 파일과 크기는 모두 인스펙터에서 바꿔 끼운다.
//싱글톤 + DontDestroyOnLoad: 씬을 다시 불러와도(다음 일차) 배경음이 끊기지 않는다.
//StartScene과 MainScene 양쪽에 같은 프리팹으로 두면, 먼저 생긴 하나만 남고 나머지는 스스로 파괴된다.
//
//씬이 열릴 때마다 씬 안의 대상을 찾아 연결한다:
//  걷기·벽타기   ← PlayerManager.IsWalking / IsClimbMoving (움직이는 동안 반복 재생)
//  광석 깨기     ← MiningController.OnBlockBroken (다이너마이트로 부서진 블록은 폭발음만 낸다)
//  다이너마이트  ← DynamiteThrower.OnExploded(단계) → 단계별 크기
//  까마귀        ← BlackoutFader.OnCrowSpawned
//  버튼 클릭     ← 씬의 모든 Button (꺼져 있는 것 포함). 실행 중에 만든 버튼은 RegisterButtons로 등록한다
//
//설정 창의 배경음/효과음 크기(BgmVolume, SfxVolume, 0~1)는 항목별 크기에 곱해진다. 세이브 슬롯과 무관한 기기 설정이라 PlayerPrefs에 저장한다.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("배경음")]
    [SerializeField] AudioClip bgm;
    [SerializeField, Range(0f, 1f)] float bgmVolume = 0.5f;

    [Header("이동 (움직이는 동안 반복)")]
    [SerializeField] AudioClip walkClip;
    [SerializeField, Range(0f, 1f)] float walkVolume = 0.6f;
    [SerializeField] AudioClip climbClip;
    [SerializeField, Range(0f, 1f)] float climbVolume = 0.6f;

    [Header("채굴")]
    [SerializeField] AudioClip blockBreakClip;
    [SerializeField, Range(0f, 1f)] float blockBreakVolume = 0.8f;

    [Header("다이너마이트")]
    [SerializeField] AudioClip explosionClip;
    [Tooltip("단계별 폭발음 크기. 순서: Lv1, Lv2, Lv3")]
    [SerializeField, Range(0f, 1f)] float[] explosionVolumes = { 0.5f, 0.75f, 1f };

    [Header("UI")]
    [SerializeField] AudioClip buttonClickClip;
    [SerializeField, Range(0f, 1f)] float buttonClickVolume = 0.8f;

    [Header("까마귀 (암전)")]
    [SerializeField] AudioClip crowClip;
    [SerializeField, Range(0f, 1f)] float crowVolume = 0.8f;

    const string BgmVolumeKey = "Settings.BgmVolume";
    const string SfxVolumeKey = "Settings.SfxVolume";

    //설정 창 배경음 크기 (0~1). 바꾸면 바로 반영되고 PlayerPrefs에 저장된다
    public float BgmVolume
    {
        get => bgmMaster;
        set { bgmMaster = Mathf.Clamp01(value); PlayerPrefs.SetFloat(BgmVolumeKey, bgmMaster); }
    }

    //설정 창 효과음 크기 (0~1). 걷기·벽타기·채굴·폭발·버튼·까마귀 모두에 곱해진다
    public float SfxVolume
    {
        get => sfxMaster;
        set { sfxMaster = Mathf.Clamp01(value); PlayerPrefs.SetFloat(SfxVolumeKey, sfxMaster); }
    }

    float bgmMaster = 1f;
    float sfxMaster = 1f;

    AudioSource bgmSource;
    AudioSource moveSource; //걷기·벽타기 반복용
    AudioSource sfxSource;  //한 번 재생하는 효과음용

    PlayerManager player;
    MiningController mining;
    DynamiteThrower dynamite;
    BlackoutFader fader;
    readonly HashSet<Button> registeredButtons = new HashSet<Button>();

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject); //씬을 다시 불러와 생긴 두 번째 AudioManager (정상)
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        bgmMaster = PlayerPrefs.GetFloat(BgmVolumeKey, 1f);
        sfxMaster = PlayerPrefs.GetFloat(SfxVolumeKey, 1f);

        bgmSource = CreateSource(true);
        moveSource = CreateSource(true);
        sfxSource = CreateSource(false);

        SceneManager.sceneLoaded += OnSceneLoaded; //Awake에서 구독하므로 첫 씬에서도 호출된다
        PlayBgm();
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Unsubscribe();
        Instance = null;
    }

    AudioSource CreateSource(bool loop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        return source;
    }

    void Update()
    {
        if (Instance != this) return; //파괴 대기 중인 두 번째 AudioManager
        UpdateMoveSound();
        bgmSource.volume = bgmVolume * bgmMaster; //플레이 중 인스펙터·설정 창에서 바꾼 크기를 바로 반영
    }

    // ───── 배경음 ─────

    void PlayBgm()
    {
        if (bgm == null) return;
        if (bgmSource.clip == bgm && bgmSource.isPlaying) return;
        bgmSource.clip = bgm;
        bgmSource.volume = bgmVolume * bgmMaster;
        bgmSource.Play();
    }

    // ───── 걷기·벽타기 ─────

    //움직이는 동안 해당 소리를 반복하고, 멈추면 끈다
    void UpdateMoveSound()
    {
        AudioClip clip = null;
        float volume = 0f;
        if (player != null && player.isActiveAndEnabled)
        {
            if (player.IsClimbMoving) { clip = climbClip; volume = climbVolume; }
            else if (player.IsWalking) { clip = walkClip; volume = walkVolume; }
        }

        if (clip == null)
        {
            if (moveSource.isPlaying) moveSource.Stop();
            return;
        }

        moveSource.volume = volume * sfxMaster;
        if (moveSource.clip != clip || !moveSource.isPlaying)
        {
            moveSource.clip = clip;
            moveSource.Play();
        }
    }

    // ───── 한 번 재생하는 효과음 ─────

    public void PlayButtonClick() { PlayOneShot(buttonClickClip, buttonClickVolume); }

    void OnBlockBroken(Vector3Int cell)
    {
        if (mining != null && mining.Locked) return; //다이너마이트 폭발로 부서지는 블록 (여러 개가 동시에 부서지므로 폭발음만)
        PlayOneShot(blockBreakClip, blockBreakVolume);
    }

    void OnDynamiteExploded(int level)
    {
        int index = level - 1;
        float volume = (explosionVolumes != null && index >= 0 && index < explosionVolumes.Length) ? explosionVolumes[index] : 1f;
        PlayOneShot(explosionClip, volume);
    }

    void OnCrowSpawned() { PlayOneShot(crowClip, crowVolume); }

    void PlayOneShot(AudioClip clip, float volume)
    {
        if (clip == null) return; //소리를 아직 넣지 않은 항목은 조용히 넘어간다
        sfxSource.PlayOneShot(clip, volume * sfxMaster);
    }

    // ───── 버튼 ─────

    //root 아래의 모든 Button(꺼져 있는 것 포함)에 클릭 소리를 붙인다. 실행 중에 만든 버튼(상점 칸 등)은 만든 쪽에서 호출한다.
    public void RegisterButtons(GameObject root)
    {
        if (root == null) return;
        foreach (Button button in root.GetComponentsInChildren<Button>(true)) Register(button);
    }

    void Register(Button button)
    {
        if (button == null || !registeredButtons.Add(button)) return; //이미 붙였으면 다시 붙이지 않는다
        button.onClick.AddListener(PlayButtonClick);
    }

    // ───── 씬 연결 ─────

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Unsubscribe();

        player = FindAnyObjectByType<PlayerManager>();
        mining = FindAnyObjectByType<MiningController>();
        dynamite = FindAnyObjectByType<DynamiteThrower>(FindObjectsInactive.Include);
        fader = FindAnyObjectByType<BlackoutFader>(FindObjectsInactive.Include);

        if (mining != null) mining.OnBlockBroken += OnBlockBroken;
        if (dynamite != null) dynamite.OnExploded += OnDynamiteExploded;
        if (fader != null) fader.OnCrowSpawned += OnCrowSpawned;

        //이전 씬의 버튼은 파괴되었으므로 목록을 비우고 새 씬의 버튼에 다시 붙인다
        registeredButtons.Clear();
        foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Register(button);

        moveSource.Stop();
        PlayBgm();
        Debug.Log($"[사운드] {scene.name} 연결: 버튼 {registeredButtons.Count}개, 플레이어 {(player != null ? "O" : "X")}, 채굴 {(mining != null ? "O" : "X")}, 다이너마이트 {(dynamite != null ? "O" : "X")}, 암전 {(fader != null ? "O" : "X")}");
    }

    void Unsubscribe()
    {
        if (mining != null) mining.OnBlockBroken -= OnBlockBroken;
        if (dynamite != null) dynamite.OnExploded -= OnDynamiteExploded;
        if (fader != null) fader.OnCrowSpawned -= OnCrowSpawned;
    }
}
