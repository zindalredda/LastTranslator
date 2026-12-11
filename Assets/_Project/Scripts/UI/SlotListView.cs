using System;
using LastTranslator.Localization;
using System.Collections.Generic;
using LastTranslator.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastTranslator.UI
{
    /// <summary>
    /// 저장/불러오기 슬롯 목록. 슬롯 0은 자동 저장이라 저장 모드에서는 고를 수 없다.
    /// 저장 모드에서 이미 찬 슬롯은 한 번 더 눌러야 덮어쓴다.
    /// 자아가 위험 구간일 때 저장한 슬롯은 이름이 "해원" 대신 "여기"로 나온다 (그래픽 초안 4번).
    /// </summary>
    public sealed class SlotListView : MonoBehaviour
    {
        public enum Mode { Save, Load }

        [SerializeField] TMP_Text heading;
        [SerializeField] Transform container;
        [SerializeField] Button template;
        [SerializeField] Button backButton;

        readonly List<Button> _spawned = new List<Button>();
        Mode _mode;
        Func<int, bool> _onPick;
        Action _onBack;
        int _confirmSlot = -1;

        public bool IsOpen => gameObject.activeSelf;

        void Awake()
        {
            template.gameObject.SetActive(false);
            backButton.onClick.AddListener(Back);
        }

        /// <summary>onPick이 true를 돌려주면 목록을 닫지 않고 새로 그린다(저장 후 결과 표시용).</summary>
        public void Show(Mode mode, Func<int, bool> onPick, Action onBack)
        {
            _mode = mode;
            _onPick = onPick;
            _onBack = onBack;
            _confirmSlot = -1;
            gameObject.SetActive(true);
            heading.text = mode == Mode.Save ? "저장하기" : "불러오기";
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
            foreach (var b in _spawned) Destroy(b.gameObject);
            _spawned.Clear();

            for (int slot = 0; slot < SaveSystem.SlotCount; slot++)
            {
                int s = slot;
                var info = SaveSystem.Read(slot);
                var button = Instantiate(template, container);
                button.gameObject.SetActive(true);
                button.GetComponentInChildren<TMP_Text>().text = Describe(slot, info);

                bool usable = _mode == Mode.Load ? info != null : slot != SaveSystem.AutoSlot;
                button.interactable = usable;
                button.onClick.AddListener(() => Pick(s, info != null));
                _spawned.Add(button);
            }
        }

        void Pick(int slot, bool occupied)
        {
            if (_mode == Mode.Save && occupied && _confirmSlot != slot)
            {
                _confirmSlot = slot;
                _spawned[slot].GetComponentInChildren<TMP_Text>().text =
                    "<color=#E8C15A>" + Loc.F("한 번 더 누르면 슬롯 {0}에 덮어씁니다.", slot) + "</color>";
                return;
            }
            _confirmSlot = -1;
            bool stay = _onPick != null && _onPick(slot);
            if (stay) Rebuild();
            else Hide();
        }

        string Describe(int slot, SaveSystem.SaveFile f)
        {
            string label = slot == SaveSystem.AutoSlot ? Loc.T("자동 저장") : Loc.F("슬롯 {0}", slot);
            if (f == null) return $"<color=#8A949E>{label}   ─   {Loc.T("비어 있음")}</color>";

            string place = Loc.T(ScreenFx.LocationName(f.scene));
            string owner = f.OwnerName == "여기" ? "<color=#3FD1C4>" + Loc.T("여기") + "</color>" : Loc.T(f.OwnerName);
            string line = Loc.T(f.line ?? "");
            if (line.Length > 38) line = line.Substring(0, 38) + "…";
            if (!string.IsNullOrEmpty(f.speaker)) line = $"{Loc.T(f.speaker)}: {line}";
            return $"{label}   <b>{owner}</b>   {Loc.F("{0}장", f.chapter)}{(place.Length > 0 ? " · " + place : "")}" +
                   $"   <color=#8A949E><size=80%>{f.savedAt}</size></color>\n" +
                   $"<size=80%><color=#8A949E>{line}</color></size>";
        }
    }
}
