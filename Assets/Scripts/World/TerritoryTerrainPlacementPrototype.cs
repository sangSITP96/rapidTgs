using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public class TerritoryTerrainPlacementPrototype : MonoBehaviour
{
    public enum FeatureKind
    {
        Lake = 0,
        GrassClearing = 1
    }

    [Serializable]
    public struct AvoidZone
    {
        [Tooltip("Optional. If set, position is converted into Detail Map local XZ.")]
        public Transform Anchor;

        [Tooltip("Local XZ on the Detail Map (Y ignored). Used when Anchor is null.")]
        public Vector2 LocalCenterXZ;

        [Min(0f)]
        public float Radius;

        public string Label;
    }

    [Serializable]
    public struct PlacedFeature
    {
        public int TerritoryId;
        public FeatureKind Kind;
        public int AssetIndex;
        public Vector3 LocalPosition;
        public float RotationY;
        public float LocalWidth;
        public float LocalDepth;
    }

    [Header("Detail Map")]
    [Tooltip("Root of the square Detail Map. Created automatically if missing.")]
    [SerializeField] private Transform _detailMapRoot;
    [Tooltip("World-unit side length of the square Detail Map (texture 4096 is resolution only).")]
    [SerializeField, Min(1f)] private float _detailMapSize = 40f;
    [Tooltip("Metadata for future War Table link. Not used for placement bounds.")]
    [SerializeField] private int _territoryId;
    [SerializeField] private Texture2D _solidForestTexture;
    [SerializeField] private Material _forestBaseMaterialTemplate;
    [SerializeField] private bool _applyForestBase = true;

    [Header("Feature Art (Inspector lists)")]
    [SerializeField] private Texture2D[] _lakeTextures = Array.Empty<Texture2D>();
    [SerializeField] private Texture2D[] _grassClearingTextures = Array.Empty<Texture2D>();
    [Tooltip("URP transparent/cutout material (e.g. Forest/Materials/grass01). Cloned per feature.")]
    [SerializeField] private Material _featureMaterialTemplate;

    [Header("Counts")]
    [SerializeField, Min(0)] private int _lakeCount = 2;
    [SerializeField, Min(0)] private int _grassClearingCount = 3;

    [Header("Feature Size")]
    [SerializeField, Min(0.01f)] private float _lakeLocalWidth = 6f;
    [SerializeField, Min(0.01f)] private float _grassClearingLocalWidth = 5f;
    [SerializeField, Min(0.01f)] private float _aspectScale = 1f;

    [Header("Placement")]
    [SerializeField] private int _seed = 1;
    [SerializeField, Min(1)] private int _maxAttemptsPerFeature = 40;
    [SerializeField, Range(0.5f, 1f)] private float _footprintInset = 0.92f;
    [SerializeField, Range(0.4f, 1.2f)] private float _overlapRadiusScale = 0.85f;
    [HideInInspector, SerializeField] private float _featureHeightOffset = 0.02f;
    [HideInInspector, SerializeField] private float _featureSortNudge = 0.002f;
    [HideInInspector, SerializeField, Range(0.01f, 0.99f)] private float _featureAlphaCutoff = 0.35f;

    [Header("Avoid Zones")]
    [SerializeField] private AvoidZone[] _avoidZones = Array.Empty<AvoidZone>();

    [HideInInspector, SerializeField] private bool _drawGizmos = true;
    [HideInInspector, SerializeField] private bool _logResults = true;

    [SerializeField, HideInInspector] private List<PlacedFeature> _lastLayout = new();

    private Transform _featuresRoot;
    private MeshRenderer _baseRenderer;
    private Material _runtimeBaseMaterial;
    private readonly List<Material> _runtimeFeatureMaterials = new();

    public IReadOnlyList<PlacedFeature> LastLayout => _lastLayout;
    public int Seed => _seed;
    public int TerritoryId => _territoryId;
    public float DetailMapSize => _detailMapSize;

    public void SetSeed(int seed) => _seed = seed;

    public void SetTerritoryId(int territoryId) => _territoryId = territoryId;

    private void OnDestroy()
    {
        ClearAll();
    }

    [ContextMenu("Generate/Detail Map")]
    public void GenerateDetailMap()
    {
        if (!ValidateReady(out string error))
        {
            Debug.LogError($"[TerrainPlacement] {error}");
            return;
        }

        EnsureDetailMap();
        ClearFeaturesOnly();
        _lastLayout.Clear();

        if (_applyForestBase)
            ApplyForestBase();

        float half = _detailMapSize * 0.5f;
        var rng = CreateRng();

        int lakesPlaced = PlaceFeatures(
            FeatureKind.Lake,
            _lakeTextures,
            _lakeCount,
            _lakeLocalWidth,
            half,
            rng);

        int clearingsPlaced = PlaceFeatures(
            FeatureKind.GrassClearing,
            _grassClearingTextures,
            _grassClearingCount,
            _grassClearingLocalWidth,
            half,
            rng);

        if (_logResults)
        {
            Debug.Log(
                $"[TerrainPlacement] DetailMap territoryId={_territoryId} seed={_seed} size={_detailMapSize} — " +
                $"Lakes {lakesPlaced}/{_lakeCount}, Clearings {clearingsPlaced}/{_grassClearingCount}, " +
                $"layout={_lastLayout.Count}.");
        }
    }

    [ContextMenu("Clear/Detail Map Features")]
    public void ClearDetailMapFeatures()
    {
        ClearFeaturesOnly();
        _lastLayout.Clear();
        if (_logResults)
            Debug.Log($"[TerrainPlacement] Cleared Detail Map features (territoryId={_territoryId}).");
    }

    [ContextMenu("Clear/All")]
    public void ClearAll()
    {
        ClearFeaturesOnly();
        _lastLayout.Clear();
        DestroyRuntimeBaseMaterial();
        if (_logResults)
            Debug.Log("[TerrainPlacement] Cleared all Detail Map placement visuals.");
    }

    // Backward-compatible menu names from the earlier War Table prototype.
    [ContextMenu("Generate/Selected Territory")]
    private void GenerateSelectedTerritoryCompat() => GenerateDetailMap();

    [ContextMenu("Clear/Selected Territory")]
    private void ClearSelectedTerritoryCompat() => ClearDetailMapFeatures();

    private int PlaceFeatures(
        FeatureKind kind,
        Texture2D[] textures,
        int desiredCount,
        float localWidth,
        float halfMap,
        System.Random rng)
    {
        if (desiredCount <= 0)
            return 0;

        if (textures == null || textures.Length == 0)
        {
            Debug.LogWarning($"[TerrainPlacement] No textures configured for {kind}.");
            return 0;
        }

        int placed = 0;
        for (int n = 0; n < desiredCount; n++)
        {
            int assetIndex = rng.Next(0, textures.Length);
            Texture2D tex = textures[assetIndex];
            if (tex == null)
            {
                Debug.LogWarning($"[TerrainPlacement] Null texture in {kind} list at index {assetIndex}.");
                continue;
            }

            float width = localWidth;
            float depth = localWidth * GetAspectRatio(tex) * _aspectScale;
            bool success = false;

            for (int attempt = 0; attempt < _maxAttemptsPerFeature; attempt++)
            {
                float x = LerpRandom(rng, -halfMap, halfMap);
                float z = LerpRandom(rng, -halfMap, halfMap);
                float rotationY = (float)(rng.NextDouble() * 360.0);
                var localCenter = new Vector3(x, _featureHeightOffset, z);

                if (!IsFootprintInsideDetailMap(localCenter, rotationY, width, depth, halfMap))
                    continue;

                if (OverlapsAvoidZone(localCenter, width, depth))
                    continue;

                if (OverlapsExisting(localCenter, width, depth))
                    continue;

                var entry = new PlacedFeature
                {
                    TerritoryId = _territoryId,
                    Kind = kind,
                    AssetIndex = assetIndex,
                    LocalPosition = localCenter,
                    RotationY = rotationY,
                    LocalWidth = width,
                    LocalDepth = depth
                };

                SpawnFeatureVisual(entry, tex, placed);
                _lastLayout.Add(entry);
                placed++;
                success = true;
                break;
            }

            if (!success && _logResults)
            {
                Debug.LogWarning(
                    $"[TerrainPlacement] Could not place {kind} #{n + 1} after {_maxAttemptsPerFeature} attempts.");
            }
        }

        return placed;
    }

    private void SpawnFeatureVisual(PlacedFeature entry, Texture2D texture, int sortIndex)
    {
        EnsureFeaturesRoot();

        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = $"{entry.Kind}_{entry.AssetIndex}_{sortIndex}";
        go.transform.SetParent(_featuresRoot, false);

        Collider col = go.GetComponent<Collider>();
        if (col != null)
        {
            if (Application.isPlaying)
                Destroy(col);
            else
                DestroyImmediate(col);
        }

        float y = entry.LocalPosition.y + sortIndex * _featureSortNudge;
        go.transform.localPosition = new Vector3(entry.LocalPosition.x, y, entry.LocalPosition.z);
        go.transform.localRotation = Quaternion.Euler(90f, entry.RotationY, 0f);
        go.transform.localScale = new Vector3(entry.LocalWidth, entry.LocalDepth, 1f);

        var renderer = go.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        renderer.sortingOrder = 10 + sortIndex;

        Material mat = CreateFeatureMaterial(texture);
        renderer.sharedMaterial = mat;
        _runtimeFeatureMaterials.Add(mat);
    }

    private Material CreateFeatureMaterial(Texture2D texture)
    {
        Material mat;
        if (_featureMaterialTemplate != null)
            mat = new Material(_featureMaterialTemplate);
        else
            mat = CreateFallbackTransparentMaterial();

        if (mat.HasProperty("_BaseMap"))
            mat.SetTexture("_BaseMap", texture);
        if (mat.HasProperty("_MainTex"))
            mat.SetTexture("_MainTex", texture);
        mat.mainTexture = texture;

        // Prefer cutout so transparent stamp edges do not draw as milky rectangles.
        if (mat.HasProperty("_AlphaClip"))
            mat.SetFloat("_AlphaClip", 1f);
        if (mat.HasProperty("_Cutoff"))
            mat.SetFloat("_Cutoff", _featureAlphaCutoff);
        mat.EnableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (mat.HasProperty("_Surface"))
            mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_ZWrite"))
            mat.SetFloat("_ZWrite", 0f);

        mat.renderQueue = 3000;
        mat.name = $"RuntimeFeature_{texture.name}";
        return mat;
    }

    private static Material CreateFallbackTransparentMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Unlit/Transparent");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        var mat = new Material(shader);
        if (mat.HasProperty("_Surface"))
        {
            mat.SetFloat("_Surface", 1f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }

        mat.renderQueue = 3000;
        return mat;
    }

    private void EnsureDetailMap()
    {
        if (_detailMapRoot == null)
        {
            Transform existing = transform.Find("DetailMapRoot");
            if (existing != null)
                _detailMapRoot = existing;
            else
            {
                var rootGo = new GameObject("DetailMapRoot");
                rootGo.transform.SetParent(transform, false);
                _detailMapRoot = rootGo.transform;
            }
        }

        Transform baseTf = _detailMapRoot.Find("ForestBase");
        GameObject baseGo;
        if (baseTf == null)
        {
            baseGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            baseGo.name = "ForestBase";
            baseGo.transform.SetParent(_detailMapRoot, false);
            Collider col = baseGo.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying)
                    Destroy(col);
                else
                    DestroyImmediate(col);
            }
        }
        else
        {
            baseGo = baseTf.gameObject;
        }

        baseGo.transform.localPosition = Vector3.zero;
        baseGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        baseGo.transform.localScale = new Vector3(_detailMapSize, _detailMapSize, 1f);

        _baseRenderer = baseGo.GetComponent<MeshRenderer>();
        _baseRenderer.shadowCastingMode = ShadowCastingMode.Off;
        _baseRenderer.receiveShadows = false;
        _baseRenderer.sortingOrder = 0;
    }

    private void ApplyForestBase()
    {
        EnsureDetailMap();
        if (_baseRenderer == null)
            return;

        DestroyRuntimeBaseMaterial();

        Material mat;
        if (_forestBaseMaterialTemplate != null)
            mat = new Material(_forestBaseMaterialTemplate);
        else
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Unlit/Texture");
            mat = new Material(shader);
        }

        if (_solidForestTexture != null)
        {
            if (mat.HasProperty("_BaseMap"))
                mat.SetTexture("_BaseMap", _solidForestTexture);
            if (mat.HasProperty("_MainTex"))
                mat.SetTexture("_MainTex", _solidForestTexture);
            mat.mainTexture = _solidForestTexture;
        }

        mat.name = "RuntimeForestBase";
        mat.renderQueue = 2000;
        _runtimeBaseMaterial = mat;
        _baseRenderer.sharedMaterial = mat;
    }

    private bool IsFootprintInsideDetailMap(
        Vector3 localCenter,
        float rotationY,
        float width,
        float depth,
        float halfMap)
    {
        float halfW = width * 0.5f * _footprintInset;
        float halfD = depth * 0.5f * _footprintInset;
        float rad = rotationY * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);

        float[] localX = { 0f, -halfW, halfW, halfW, -halfW };
        float[] localZ = { 0f, -halfD, -halfD, halfD, halfD };

        for (int i = 0; i < localX.Length; i++)
        {
            float lx = localX[i];
            float lz = localZ[i];
            float x = localCenter.x + lx * cos - lz * sin;
            float z = localCenter.z + lx * sin + lz * cos;
            if (x < -halfMap || x > halfMap || z < -halfMap || z > halfMap)
                return false;
        }

        return true;
    }

    private bool OverlapsAvoidZone(Vector3 localCenter, float width, float depth)
    {
        if (_avoidZones == null || _avoidZones.Length == 0)
            return false;

        float stampRadius = 0.5f * Mathf.Max(width, depth) * _overlapRadiusScale;
        for (int i = 0; i < _avoidZones.Length; i++)
        {
            AvoidZone zone = _avoidZones[i];
            if (zone.Radius <= 0f)
                continue;

            Vector2 zoneCenter = GetAvoidZoneLocalCenter(zone);
            float dx = localCenter.x - zoneCenter.x;
            float dz = localCenter.z - zoneCenter.y;
            float minDist = zone.Radius + stampRadius;
            if (dx * dx + dz * dz < minDist * minDist)
                return true;
        }

        return false;
    }

    private Vector2 GetAvoidZoneLocalCenter(AvoidZone zone)
    {
        if (zone.Anchor != null && _detailMapRoot != null)
        {
            Vector3 local = _detailMapRoot.InverseTransformPoint(zone.Anchor.position);
            return new Vector2(local.x, local.z);
        }

        return zone.LocalCenterXZ;
    }

    private bool OverlapsExisting(Vector3 localCenter, float width, float depth)
    {
        float radius = 0.5f * Mathf.Max(width, depth) * _overlapRadiusScale;

        for (int i = 0; i < _lastLayout.Count; i++)
        {
            PlacedFeature other = _lastLayout[i];
            float otherRadius = 0.5f * Mathf.Max(other.LocalWidth, other.LocalDepth) * _overlapRadiusScale;
            float dx = localCenter.x - other.LocalPosition.x;
            float dz = localCenter.z - other.LocalPosition.z;
            float minDist = radius + otherRadius;
            if (dx * dx + dz * dz < minDist * minDist)
                return true;
        }

        return false;
    }

    private bool ValidateReady(out string error)
    {
        error = null;

        if (_detailMapSize < 1f)
        {
            error = "Detail Map Size must be >= 1.";
            return false;
        }

        if (_applyForestBase && _solidForestTexture == null && _forestBaseMaterialTemplate == null)
        {
            error = "Assign Solid Forest Texture or Forest Base Material Template.";
            return false;
        }

        if (_lakeCount > 0 && (_lakeTextures == null || _lakeTextures.Length == 0))
        {
            error = "Lake Count > 0 but Lake Textures list is empty.";
            return false;
        }

        if (_grassClearingCount > 0 &&
            (_grassClearingTextures == null || _grassClearingTextures.Length == 0))
        {
            error = "Grass Clearing Count > 0 but Grass Clearing Textures list is empty.";
            return false;
        }

        return true;
    }

    private System.Random CreateRng()
    {
        unchecked
        {
            int mixed = _seed;
            mixed = (mixed * 397) ^ _territoryId;
            mixed = (mixed * 397) ^ _lakeCount;
            mixed = (mixed * 397) ^ _grassClearingCount;
            mixed = (mixed * 397) ^ (int)(_detailMapSize * 100f);
            return new System.Random(mixed);
        }
    }

    private static float LerpRandom(System.Random rng, float a, float b)
    {
        return Mathf.Lerp(a, b, (float)rng.NextDouble());
    }

    private static float GetAspectRatio(Texture2D texture)
    {
        if (texture == null || texture.width <= 0)
            return 1f;
        return texture.height / (float)texture.width;
    }

    private void EnsureFeaturesRoot()
    {
        EnsureDetailMap();
        if (_featuresRoot != null)
            return;

        Transform existing = _detailMapRoot.Find("Features");
        if (existing != null)
        {
            _featuresRoot = existing;
            return;
        }

        var go = new GameObject("Features");
        go.transform.SetParent(_detailMapRoot, false);
        _featuresRoot = go.transform;
    }

    private void ClearFeaturesOnly()
    {
        if (_detailMapRoot != null)
        {
            Transform features = _detailMapRoot.Find("Features");
            if (features != null)
            {
                DestroyFeatureMaterialsUnder(features);
                if (Application.isPlaying)
                    Destroy(features.gameObject);
                else
                    DestroyImmediate(features.gameObject);
            }
        }

        _featuresRoot = null;
        DestroyRuntimeFeatureMaterials();
    }

    private void DestroyFeatureMaterialsUnder(Transform folder)
    {
        if (folder == null)
            return;

        MeshRenderer[] renderers = folder.GetComponentsInChildren<MeshRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Material mat = renderers[i] != null ? renderers[i].sharedMaterial : null;
            if (mat == null)
                continue;

            _runtimeFeatureMaterials.Remove(mat);
            if (Application.isPlaying)
                Destroy(mat);
            else
                DestroyImmediate(mat);
        }
    }

    private void DestroyRuntimeFeatureMaterials()
    {
        for (int i = 0; i < _runtimeFeatureMaterials.Count; i++)
        {
            if (_runtimeFeatureMaterials[i] == null)
                continue;
            if (Application.isPlaying)
                Destroy(_runtimeFeatureMaterials[i]);
            else
                DestroyImmediate(_runtimeFeatureMaterials[i]);
        }

        _runtimeFeatureMaterials.Clear();
    }

    private void DestroyRuntimeBaseMaterial()
    {
        if (_runtimeBaseMaterial == null)
            return;

        if (Application.isPlaying)
            Destroy(_runtimeBaseMaterial);
        else
            DestroyImmediate(_runtimeBaseMaterial);

        _runtimeBaseMaterial = null;
    }

    private void OnDrawGizmosSelected()
    {
        if (!_drawGizmos)
            return;

        Transform root = _detailMapRoot != null ? _detailMapRoot : transform;

        Gizmos.color = new Color(0.2f, 0.9f, 0.3f, 0.35f);
        Matrix4x4 old = Gizmos.matrix;
        Gizmos.matrix = root.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(_detailMapSize, 0.01f, _detailMapSize));

        if (_avoidZones != null)
        {
            Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.35f);
            for (int i = 0; i < _avoidZones.Length; i++)
            {
                AvoidZone zone = _avoidZones[i];
                if (zone.Radius <= 0f)
                    continue;
                Vector2 c = GetAvoidZoneLocalCenter(zone);
                Gizmos.DrawSphere(new Vector3(c.x, _featureHeightOffset, c.y), zone.Radius);
            }
        }

        if (_lastLayout != null)
        {
            Gizmos.color = new Color(0.2f, 0.7f, 1f, 0.25f);
            for (int i = 0; i < _lastLayout.Count; i++)
            {
                PlacedFeature f = _lastLayout[i];
                float r = 0.5f * Mathf.Max(f.LocalWidth, f.LocalDepth) * _overlapRadiusScale;
                Gizmos.DrawWireSphere(f.LocalPosition, r);
            }
        }

        Gizmos.matrix = old;
    }
}
