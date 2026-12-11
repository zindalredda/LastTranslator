using System;
using LastTranslator.Localization;
using System.Collections.Generic;
using LastTranslator.Story;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.UI
{
    /// <summary>
    /// 인물 기록. 만난 인물을 만난 순서대로 이름, 역할, 한 줄 소개로 보여 준다.
    /// 아직 못 만난 자리는 "? ? ?"로 남긴다. 기록은 회차를 넘어 남는다 (MetaProgress).
    /// </summary>
    public sealed class PeopleView : MonoBehaviour
    {
        [SerializeField] TMP_Text heading;
        [SerializeField] Transform container;
        [SerializeField] RectTransform cardTemplate; // 자식 Label(TMP_Text)
        [SerializeField] Button backButton;

        readonly List<GameObject> _spawned = new List<GameObject>();
        Action _onBack;

        public bool IsOpen => gameObject.activeSelf;

        void Awake()
        {
            cardTemplate.gameObject.SetActive(false);
            backButton.onClick.AddListener(Back);
        }

        public void Show(Action onBack)
        {
            _onBack = onBack;
            gameObject.SetActive(true);
            Rebuild();
        }

        public void Hide() => gameObject.SetActive(false);

        public void Back()
        {
            Hide();
            _onBack?.Invoke();
        }

        void Rebuild()
        {
            foreach (var go in _spawned) Destroy(go);
            _spawned.Clear();

            int met = 0;
            foreach (var key in MetaProgress.People)
            {
                var p = People.Find(key);
                if (p == null) continue;
                met++;
                AddCard($"<b>{p.Name}</b>  <size=75%><color=#3FD1C4>{p.Role}</color></size>\n" +
                        $"<size=80%><color=#C9CED4>{p.About}</color></size>", true);
            }
            for (int i = met; i < People.All.Length; i++)
                AddCard("<color=#6B757F><b>? ? ?</b></color>", false);

            heading.text = Loc.T("인물 기록") + $"  <size=60%><color=#3FD1C4>{met} / {People.All.Length}</color></size>";
        }

        void AddCard(string text, bool known)
        {
            var card = Instantiate(cardTemplate, container);
            card.gameObject.SetActive(true);
            var label = card.GetComponentInChildren<TMP_Text>();
            label.text = text;
            // 소개가 길어도 카드 밖으로 넘치지 않게 (넘칠 때만 글자가 줄어든다)
            label.enableAutoSizing = true;
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = Mathf.Round(label.fontSize * 0.75f);
            var bg = card.GetComponent<Image>();
            if (bg != null && !known) bg.color = new Color(bg.color.r, bg.color.g, bg.color.b, bg.color.a * 0.5f);
            _spawned.Add(card.gameObject);
        }
    }
}
