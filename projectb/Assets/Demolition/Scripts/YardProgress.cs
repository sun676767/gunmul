using System;
using System.Collections.Generic;
using UnityEngine;

namespace BombWorld
{
    [Serializable]
    public sealed class YardProgress
    {
        public static string YardScene { get; private set; } = "DemolitionYard";
        public static YardCatalog ActiveCatalog { get; private set; }
        static string SaveKey => YardScene == "DemolitionYard" ? "BombWorld.Yard.v1" : "BombWorld.Practice." + YardScene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRoute() => EnterYard("DemolitionYard", null);

        public static void EnterYard(string scene, YardCatalog catalog)
        {
            YardScene = scene;
            ActiveCatalog = catalog;
        }

        [Serializable]
        public struct ToolLevelEntry
        {
            public string id;
            public int level;
        }

        public float savedHealthUnit;
        public int site, credits;
        public string equipped;
        public List<string> owned = new();
        public List<ToolLevelEntry> toolLevels = new();
        // Positions in this array match the floor-by-floor prefab spawn order.
        public List<float> health = new();

        public int GetToolLevel(ToolSpec tool)
        {
            if (tool == null) return 1;
            return GetToolLevel(tool.id, tool.Level);
        }

        public int GetToolLevel(string toolId, int defaultLevel = 1)
        {
            if (toolLevels != null)
            {
                for (int i = 0; i < toolLevels.Count; i++)
                {
                    if (toolLevels[i].id == toolId)
                        return Mathf.Max(1, toolLevels[i].level);
                }
            }
            return Mathf.Max(1, defaultLevel);
        }

        public void SetToolLevel(string toolId, int level)
        {
            toolLevels ??= new List<ToolLevelEntry>();
            int clamped = Mathf.Max(1, level);
            for (int i = 0; i < toolLevels.Count; i++)
            {
                if (toolLevels[i].id == toolId)
                {
                    toolLevels[i] = new ToolLevelEntry { id = toolId, level = clamped };
                    return;
                }
            }
            toolLevels.Add(new ToolLevelEntry { id = toolId, level = clamped });
        }

        public static YardProgress Load(YardCatalog catalog)
        {
            YardProgress state = null;
            if (PlayerPrefs.HasKey(SaveKey))
            {
                try { state = JsonUtility.FromJson<YardProgress>(PlayerPrefs.GetString(SaveKey)); }
                catch (ArgumentException) { Debug.LogWarning("Could not read the demolition save."); }
            }
            state ??= new YardProgress();
            state.owned ??= new List<string>();
            state.toolLevels ??= new List<ToolLevelEntry>();
            state.health ??= new List<float>();

            if (catalog != null)
            {
                state.site = Mathf.Clamp(state.site, 0, catalog.contracts.Length);
                var starter = catalog.tools[0];
                if (!state.owned.Contains(starter.id))
                {
                    state.owned.Add(starter.id);
                    state.SetToolLevel(starter.id, starter.Level);
                }
                if (!state.owned.Contains(state.equipped) || Array.Find(catalog.tools, x => x.id == state.equipped) == null)
                    state.equipped = starter.id;

                foreach (var id in state.owned)
                {
                    var spec = Array.Find(catalog.tools, x => x.id == id);
                    if (spec != null && state.GetToolLevel(id, 0) == 0)
                        state.SetToolLevel(id, spec.Level);
                }
            }
            return state;
        }

        public bool Select(ToolSpec tool)
        {
            return UpgradeAndEquip(tool);
        }

        public bool UpgradeAndEquip(ToolSpec tool)
        {
            if (tool == null) return false;

            bool isOwned = owned.Contains(tool.id);
            int currentLevel = GetToolLevel(tool.id, tool.Level);
            int targetLevel = isOwned ? currentLevel + 1 : currentLevel;
            int cost = tool.GetPrice(targetLevel);

            if (credits < cost) return false;

            credits -= cost;
            if (!isOwned)
            {
                owned.Add(tool.id);
            }
            SetToolLevel(tool.id, targetLevel);
            equipped = tool.id;
            Save();
            return true;
        }

        public void ResetToInitial(YardCatalog catalog)
        {
            PlayerPrefs.DeleteKey(SaveKey);
            savedHealthUnit = 0f;
            site = 0;
            credits = 0;
            owned = new List<string>();
            toolLevels = new List<ToolLevelEntry>();
            health = new List<float>();

            if (catalog != null && catalog.tools != null && catalog.tools.Length > 0)
            {
                var starter = catalog.tools[0];
                owned.Add(starter.id);
                SetToolLevel(starter.id, starter.Level);
                equipped = starter.id;
            }
            else
            {
                equipped = string.Empty;
            }

            Save();
        }

        public static void ResetProgressButton()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }

        public void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
