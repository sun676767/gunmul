using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BombWorld
{
    public sealed class DemolitionYard : MonoBehaviour
    {
        public YardCatalog catalog;
        public Camera view;
        public Transform tower;
        public Transform annex;
        public TMP_Text siteLabel, titleLabel, integrityLabel, walletLabel, toolLabel, targetLabel;
        public TMP_Text resultTitle, resultDetail, continueLabel;
        public TMP_Text comboLabel;
        public Image integrityBar;
        public GameObject result;
        public Button shop, next, resetButton;
        readonly List<BuildingPiece> pieces = new();
        YardProgress state;
        BreakEffects effects;
        ToolSpec tool;
        int toolLevel;
        ModularBuilding building;
        readonly HashSet<int> comboParts = new();
        int shotId, comboShot;
        float comboAt, healthUnit;
        int level, floors, removed, mainCount, mainRemoved;
        float yaw = 32, nextFire, resultAt, totalHealth, healthLeft, pitch = 18;
        bool finished, leaving;
        const float Height = 2.4f;

        void Start()
        {
            YardProgress.EnterYard(gameObject.scene.name, catalog);
            state = YardProgress.Load(catalog);
            building = tower.GetComponent<ModularBuilding>();
            if (!building) building = tower.gameObject.AddComponent<ModularBuilding>();
            if (comboLabel) comboLabel.gameObject.SetActive(false);
            level = state.site;
            tool = System.Array.Find(catalog.tools, w => w.id == state.equipped);
            toolLevel = Mathf.Max(1, state.GetToolLevel(tool.id));
            effects = gameObject.AddComponent<BreakEffects>();
            effects.Prepare(catalog);
            shop.onClick.AddListener(() => Travel("ToolDepot"));
            next.onClick.AddListener(Continue);
            if (resetButton) resetButton.onClick.AddListener(ResetGame);
            walletLabel.text = $"{state.credits:N0}  CR";
            toolLabel.text = $"{tool.title}  Lv.{toolLevel}";
            result.SetActive(false);
            if (level >= catalog.contracts.Length)
            {
                tower.gameObject.SetActive(false);
                if (annex) annex.gameObject.SetActive(false);
                level = catalog.contracts.Length - 1;
                floors = catalog.Floors(level);
                finished = true;
                siteLabel.text = "CONTRACTS COMPLETE";
                titleLabel.text = "철거 완료";
                integrityLabel.text = "0%";
                integrityBar.fillAmount = 0;
                ShowResult();
                FrameCamera();
                return;
            }
            var design = building.useStageDesign ? catalog.Design(level) : null;
            floors = design?.floors ?? catalog.startingFloors + level;
            float legacyHealth = catalog.baseHealth * (1 + level * catalog.healthGrowth);
            healthUnit = legacyHealth * (design?.toughness ?? 1);
            float previousUnit = state.savedHealthUnit > 0 ? state.savedHealthUnit : legacyHealth;
            for (int i = 0; i < state.health.Count; i++) state.health[i] *= healthUnit / previousUnit;
            state.savedHealthUnit = healthUnit;
            siteLabel.text = $"SITE {level + 1:00}/{catalog.contracts.Length:00}  •  {floors}F  {design?.grade}";
            titleLabel.text = catalog.contracts[level];
            Build();
            UpdateReadouts();
            FrameCamera();
        }

        public void ResetGame()
        {
            if (leaving) return;
            leaving = true;
            state.ResetToInitial(catalog);
            SceneManager.LoadScene(gameObject.scene.name);
        }

        void Build()
        {
            building.BeginAssembly();
            PlaceFloors(catalog, floors, Add);
            building.EndAssembly();
            mainCount = pieces.Count;
            if (annex)
                foreach (Transform child in annex)
                    if (child.TryGetComponent(out BuildingPiece p)) Register(p, -1, p.strength);
        }

        public static void PlaceFloors(YardCatalog catalog, int count, System.Action<BuildingPiece, int, Vector3, int> place)
        {
            for (int f = 0; f < count; f++)
            {
                float y = f * Height;
                for (int x = -1; x <= 1; x += 2)
                    for (int z = -1; z <= 1; z += 2)
                        place(catalog.column, f, new Vector3(x * 2.45f, y + 1.08f, z * 2.45f), 0);
                for (int side = 0; side < 4; side++)
                {
                    var rotation = Quaternion.Euler(0, side * 90, 0);
                    place(catalog.facade, f, rotation * new Vector3(0, y + 1.08f, -2.46f), side * 90);
                }
                place(catalog.slab, f, new Vector3(0, y + 2.28f, 0), 0);
            }
        }

        void Add(BuildingPiece prefab, int floor, Vector3 position, int angle)
        {
            var piece = building.Place(prefab, catalog.Design(level), floor, floors, position, angle);
            Register(piece, floor, prefab.strength);
        }

        void Register(BuildingPiece piece, int floor, float strength)
        {
            int index = pieces.Count;
            float maximum = healthUnit * strength;
            if (index >= state.health.Count) state.health.Add(maximum);
            piece.SetUp(floor, index, maximum, state.health[index]);
            pieces.Add(piece);
            if (floor >= 0) { totalHealth += maximum; healthLeft += piece.Health; }
            if (piece.Health <= 0)
            {
                piece.gameObject.SetActive(false);
                removed++;
                if (floor >= 0) mainRemoved++;
            }
        }

        void Update()
        {
            if (leaving) return;
            AnimateCombo();
            if (finished)
            {
                if (!result.activeSelf && Time.time >= resultAt) ShowResult();
                return;
            }
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed) yaw -= 72 * Time.deltaTime;
                if (keyboard.dKey.isPressed) yaw += 72 * Time.deltaTime;
                if (keyboard.tabKey.wasPressedThisFrame) { Travel("ToolDepot"); return; }
            }
            if (mouse == null) return;
            if (mouse.rightButton.isPressed)
            {
                var delta = mouse.delta.ReadValue();
                yaw += delta.x * .24f;
                pitch = Mathf.Clamp(pitch - delta.y * .15f, 8, 38);
            }
            var ray = view.ScreenPointToRay(mouse.position.ReadValue());
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject() ||
                !Physics.Raycast(ray, out var hit, view.farClipPlane, Physics.DefaultRaycastLayers) ||
                !hit.collider.TryGetComponent(out BuildingPiece piece))
            {
                targetLabel.text = "부위를 조준하세요";
                return;
            }
            string part = piece.type == PieceType.Column ? "기둥" : piece.type == PieceType.Facade ? "외벽" : "바닥판";
            string zone = piece.Floor < 0 ? "ANNEX" : $"{piece.Floor + 1}F";
            targetLabel.text = $"{zone}   {part}    {Mathf.CeilToInt(piece.Health)} / {Mathf.CeilToInt(piece.Maximum)}";
            if (mouse.leftButton.isPressed && !mouse.rightButton.isPressed && Time.time >= nextFire)
            {
                nextFire = Time.time + tool.GetInterval(toolLevel);
                Strike(piece, hit.point, hit.normal);
            }
        }

        void LateUpdate() => FrameCamera();

        void FrameCamera()
        {
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            float h = floors * Height;
            view.orthographicSize = Mathf.Max(5.4f, h * .62f + 2.35f, 6.5f / Mathf.Max(.3f, view.aspect));
            var focus = new Vector3(0, h * .44f, 0);
            view.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * (26 + h)
                + Random.insideUnitSphere * effects.Shake, rotation);
        }

        void Strike(BuildingPiece target, Vector3 point, Vector3 normal)
        {
            int shot = ++shotId;
            var direction = view.transform.forward;
            float currentRadius = tool.GetRadius(toolLevel);
            float currentDamage = tool.GetDamage(toolLevel);
            effects.Strike(point, normal, view.ViewportToWorldPoint(new Vector3(.76f, -.05f, 4)), tool, currentRadius);
            int supportCut = floors;
            int before = removed;
            foreach (var p in pieces)
            {
                if (p.Health <= 0) continue;
                float amount = currentDamage;
                if (p != target)
                {
                    if (currentRadius <= 0) continue;
                    float distance = Vector3.Distance(p.Shape.ClosestPoint(point), point);
                    if (distance >= currentRadius) continue;
                    amount *= .8f * (1 - distance / currentRadius);
                }
                supportCut = Mathf.Min(supportCut, Damage(p, amount, direction, shot, 0));
            }
            Resolve(supportCut, before, direction, shot, 0);
        }

        int Damage(BuildingPiece p, float amount, Vector3 direction, int shot, int generation)
        {
            float old = p.Health;
            p.Hit(amount);
            if (p.Floor >= 0) healthLeft -= old - p.Health;
            state.health[p.Index] = p.Health;
            if (p.Health > 0) return floors;
            Remove(p, 0, direction, shot, generation);
            if (p.Floor < 0)
            {
                if (p.type == PieceType.Column && CountColumns(-1) == 0)
                    foreach (var extra in pieces)
                        if (extra.Floor < 0 && extra.Health > 0) Remove(extra, .12f, direction, shot, generation);
                return floors;
            }
            if (p.type == PieceType.Slab) return p.Floor + 1;
            return p.type == PieceType.Column && CountColumns(p.Floor) < 2 ? p.Floor : floors;
        }

        public void FragmentHit(BuildingPiece part, float amount, Vector3 point, Vector3 direction, int shot, int generation)
        {
            if (finished || leaving || !building.debrisDamage || part.Health <= 0 || !pieces.Contains(part)) return;
            int before = removed;
            int cut = Damage(part, amount, direction, shot, generation);
            effects.Scatter(point, Vector3.one * .15f, tool.accent, 2, .09f);
            if (building.showCombos && comboLabel)
            {
                if (comboShot != shot || Time.time - comboAt > catalog.comboWindow) comboParts.Clear();
                comboShot = shot;
                if (comboParts.Add(part.Index))
                {
                    comboAt = Time.time;
                    comboLabel.text = $"CHAIN  x{comboParts.Count}";
                    comboLabel.gameObject.SetActive(true);
                }
            }
            Resolve(cut, before, direction, shot, generation);
        }

        void AnimateCombo()
        {
            if (!comboLabel || !comboLabel.gameObject.activeSelf) return;
            float age = Time.time - comboAt;
            comboLabel.rectTransform.localScale = Vector3.one * (1 + .25f * Mathf.Exp(-age * 12));
            comboLabel.alpha = Mathf.Clamp01((catalog.comboWindow - age) / .32f);
            if (age >= catalog.comboWindow) comboLabel.gameObject.SetActive(false);
        }

        void Resolve(int supportCut, int before, Vector3 direction, int shot, int generation)
        {
            if (supportCut < floors)
            {
                foreach (var p in pieces)
                    if (p.Health > 0 && p.Floor >= supportCut)
                        Remove(p, .06f + (p.Floor - supportCut) * .105f + Random.value * .09f, direction, shot, generation);
                effects.CollapseSound();
            }
            state.credits += (removed - before) * catalog.salvage;
            UpdateReadouts();
            if (mainRemoved == mainCount)
            {
                finished = true;
                resultAt = Time.time + Mathf.Max(1.2f, floors * .11f + .65f);
                state.site++;
                state.credits += catalog.Bonus(level);
                state.health.Clear();
                state.savedHealthUnit = 0;
                shop.interactable = false;
                targetLabel.text = "철거 완료";
                walletLabel.text = $"{state.credits:N0}  CR";
            }
            state.Save();
        }

        int CountColumns(int floor)
        {
            int count = 0;
            foreach (var p in pieces)
                if (p.Floor == floor && p.type == PieceType.Column && p.Health > 0) count++;
            return count;
        }

        void Remove(BuildingPiece piece, float delay, Vector3 direction, int shot, int generation)
        {
            if (piece.Floor >= 0) { healthLeft -= piece.Health; mainRemoved++; }
            state.health[piece.Index] = 0;
            piece.Release();
            removed++;
            StartCoroutine(BreakApart(piece, delay, direction, shot, generation));
        }

        IEnumerator BreakApart(BuildingPiece piece, float delay, Vector3 direction, int shot, int generation)
        {
            Vector3 size = piece.Shape is BoxCollider box ? box.size : Vector3.one;
            if (delay > 0)
            {
                yield return new WaitForSeconds(delay);
                var start = piece.transform.position;
                var spin = Random.insideUnitSphere * 85;
                for (float t = 0; t < .42f; t += Time.deltaTime)
                {
                    piece.transform.position = start + Vector3.down * (8 * t * t);
                    piece.transform.Rotate(spin * Time.deltaTime, Space.World);
                    yield return null;
                }
            }
            size = Vector3.Scale(size, piece.transform.lossyScale);
            float currentDamage = tool.GetDamage(toolLevel);
            effects.Scatter(piece.transform.position, size, piece.surface.sharedMaterial.color,
                piece.type == PieceType.Slab ? 10 : 6, piece.type == PieceType.Slab ? .43f : .29f,
                direction, Mathf.Clamp(5 + Mathf.Sqrt(currentDamage), 7, 17), shot, generation + 1, piece.transform.rotation);
            piece.gameObject.SetActive(false);
        }

        void UpdateReadouts()
        {
            float fraction = Mathf.Clamp01(healthLeft / totalHealth);
            integrityLabel.text = $"{Mathf.RoundToInt(fraction * 100)}%";
            integrityBar.fillAmount = fraction;
            walletLabel.text = $"{state.credits:N0}  CR";
        }

        void ShowResult()
        {
            bool last = state.site >= catalog.contracts.Length;
            resultTitle.text = last ? "모든 현장 철거 완료" : "현장 철거 완료";
            resultDetail.text = last ? $"전체 계약 완료   /   보유 {state.credits:N0} CR"
                : $"완료 보너스  +{catalog.Bonus(level)} CR     /     다음 현장  {catalog.Floors(state.site)}층";
            continueLabel.text = last ? "새 계약 시작" : "다음 건물";
            result.SetActive(true);
            shop.interactable = true;
        }

        void Continue()
        {
            if (state.site >= catalog.contracts.Length)
            {
                state.site = 0;
                state.health.Clear();
                state.Save();
            }
            Travel(YardProgress.YardScene);
        }

        void Travel(string scene)
        {
            if (leaving) return;
            leaving = true;
            state.Save();
            SceneManager.LoadScene(scene);
        }
    }
}
