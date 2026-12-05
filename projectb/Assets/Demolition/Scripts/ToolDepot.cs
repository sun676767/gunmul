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
                int index = i;
                var tool = catalog.tools[index];
                select[index].onClick.AddListener(() =>
                {
                    bool wasOwned = state.owned.Contains(tool.id);
                    if (state.UpgradeAndEquip(tool))
                    {
                        int newLevel = state.GetToolLevel(tool.id, tool.Level);
                        status.text = wasOwned
                            ? $"{tool.title} Lv.{newLevel} 레벨업 및 장착 완료"
                            : $"{tool.title} Lv.{newLevel} 구매 및 장착 완료";
                    }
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
                int currentLevel = state.GetToolLevel(spec.id, spec.Level);
                int nextLevel = owned ? currentLevel + 1 : currentLevel;
                int cost = spec.GetPrice(nextLevel);

                names[i].text = owned
                    ? $"{spec.title}  Lv.{currentLevel}" + (equipped ? " [장착중]" : "")
                    : $"{spec.title}  (Lv.{currentLevel})";
                descriptions[i].text = spec.description;

                if (owned)
                {
                    stats[i].text =
                        $"타격 {spec.GetDamage(currentLevel):0}→{spec.GetDamage(nextLevel):0}  /  " +
                        $"범위 {spec.GetRadius(currentLevel):0.#}→{spec.GetRadius(nextLevel):0.#}  /  " +
                        $"간격 {spec.GetInterval(currentLevel):0.##}→{spec.GetInterval(nextLevel):0.##}초";
                }
                else
                {
                    stats[i].text =
                        $"타격 {spec.GetDamage(currentLevel):0}  /  " +
                        $"범위 {spec.GetRadius(currentLevel):0.#}  /  " +
                        $"간격 {spec.GetInterval(currentLevel):0.##}초";
                }

                select[i].interactable = state.credits >= cost;

                if (state.credits < cost)
                {
                    labels[i].text = $"{cost - state.credits:N0} CR 부족";
                }
                else if (owned)
                {
                    labels[i].text = $"Lv.{nextLevel} 레벨업  ({cost:N0} CR)";
                }
                else
                {
                    labels[i].text = $"구매 및 장착  ({cost:N0} CR)";
                }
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
