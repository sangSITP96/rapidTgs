using System;
using System.Collections.Generic;
using System.Text;
using Game.Persistence;
using Game.Troops;
using UnityEngine;

namespace Game.Army
{
    public sealed class ColonyArmyRegistry : MonoBehaviour
    {
        [Serializable]
        public sealed class ArmySlot
        {
            public CardinalDirection direction;
            public Vector3 spawnOffset = Vector3.zero;
            public Color placeholderColor = Color.white;
            [NonSerialized] public TroopUnit army;
            [NonSerialized] public GameObject placeholder;
        }
        [SerializeField] private Transform mapAnchor;
        [SerializeField] private float placeholderScale = 8f;
        [SerializeField] private float placeholderY = 2f;
        [SerializeField] private ArmySlot[] slots =
        {
            new ArmySlot
            {
                direction = CardinalDirection.North,
                spawnOffset = new Vector3(0f, 0f, 120f),
                placeholderColor = new Color(0.3f, 0.55f, 1f)
            },
            new ArmySlot
            {
                direction = CardinalDirection.South,
                spawnOffset = new Vector3(0f, 0f, -120f),
                placeholderColor = new Color(1f, 0.45f, 0.3f)
            },
            new ArmySlot
            {
                direction = CardinalDirection.East,
                spawnOffset = new Vector3(120f, 0f, 0f),
                placeholderColor = new Color(0.35f, 0.85f, 0.4f)
            },
            new ArmySlot
            {
                direction = CardinalDirection.West,
                spawnOffset = new Vector3(-120f, 0f, 0f),
                placeholderColor = new Color(0.95f, 0.85f, 0.25f)
            },
        };

        private bool _dataReady;
        private bool _placeholdersSpawned;

        public IReadOnlyList<ArmySlot> Slots => slots;
        public bool PlaceholdersSpawned => _placeholdersSpawned;

        public event Action Changed;

        public void EnsureArmies()
        {
            EnsureSlotArray();
            if (_dataReady)
                return;

            for (int i = 0; i < slots.Length; i++)
            {
                ArmySlot slot = slots[i];
                if (slot == null)
                    continue;
                if (slot.army == null)
                    slot.army = new TroopUnit(TroopUnitType.Army, $"Army {slot.direction}");
            }

            _dataReady = true;
            Changed?.Invoke();
        }

        public TroopUnit GetArmy(CardinalDirection direction)
        {
            EnsureArmies();
            ArmySlot slot = FindSlot(direction);
            return slot != null ? slot.army : null;
        }

        public ArmySlot FindSlot(CardinalDirection direction)
        {
            EnsureSlotArray();
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && slots[i].direction == direction)
                    return slots[i];
            }

            return null;
        }

        public bool TryAttachBrigade(CardinalDirection direction, TroopUnit brigade, out string error)
        {
            EnsureArmies();
            if (brigade == null)
            {
                error = "brigade is null";
                return false;
            }

            if (brigade.UnitType != TroopUnitType.Brigade)
            {
                error = $"Expected Brigade, got {brigade.UnitType}.";
                return false;
            }

            TroopUnit army = GetArmy(direction);
            if (army == null)
            {
                error = $"No Army for {direction}.";
                return false;
            }

            if (!army.TryAddChild(brigade, out error))
                return false;

            Changed?.Invoke();
            return true;
        }
        public void SpawnPlaceholders()
        {
            EnsureArmies();
            Transform anchor = mapAnchor != null ? mapAnchor : transform;
            Vector3 origin = anchor.position;

            for (int i = 0; i < slots.Length; i++)
            {
                ArmySlot slot = slots[i];
                if (slot == null)
                    continue;

                if (slot.placeholder != null)
                {
                    slot.placeholder.SetActive(true);
                    continue;
                }

                Vector3 pos = origin + slot.spawnOffset;
                pos.y = origin.y + placeholderY;

                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = $"ArmyPlaceholder_{slot.direction}";
                cube.transform.SetParent(transform, true);
                cube.transform.position = pos;
                cube.transform.localScale = Vector3.one * Mathf.Max(1f, placeholderScale);

                var renderer = cube.GetComponent<Renderer>();
                if (renderer != null)
                {
                    var block = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(block);
                    block.SetColor("_BaseColor", slot.placeholderColor);
                    block.SetColor("_Color", slot.placeholderColor);
                    renderer.SetPropertyBlock(block);
                    if (renderer.sharedMaterial != null)
                    {
                        renderer.material.color = slot.placeholderColor;
                    }
                }
                var label = new GameObject("Label");
                label.transform.SetParent(cube.transform, false);
                label.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                var text = label.AddComponent<TextMesh>();
                text.text = slot.direction.ToString();
                text.anchor = TextAnchor.MiddleCenter;
                text.alignment = TextAlignment.Center;
                text.characterSize = 0.35f;
                text.fontSize = 48;
                text.color = Color.white;

                slot.placeholder = cube;
            }

            _placeholdersSpawned = true;
            Changed?.Invoke();
            Debug.Log("[ColonyArmy] Spawned 4 Army placeholders (N/S/E/W).");
        }

        public void DespawnPlaceholders()
        {
            EnsureSlotArray();
            for (int i = 0; i < slots.Length; i++)
            {
                ArmySlot slot = slots[i];
                if (slot == null || slot.placeholder == null)
                    continue;
                Destroy(slot.placeholder);
                slot.placeholder = null;
            }

            _placeholdersSpawned = false;
            Changed?.Invoke();
        }

        public string FormatAllHierarchies()
        {
            EnsureArmies();
            var sb = new StringBuilder();
            for (int i = 0; i < slots.Length; i++)
            {
                ArmySlot slot = slots[i];
                if (slot == null || slot.army == null)
                    continue;
                sb.AppendLine($"=== {slot.direction} ===");
                sb.Append(slot.army.FormatHierarchy());
                sb.AppendLine();
            }

            return sb.ToString();
        }
        public void RestoreFromAssignments(
            IReadOnlyList<DirectionalArmySaveEntry> entries,
            Func<string, TroopUnit> resolveBrigadeByName)
        {
            EnsureSlotArray();
            _dataReady = false;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null)
                {
                    slots[i].army = null;
                }
            }

            EnsureArmies();

            if (entries == null || resolveBrigadeByName == null)
            {
                Changed?.Invoke();
                return;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                DirectionalArmySaveEntry entry = entries[i];
                if (entry == null)
                    continue;

                var direction = (CardinalDirection)entry.direction;
                TroopUnit army = GetArmy(direction);
                if (army == null)
                    continue;

                if (entry.brigadeNames == null)
                    continue;

                for (int b = 0; b < entry.brigadeNames.Count; b++)
                {
                    string name = entry.brigadeNames[b];
                    TroopUnit brigade = resolveBrigadeByName(name);
                    if (brigade == null || brigade.UnitType != TroopUnitType.Brigade)
                        continue;

                    if (army.Children != null)
                    {
                        bool already = false;
                        for (int c = 0; c < army.ChildCount; c++)
                        {
                            if (army.Children[c] == brigade)
                            {
                                already = true;
                                break;
                            }
                        }

                        if (already)
                            continue;
                    }

                    if (!army.TryAddChild(brigade, out string error))
                        Debug.LogWarning($"[ColonyArmy] Restore attach failed: {error}");
                }
            }

            Changed?.Invoke();
        }

        public void CaptureAssignments(List<DirectionalArmySaveEntry> destination)
        {
            EnsureArmies();
            if (destination == null)
                return;

            destination.Clear();
            for (int i = 0; i < slots.Length; i++)
            {
                ArmySlot slot = slots[i];
                if (slot == null || slot.army == null)
                    continue;

                var entry = new DirectionalArmySaveEntry
                {
                    direction = (int)slot.direction,
                    brigadeNames = new List<string>()
                };

                for (int c = 0; c < slot.army.ChildCount; c++)
                {
                    TroopUnit child = slot.army.Children[c];
                    if (child != null && child.UnitType == TroopUnitType.Brigade)
                        entry.brigadeNames.Add(child.Name);
                }

                destination.Add(entry);
            }
        }

        private void EnsureSlotArray()
        {
            if (slots != null && slots.Length == 4)
                return;

            slots = new[]
            {
                new ArmySlot { direction = CardinalDirection.North, spawnOffset = new Vector3(0, 0, 120), placeholderColor = new Color(0.3f, 0.55f, 1f) },
                new ArmySlot { direction = CardinalDirection.South, spawnOffset = new Vector3(0, 0, -120), placeholderColor = new Color(1f, 0.45f, 0.3f) },
                new ArmySlot { direction = CardinalDirection.East, spawnOffset = new Vector3(120, 0, 0), placeholderColor = new Color(0.35f, 0.85f, 0.4f) },
                new ArmySlot { direction = CardinalDirection.West, spawnOffset = new Vector3(-120, 0, 0), placeholderColor = new Color(0.95f, 0.85f, 0.25f) },
            };
        }
    }
}
