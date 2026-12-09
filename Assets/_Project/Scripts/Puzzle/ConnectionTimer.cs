using System;
using UnityEngine;

namespace LastTranslator.Puzzle
{
    /// <summary>
    /// 공명실 접속 30분 제한. 게임 안 시간이며 실제 시간과 다르다.
    /// 기본값: 실제 1초 = 게임 안 10초 → 30분이 실제 3분.
    /// </summary>
    public sealed class ConnectionTimer : MonoBehaviour
    {
        [SerializeField] float limitMinutes = 30f;
        [SerializeField] float gameSecondsPerRealSecond = 10f;
        [SerializeField] float warningAtMinutes = 25f; // 지안: "30분 넘으면 끊을게요."

        public float ElapsedGameSeconds { get; private set; }
        public bool Running { get; private set; }
        public float Normalized => Mathf.Clamp01(ElapsedGameSeconds / (limitMinutes * 60f));

        public event Action Warning;
        public event Action Expired; // 시간 초과 → 분기(refusal_count 등)는 Ink에서 처리

        bool _warned;

        public void Begin(float startMinutes = 0f)
        {
            ElapsedGameSeconds = startMinutes * 60f;
            _warned = false;
            Running = true;
        }

        public void Stop() => Running = false;

        /// <summary>HUD 표기: "12:40 / 30:00"</summary>
        public string Label =>
            $"{(int)(ElapsedGameSeconds / 60):00}:{(int)(ElapsedGameSeconds % 60):00} / {(int)limitMinutes:00}:00";

        void Update()
        {
            if (!Running) return;
            ElapsedGameSeconds += Time.deltaTime * gameSecondsPerRealSecond;

            if (!_warned && ElapsedGameSeconds >= warningAtMinutes * 60f)
            {
                _warned = true;
                Warning?.Invoke();
            }
            if (ElapsedGameSeconds >= limitMinutes * 60f)
            {
                Running = false;
                Expired?.Invoke();
            }
        }
    }
}
