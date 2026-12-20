using System;
using System.Collections.Generic;
using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 수송선의 흐름: 앱을 켠 뒤 처음이면 시작 화면(시작·설정·나가기)을 띄우고, 시작하면 진행을 읽는다.
    // 처음 출동이면 출동 안내와 조작법을, 판에서 돌아왔으면 깨어남 글(대원 N호, 지난 판 결과)을 보인다.
    // 단말기를 바라보면 안내가 뜨고 E로 쓴다: 기록 단말기(찾은 기록 읽기), 장비 단말기(샘플로 해금, 바로 저장), 강하정(판 시작).
    // 화면이 열린 동안은 조작과 단말기 쓰기를 끄고, 닫힌 다음 프레임에 다시 켠다(닫은 E로 다시 열리지 않게).
    // 수송선에서는 총을 쓰지 않는다.
    public sealed class ShipDirector : MonoBehaviour
    {
        const string WakeTitleFormat = "대원 {0}호 투입 준비";
        const string StandBy = "출동 대기";
        const string DiedFormat = "구역 {0}에서 전사";
        const string DiedAtNestCore = "둥지 중심에서 전사";
        const string RetreatedFormat = "구역 {0}에서 철수";
        const string RetreatedAtNestCore = "둥지 중심에서 철수";
        const string Won = "둥지 중심을 무너뜨렸다";
        const string SamplesFormat = "얻은 샘플 +{0} (가진 샘플 {1})";
        const string RecordsFormat = "찾은 기록 {0}개";

        [SerializeField] Player player;
        [SerializeField] Interactor interactor;
        [SerializeField] Terminal recordsTerminal;
        [SerializeField] Terminal armoryTerminal;
        [SerializeField] Terminal podTerminal;
        [SerializeField] ShipHud hud;
        [SerializeField] MessageScreen message;
        [SerializeField] ArmoryScreen armory;
        [SerializeField] RecordsScreen records;
        [SerializeField] TitleScreen title;               // 없으면(검사) 시작 화면 없이 바로 시작한다
        [SerializeField] SettingsScreen settings;
        [SerializeField] IntroScreen intro;               // 없으면(검사) 처음 출동에 출동 안내 글을 보인다
        [SerializeField] bool autoStart = true;           // 검사에서는 끄고 Begin을 직접 부른다

        int _closedFrame = -1;
        bool _launched;
        GameSettings _settings;
        Func<Progress> _load;
        RunResult _last;

        public SaveStore Store { get; set; }              // 해금을 저장할 곳. null이면 파일에 쓰지 않는다(검사)
        public Progress Progress { get; private set; }
        public Action LaunchAction { get; set; } = SceneFlow.LoadRun;
        public bool ScreenOpen { get; private set; }
        public Action QuitAction { get; set; } = GameExit.Quit;
        public Action ReloadAction { get; set; } = SceneFlow.LoadShip;    // 처음부터 다시 뒤에 수송선을 다시 연다
        public bool TitleOpen { get; private set; }

        public GameSettings Settings                       // 설정 화면이 쓰는 값. 검사는 검사용 접두사로 바꾼다
        {
            get => _settings ??= GameSettings.Default;
            set => _settings = value;
        }

        void Start()
        {
            if (!autoStart) return;
            Store = SaveStore.Default;
            Settings.Apply();
            Settings.ApplyScreen();
            var last = RunHandoff.LastResult;
            RunHandoff.LastResult = null;
            MusicPlayer.Play(MusicTrack.Ship);
            Open(() => Store.Load(), last);
        }

        // 앱을 켠 뒤 처음이면 시작 화면을 띄우고, "시작"을 누를 때 진행을 읽어 시작한다(확인 스크립트가 그 전에 저장 위치를 바꿀 수 있게).
        // 이미 보였으면(판에서 돌아옴, 처음부터 다시) 바로 시작한다.
        public void Open(Func<Progress> load, RunResult last)
        {
            if (title == null || TitleScreen.ShownThisLaunch)
            {
                Begin(load(), last);
                return;
            }
            _load = load;
            _last = last;
            player.SetArmed(false);
            ShowTitle();
        }

        void ShowTitle()
        {
            TitleOpen = true;
            player.SetMenuOpen(true);
            title.Show(OnTitleChoice);
        }

        void OnTitleChoice(TitleScreen.Choice choice)
        {
            switch (choice)
            {
                case TitleScreen.Choice.Start:
                    TitleOpen = false;
                    Begin(_load(), _last);                    // 안내 글이 바로 뜨므로 조작은 그 글을 닫을 때 켜진다
                    break;
                case TitleScreen.Choice.Settings:
                    if (settings != null) settings.Show(Settings, player.Look, StartOver, ShowTitle);
                    else ShowTitle();
                    break;
                case TitleScreen.Choice.Quit:
                    QuitAction?.Invoke();
                    break;
                case TitleScreen.Choice.Intro:              // 인트로 다시 보기: 끝나면 시작 화면으로(진행은 읽지 않는다)
                    if (intro != null) intro.Show(ShowTitle);
                    else ShowTitle();
                    break;
            }
        }

        // 설정의 "처음부터 다시"(수송선에서만): 지금 진행을 백업 파일로 복사해 두고, 새 진행(출동 0)을 저장하고,
        // 판 기록에 한 줄을 남긴 뒤 수송선을 다시 연다(시작 화면은 이미 보였으므로 출동 안내와 조작법부터).
        // 백업이나 저장에 실패하면 진행을 바꾸지 않고 수송선도 그대로 둔다.
        public void StartOver()
        {
            try
            {
                Store?.Backup(DateTime.Now);
                Store?.Save(new Progress());
            }
            catch (Exception e)
            {
                Debug.LogError("처음부터 다시 하지 못했다: " + e.Message);
                return;
            }
            RunLog.Append(Store, RunLogLine.StartOver(DateTime.Now));
            ReloadAction?.Invoke();
        }

        public void Begin(Progress progress, RunResult lastResult)
        {
            Progress = progress;
            MusicPlayer.Play(MusicTrack.Ship);
            player.SetArmed(false);
            interactor.Init(player.GetComponentInChildren<Camera>().transform);
            hud.SetSamples(progress.Samples);
            recordsTerminal.Used += OpenRecords;
            armoryTerminal.Used += OpenArmory;
            podTerminal.Used += Launch;

            if (lastResult != null) OpenMessage(WakeTitle(), WakeBody(lastResult));
            else if (progress.Sorties == 0 && intro != null)
            {
                OpenScreen();                                   // 처음 출동: 이야기 인트로 → 조작법
                intro.Show(() => OpenMessage(ControlsText.Title, ControlsText.Body));
            }
            else if (progress.Sorties == 0)
                OpenMessage(Story.BriefingTitle, Story.Briefing, () => OpenMessage(ControlsText.Title, ControlsText.Body));
            else OpenMessage(WakeTitle(), StandBy);
        }

        void Update()
        {
            if (Progress == null) return;
            if (player.MenuOpen) interactor.Enabled = false;          // 멈춤 메뉴가 열린 동안 단말기를 쓰지 않는다
            else if (!ScreenOpen && !interactor.Enabled && Time.frameCount > _closedFrame && !player.MenuClosedThisFrame)
                interactor.Enabled = true;
            var terminal = interactor.Enabled ? interactor.Current : null;
            hud.SetPrompt(terminal != null ? terminal.Prompt : null);
        }

        void Launch()
        {
            if (_launched) return;
            _launched = true;
            LaunchAction?.Invoke();
        }

        string WakeTitle() => string.Format(WakeTitleFormat, Progress.Sorties + 1);

        static string Outcome(RunResult last)
        {
            if (last.Won) return Won;
            if (last.Abandoned) return last.AtNestCore ? RetreatedAtNestCore : string.Format(RetreatedFormat, last.Depth);
            return last.AtNestCore ? DiedAtNestCore : string.Format(DiedFormat, last.Depth);
        }

        string WakeBody(RunResult last)
        {
            var lines = new List<string>
            {
                Outcome(last),
                string.Format(SamplesFormat, last.Samples, Progress.Samples),
            };
            int records = last.Records?.Count ?? 0;
            if (records > 0) lines.Add(string.Format(RecordsFormat, records));
            return string.Join("\n", lines);
        }

        void OpenRecords()
        {
            OpenScreen();
            records.Show(Progress.FoundRecords, CloseScreen);
        }

        void OpenArmory()
        {
            OpenScreen();
            armory.Show(Progress, OnUnlocked, CloseScreen);
        }

        // 해금은 바로 저장한다. 저장에 실패해도 수송선은 멈추지 않는다(오류를 남긴다).
        void OnUnlocked(UnlockId id)
        {
            hud.SetSamples(Progress.Samples);
            try
            {
                Store?.SaveChanges(Progress);
            }
            catch (Exception e)
            {
                Debug.LogError("해금을 저장하지 못했다: " + e.Message);
            }
        }

        // then이 있으면 이 글을 닫을 때 화면을 닫지 않고 then을 부른다(출동 안내 → 조작법).
        void OpenMessage(string heading, string body, Action then = null)
        {
            OpenScreen();
            message.Show(heading, body, then ?? CloseScreen);
        }

        void OpenScreen()
        {
            ScreenOpen = true;
            interactor.Enabled = false;
            player.SetMenuOpen(true);
        }

        void CloseScreen()
        {
            ScreenOpen = false;
            _closedFrame = Time.frameCount;
            player.SetMenuOpen(false);
        }
    }
}
