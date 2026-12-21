using UnityEngine;
using TMPro;
using System.Collections.Generic;
using ConquerorOfDimension.Managers;
using ConquerorOfDimension.Simulation;

public class Region : MonoBehaviour
{
    public struct BorderSegmentBinding
    {
        public LineRenderer line;
        public int neighborRegionIndex;
    }

    [Header("Bölge Durumu")]
    public int regionIndex = -1;
    public string regionId;
    public string regionName;
    public int ownerPlayerID = -1;
    public bool isSelected = false;
    public bool isCapital = false;

    [Header("Görsel Efektler")]
    [SerializeField] private Color unownedBorderColor = new Color(0.14f, 0.14f, 0.15f, 1f);
    [SerializeField] private Color hoverPaperTint = new Color(0.91f, 0.91f, 0.87f, 1f);

    private MeshRenderer meshRenderer;
    private List<LineRenderer> borderRenderers = new List<LineRenderer>();
    private List<BorderSegmentBinding> segmentBindings = new List<BorderSegmentBinding>();
    private TextMeshPro mapLabel;
    private Color currentBorderColor;
    private bool isHovered = false;

    public bool IsHovered => isHovered;
    public List<SettlementInstance> Settlements { get; } = new List<SettlementInstance>();

    private void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        currentBorderColor = unownedBorderColor;

        if (string.IsNullOrEmpty(regionName)) regionName = gameObject.name;
        if (string.IsNullOrEmpty(regionId)) regionId = regionName;

        RefreshMapLabel();
    }

    public void BindBorderVisuals(MeshRenderer mr, List<LineRenderer> borders, TextMeshPro label, List<BorderSegmentBinding> bindings = null)
    {
        meshRenderer = mr;
        borderRenderers = borders ?? new List<LineRenderer>();
        segmentBindings = bindings ?? new List<BorderSegmentBinding>();
        mapLabel = label;

        if (meshRenderer != null && meshRenderer.material != null)
        {
            meshRenderer.material.color = GetOwnedPaperTint();
        }
        ApplyBorderStyle(unownedBorderColor, 0.032f);
        RefreshMapLabel();
        RefreshBorderVisibility();
    }

    private Color GetOwnedPaperTint()
    {
        if (ownerPlayerID < 0) return Color.white;
        return Color.Lerp(Color.white, currentBorderColor, 0.16f);
    }

    public void SetHovered(bool hovered)
    {
        isHovered = hovered;
        if (meshRenderer != null && meshRenderer.material != null)
        {
            Color baseTint = GetOwnedPaperTint();
            meshRenderer.material.color = hovered ? Color.Lerp(baseTint, hoverPaperTint, 0.55f) : baseTint;
        }
        RefreshAllRegionBorders();
    }

    public void SetOwner(int playerID, Color playerBorderColor, bool setAsCapital = false)
    {
        isSelected = true;
        ownerPlayerID = playerID;
        isCapital = setAsCapital;
        currentBorderColor = playerBorderColor;

        if (meshRenderer != null && meshRenderer.material != null)
        {
            Color baseTint = GetOwnedPaperTint();
            meshRenderer.material.color = isHovered ? Color.Lerp(baseTint, hoverPaperTint, 0.55f) : baseTint;
        }

        ApplyBorderStyle(currentBorderColor, 0.072f);
        RefreshMapLabel();
        RefreshAllRegionBorders();
    }

    public void RefreshBorderVisibility()
    {
        if (segmentBindings == null || segmentBindings.Count == 0) return;
        GamePhaseManager gpm = GamePhaseManager.Instance;

        for (int i = 0; i < segmentBindings.Count; i++)
        {
            BorderSegmentBinding b = segmentBindings[i];
            if (b.line == null) continue;

            if (b.neighborRegionIndex < 0 || ownerPlayerID < 0 || gpm == null)
            {
                b.line.enabled = true;
                continue;
            }

            Region neighbor = null;
            for (int r = 0; r < gpm.allRegions.Count; r++)
            {
                if (gpm.allRegions[r] != null && gpm.allRegions[r].regionIndex == b.neighborRegionIndex)
                {
                    neighbor = gpm.allRegions[r];
                    break;
                }
            }

            if (neighbor != null && neighbor.ownerPlayerID == ownerPlayerID)
            {
                // Aynı ülkenin 2 komşu bölgesi: normalde gizle, sadece mouse üstüne gelince göster
                b.line.enabled = isHovered || neighbor.IsHovered;
            }
            else
            {
                b.line.enabled = true;
            }
        }
    }

    private static void RefreshAllRegionBorders()
    {
        GamePhaseManager gpm = GamePhaseManager.Instance;
        if (gpm == null) return;
        for (int i = 0; i < gpm.allRegions.Count; i++)
        {
            if (gpm.allRegions[i] != null) gpm.allRegions[i].RefreshBorderVisibility();
        }
    }

    private void ApplyBorderStyle(Color borderColor, float width)
    {
        for (int i = 0; i < borderRenderers.Count; i++)
        {
            LineRenderer lr = borderRenderers[i];
            if (lr == null) continue;
            lr.startColor = borderColor;
            lr.endColor = borderColor;
            lr.startWidth = width;
            lr.endWidth = width;
        }
    }

    public void RefreshMapLabel()
    {
        if (mapLabel == null) return;

        string ownerStr = "";
        if (ownerPlayerID >= 0)
        {
            ownerStr = GamePhaseManager.Instance != null
                ? $"[{GamePhaseManager.Instance.GetPlayerDisplayName(ownerPlayerID)}]"
                : $"[P{ownerPlayerID + 1}]";
        }
        mapLabel.text = string.IsNullOrEmpty(ownerStr)
            ? regionName
            : $"{regionName}\n<size=78%>{ownerStr}</size>";

        mapLabel.color = ownerPlayerID >= 0
            ? currentBorderColor
            : new Color(0.18f, 0.18f, 0.20f, 0.88f);
    }

    public float GetDistanceTo(Region other)
    {
        if (other == null) return 0f;
        Vector3 a = meshRenderer != null ? meshRenderer.bounds.center : transform.position;
        Vector3 b = other.meshRenderer != null ? other.meshRenderer.bounds.center : other.transform.position;
        return Vector2.Distance(a, b);
    }
}
