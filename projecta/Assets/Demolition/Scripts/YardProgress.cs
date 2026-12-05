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
        public float savedHealthUnit;
        public int site, credits;
        public string equipped;
        public List<string> owned = new();
        // Positions in this array match the floor-by-floor prefab spawn order.
        public List<float> health = new();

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
            state.health ??= new List<float>();
            state.site = Mathf.Clamp(state.site, 0, catalog.contracts.Length);
            var starter = catalog.tools[0].id;
            if (!state.owned.Contains(starter)) state.owned.Add(starter);
            if (!state.owned.Contains(state.equipped) || Array.Find(catalog.tools, x => x.id == state.equipped) == null)
                state.equipped = starter;
            return state;
        }

        public bool Select(ToolSpec tool)
        {
            if (!owned.Contains(tool.id))
            {
                if (credits < tool.price) return false;
                credits -= tool.price;
                owned.Add(tool.id);
            }
            equipped = tool.id;
            Save();
            return true;
        }

        public void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
