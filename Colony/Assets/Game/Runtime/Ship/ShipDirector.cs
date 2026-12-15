using System;
using System.Collections.Generic;
using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 수송선의 흐름: 진행을 읽고, 처음이면 출동 안내를, 판에서 돌아왔으면 깨어남 글(대원 N호, 지난 판 결과)을 보인다.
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
        [SerializeField] bool autoStart = true;           // 검사에서는 끄고 Begin을 직접 부른다

        int _closedFrame = -1;
        bool _launched;

        public SaveStore Store { get; set; }              // 해금을 저장할 곳. null이면 파일에 쓰지 않는다(검사)
        public Progress Progress { get; private set; }
        public Action LaunchAction { get; set; } = SceneFlow.LoadRun;
        public bool ScreenOpen { get; private set; }

        void Start()
        {
            if (!autoStart) return;
            Store = SaveStore.Default;
            var last = RunHandoff.LastResult;
            RunHandoff.LastResult = null;
            Begin(Store.Load(), last);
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
            else if (progress.Sorties == 0) OpenMessage(Story.BriefingTitle, Story.Briefing);
            else OpenMessage(WakeTitle(), StandBy);
        }

        void Update()
        {
            if (Progress == null) return;
            if (!ScreenOpen && !interactor.Enabled && Time.frameCount > _closedFrame) interactor.Enabled = true;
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
                Store?.Save(Progress);
            }
            catch (Exception e)
            {
                Debug.LogError("해금을 저장하지 못했다: " + e.Message);
            }
        }

        void OpenMessage(string title, string body)
        {
            OpenScreen();
            message.Show(title, body, CloseScreen);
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
