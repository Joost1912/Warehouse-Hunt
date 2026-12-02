using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using WarehouseHunt.Player;
using WarehouseHunt.World;

namespace WarehouseHunt.Interaction
{
    /// <summary>
    /// Storage items are GPU instanced and have no GameObjects. Around the player this system places
    /// pooled trigger colliders on the nearest items so they can be targeted by the interaction ray.
    /// (Object pooling: a fixed set of proxies is reused instead of creating colliders for 60 000 items.)
    /// </summary>
    public class StorageProximityColliders : MonoBehaviour
    {
        public float radius = 4.5f;
        [Range(8, 256)] public int maxProxies = 96;
        public float updateInterval = 0.2f;

        ObjectPool<StorageItemProxy> _pool;
        readonly List<StorageItemProxy> _active = new List<StorageItemProxy>();
        readonly List<(float d, StorageSegment seg, int slot)> _candidates = new List<(float, StorageSegment, int)>();
        float _timer;
        Transform _container;

        void Awake()
        {
            _container = new GameObject("StorageItemProxies").transform;
            _container.SetParent(transform, false);
            _pool = new ObjectPool<StorageItemProxy>(
                () =>
                {
                    var go = new GameObject("ItemProxy") { layer = WHLayers.Interactable };
                    go.transform.SetParent(_container, false);
                    var col = go.AddComponent<BoxCollider>();
                    col.isTrigger = true;
                    return go.AddComponent<StorageItemProxy>();
                },
                p => p.gameObject.SetActive(true),
                p => p.gameObject.SetActive(false),
                p => Destroy(p.gameObject),
                collectionCheck: false, defaultCapacity: maxProxies, maxSize: maxProxies * 2);
        }

        void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0) return;
            _timer = updateInterval;
            var player = FirstPersonController.Instance;
            if (player == null) return;
            Refresh(player.transform.position + Vector3.up * 1.2f);
        }

        void Refresh(Vector3 center)
        {
            foreach (var p in _active) _pool.Release(p);
            _active.Clear();
            _candidates.Clear();
            float r2 = radius * radius;
            var probe = new Bounds(center, Vector3.one * radius * 2f);
            foreach (var seg in StorageSegment.Active)
            {
                if (!seg.WorldBounds.Intersects(probe)) continue;
                var slots = seg.Slots;
                var local = seg.transform.InverseTransformPoint(center);
                for (int i = 0; i < slots.Count; i++)
                {
                    float d = (slots[i].localCenter - local).sqrMagnitude;
                    if (d < r2) _candidates.Add((d, seg, i));
                }
            }
            _candidates.Sort((a, b) => a.d.CompareTo(b.d));
            int n = Mathf.Min(maxProxies, _candidates.Count);
            for (int i = 0; i < n; i++)
            {
                var (_, seg, idx) = _candidates[i];
                var p = _pool.Get();
                p.Bind(seg, idx);
                _active.Add(p);
            }
        }
    }

    /// <summary>Pooled stand-in collider for one instanced storage item.</summary>
    public class StorageItemProxy : MonoBehaviour, IInteractable
    {
        public StorageSegment segment;
        public int slotIndex;
        BoxCollider _col;

        public void Bind(StorageSegment seg, int index)
        {
            segment = seg;
            slotIndex = index;
            if (_col == null) _col = GetComponent<BoxCollider>();
            var s = seg.Slots[index];
            transform.SetPositionAndRotation(seg.transform.TransformPoint(s.localCenter), seg.transform.rotation * Quaternion.Euler(0, s.yaw, 0));
            _col.size = s.size;
            _col.center = Vector3.zero;
        }

        public string GetPrompt()
        {
            if (segment == null) return null;
            var s = segment.Slots[slotIndex];
            string what = s.kind switch
            {
                SlotKind.Carton => "Karton",
                SlotKind.ArchiveBox => "Archivbox",
                SlotKind.Bin => "Kunststoffkiste",
                SlotKind.PalletLoad => "Palettenladung",
                SlotKind.Crate => "Holzkiste",
                SlotKind.Container => "Behälter",
                SlotKind.Barrel => "Fässer",
                SlotKind.Furniture => "Abgedecktes Möbelstück",
                _ => "Palette"
            };
            return $"{what}  ·  {segment.SlotLabel(s)}";
        }

        public void Interact(FirstPersonController player)
        {
            // Phase 2: open / inspect / search. For now only feedback.
            UI.GameHUD.Instance?.Toast($"{GetPrompt()} – Untersuchen folgt in Phase 2");
        }
    }
}
