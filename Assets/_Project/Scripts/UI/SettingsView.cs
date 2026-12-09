using System;
using System.Collections.Generic;
using LastTranslator.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.UI
{
    /// <summary>
    /// 설정 화면. GameSettings.Options마다 줄 하나("제목  ◀ 값 ▶")를 rowTemplate에서 복제해 만든다.
    /// 줄의 자식 이름: Title(TMP), Prev(Button), Value(TMP), Next(Button).
    /// 바뀐 값은 바로 저장되고 적용된다.
    /// 시작 화면에서 열었을 때만 "모든 기록 지우기"가 보인다: 세이브 슬롯 전부, 엔딩 기록, 공명어 도감을 지운다
    /// (설정은 남음). 실수로 지우지 않게 3초 안에 한 번 더 눌러야 한다.
    /// </summary>
    public sealed class SettingsView : MonoBehaviour
    {
        [SerializeField] Transform container;
        [SerializeField] RectTransform rowTemplate;
        [SerializeField] TMP_Text helpText;
        [SerializeField] Button resetButton;
        [SerializeField] Button backButton;
        [SerializeField] Button eraseButton;

        const string EraseLabel = "모든 기록 지우기";
        const string EraseConfirmLabel = "정말 지울까? 한 번 더";
        float _eraseArmedUntil = -1f;

        readonly List<(GameSettings.Option option, TMP_Text value)> _rows = new List<(GameSettings.Option, TMP_Text)>();
        Action _onBack;
        bool _built;

        public bool IsOpen => gameObject.activeSelf;

        void Awake()
        {
            rowTemplate.gameObject.SetActive(false);
            backButton.onClick.AddListener(Back);
            if (eraseButton != null) eraseButton.onClick.AddListener(Erase);
            resetButton.onClick.AddListener(() =>
            {
                GameSettings.ResetAll();
                Refresh();
            });
        }

        public void Show(Action onBack, bool allowErase = false)
        {
            _onBack = onBack;
            gameObject.SetActive(true);
            if (!_built) Build();
            helpText.text = "";
            if (eraseButton != null)
            {
                eraseButton.gameObject.SetActive(allowErase);
                _eraseArmedUntil = -1f;
                SetEraseLabel(EraseLabel);
                eraseButton.interactable = HasAnything();
            }
            Refresh();
        }

        void Update()
        {
            // 확인 시간이 지나면 버튼 글자를 되돌린다
            if (_eraseArmedUntil > 0f && Time.unscaledTime > _eraseArmedUntil)
            {
                _eraseArmedUntil = -1f;
                SetEraseLabel(EraseLabel);
                helpText.text = "";
            }
        }

        static bool HasAnything() => !Story.MetaProgress.IsEmpty || SaveSystem.LatestSlot() >= 0;

        void Erase()
        {
            if (Time.unscaledTime > _eraseArmedUntil)
            {
                _eraseArmedUntil = Time.unscaledTime + 3f;
                SetEraseLabel(EraseConfirmLabel);
                helpText.text = "<color=#E0564B>세이브 슬롯 전부(자동 저장 포함), 엔딩 기록, 공명어 도감이 지워진다. 되돌릴 수 없다. 설정은 남는다.</color>";
                return;
            }
            _eraseArmedUntil = -1f;
            SaveSystem.DeleteAll();
            Story.MetaProgress.ResetAll();
            SetEraseLabel(EraseLabel);
            eraseButton.interactable = false;
            helpText.text = "모든 기록을 지웠다. 처음부터 다시 시작한다.";
        }

        void SetEraseLabel(string text)
        {
            var label = eraseButton.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = text;
        }

        public void Hide() => gameObject.SetActive(false);

        public void Back()
        {
            Hide();
            _onBack?.Invoke();
        }

        void Build()
        {
            _built = true;
            foreach (var option in GameSettings.Options)
            {
                var o = option;
                // 창이 없는 플랫폼(안드로이드)에서는 화면 모드 줄을 뺀다
                if (o.key == GameSettings.Key.Screen && !Game.Platform.HasWindow) continue;
                var row = Instantiate(rowTemplate, container);
                row.gameObject.SetActive(true);
                row.Find("Title").GetComponent<TMP_Text>().text = o.title;
                var value = row.Find("Value").GetComponent<TMP_Text>();
                row.Find("Prev").GetComponent<Button>().onClick.AddListener(() => Step(o, -1));
                row.Find("Next").GetComponent<Button>().onClick.AddListener(() => Step(o, +1));
                _rows.Add((o, value));
            }
        }

        void Step(GameSettings.Option o, int delta)
        {
            int n = o.labels.Length;
            int next = GameSettings.Get(o.key) + delta;
            // 음량은 끝에서 멈추고, 나머지는 돌아간다
            bool volume = o.key == GameSettings.Key.Volume || o.key == GameSettings.Key.Music || o.key == GameSettings.Key.Sfx;
            next = volume ? Mathf.Clamp(next, 0, n - 1) : (next + n) % n;
            GameSettings.Set(o.key, next);
            helpText.text = o.help ?? "";
            Refresh();
        }

        void Refresh()
        {
            foreach (var (o, value) in _rows) value.text = GameSettings.Label(o.key);
        }
    }
}
