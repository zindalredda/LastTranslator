using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.UI
{
    /// <summary>선택지 목록. template 버튼을 복제해 쓴다. 제한 시간이 있으면 timerText에 남은 초를 보여 준다.</summary>
    public sealed class ChoiceView : MonoBehaviour
    {
        [SerializeField] Transform container;
        [SerializeField] Button template;
        [SerializeField] TMP_Text timerText; // 선택

        readonly List<Button> _spawned = new List<Button>();

        public bool IsOpen => gameObject.activeSelf;

        void Awake() => template.gameObject.SetActive(false);

        public void SetTimer(int? secondsLeft)
        {
            if (timerText == null) return;
            timerText.gameObject.SetActive(secondsLeft.HasValue);
            if (secondsLeft.HasValue) timerText.text = secondsLeft.Value.ToString();
            if (secondsLeft.HasValue && secondsLeft.Value > 0 && secondsLeft.Value <= 5)
                Sound.AudioDirector.Play("timer_tick", 0.6f);
        }

        public void Show(IReadOnlyList<string> texts, Action<int> onChoose)
        {
            Clear();
            SetTimer(null);
            gameObject.SetActive(true);
            for (int i = 0; i < texts.Count; i++)
            {
                int index = i;
                var button = Instantiate(template, container);
                button.gameObject.SetActive(true);
                button.GetComponentInChildren<TMP_Text>().text = texts[i];
                button.onClick.AddListener(() =>
                {
                    Hide();
                    onChoose(index);
                });
                _spawned.Add(button);
            }
        }

        public void Hide()
        {
            Clear();
            SetTimer(null);
            gameObject.SetActive(false);
        }

        void Clear()
        {
            foreach (var b in _spawned) Destroy(b.gameObject);
            _spawned.Clear();
        }
    }
}
