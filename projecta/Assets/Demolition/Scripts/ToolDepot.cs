using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BombWorld
{
    public sealed class ToolDepot : MonoBehaviour
    {
        public YardCatalog catalog;
        public TMP_Text wallet, status;
        public Button back;
        public Button[] select;
        public TMP_Text[] labels, names, descriptions, stats;
        YardProgress state;
        bool leaving;

        void Start()
        {
            if (YardProgress.ActiveCatalog) catalog = YardProgress.ActiveCatalog;
            state = YardProgress.Load(catalog);
            back.onClick.AddListener(Return);
            for (int i = 0; i < select.Length; i++)
            {
                var tool = catalog.tools[i];
                names[i].text = tool.title;
                descriptions[i].text = tool.description;
                stats[i].text = $"타격  {tool.damage:0}     /     범위  {tool.radius:0.#}     /     간격  {tool.interval:0.##}초";
                select[i].onClick.AddListener(() =>
                {
                    if (state.Select(tool)) status.text = tool.title + " 장착 완료";
                    Refresh();
                });
            }
            Refresh();
        }

        void Refresh()
        {
            wallet.text = $"{state.credits:N0}  CR";
            for (int i = 0; i < select.Length; i++)
            {
                var spec = catalog.tools[i];
                bool owned = state.owned.Contains(spec.id);
                bool equipped = state.equipped == spec.id;
                select[i].interactable = !equipped && (owned || state.credits >= spec.price);
                labels[i].text = equipped ? "장착 중" : owned ? "장착" :
                    state.credits < spec.price ? $"{spec.price - state.credits} CR 부족" : $"구매  {spec.price} CR";
            }
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys != null && (keys.escapeKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame)) Return();
        }

        void Return()
        {
            if (leaving) return;
            leaving = true;
            SceneManager.LoadScene(YardProgress.YardScene);
        }
    }
}
