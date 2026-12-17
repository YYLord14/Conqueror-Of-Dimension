using UnityEngine;
using TMPro;
using System.Collections.Generic;
using ConquerorOfDimension.Simulation;

public class Region : MonoBehaviour
{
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
    private TextMeshPro mapLabel;
    private Color currentBorderColor;

    public List<SettlementInstance> Settlements { get; } = new List<SettlementInstance>();

    private void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        currentBorderColor = unownedBorderColor;

        if (string.IsNullOrEmpty(regionName)) regionName = gameObject.name;
        if (string.IsNullOrEmpty(regionId)) regionId = regionName;

        RefreshMapLabel();
    }

    public void BindBorderVisuals(MeshRenderer mr, List<LineRenderer> borders, TextMeshPro label)
    {
        meshRenderer = mr;
        borderRenderers = borders ?? new List<LineRenderer>();
        mapLabel = label;

        if (meshRenderer != null && meshRenderer.material != null)
        {
            meshRenderer.material.color = Color.white;
        }
        ApplyBorderStyle(unownedBorderColor, 0.032f);
        RefreshMapLabel();
    }

    public void SetHovered(bool hovered)
    {
        if (meshRenderer == null || meshRenderer.material == null) return;
        meshRenderer.material.color = hovered ? hoverPaperTint : Color.white;
    }

    public void SetOwner(int playerID, Color playerBorderColor, bool setAsCapital = false)
    {
        isSelected = true;
        ownerPlayerID = playerID;
        isCapital = setAsCapital;
        currentBorderColor = playerBorderColor;

        if (meshRenderer != null && meshRenderer.material != null)
        {
            meshRenderer.material.color = Color.white;
        }

        ApplyBorderStyle(currentBorderColor, 0.072f);
        RefreshMapLabel();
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

        string ownerStr = ownerPlayerID >= 0 ? $"[P{ownerPlayerID + 1}]" : "";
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
