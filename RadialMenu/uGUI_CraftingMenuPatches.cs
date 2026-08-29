namespace RadialTabs;

using HarmonyLib;
using UnityEngine;

[HarmonyPatch]
public static class uGUI_CraftingMenu_Patches
{
    [HarmonyPatch(typeof(uGUI_CraftingMenu), nameof(uGUI_CraftingMenu.IsGrid))]
    [HarmonyPrefix]
    public static bool IsGridPrefix(ref bool __result)
    {
        __result = false;
        return false;
    }

    [HarmonyPatch(typeof(uGUI_CraftingMenu), nameof(uGUI_CraftingMenu.CreateIcon))]
    [HarmonyPostfix]
    public static void CreateIconPostfix(uGUI_CraftingMenu __instance, uGUI_CraftingMenu.Node node)
    {
        RadialCell radialCell = RadialCell.Create(node);
        uGUI_ItemIcon icon = node.icon;
        Vector2 vector = new(radialCell.size, radialCell.size);
        icon.SetBackgroundSize(vector);
        icon.SetActiveSize(vector);
        float num = radialCell.size * (float)Config.IconForegroundSizeMult;
        icon.SetForegroundSize(num, num, true);
        icon.SetBackgroundRadius(radialCell.size / 2f);
        icon.rectTransform.SetParent(__instance.iconsCanvas);
        icon.SetPosition(radialCell.parent.Position);
        Vector2 position = !node.isRoot
            ? node.parent is not uGUI_CraftingMenu.Node node2 || !node2.expanded ? radialCell.parent.Position : radialCell.Position
            : radialCell.Position;

        float speed = (radialCell.radius + radialCell.size) * (float)Config.AnimationSpeedMult;
        float fadeDistance = radialCell.size * (float)Config.AnimationFadeDistanceMult;
        new IconMovingAnimation(speed, fadeDistance, position).Play(node.icon);
    }

    // Overrides vanilla's grid metrics with radial ones instead of destroying/recreating the icon here: destroying on every call let UpdateIcons' frequent full-tree refreshes restart icons' fade-in faster than it could finish, leaving them stuck invisible.
    [HarmonyPatch(typeof(uGUI_CraftingMenu), nameof(uGUI_CraftingMenu.GetIconMetrics))]
    [HarmonyPostfix]
    private static void GetIconMetricsPostfix(uGUI_CraftingMenu.Node node, ref float size, ref float x, ref float y)
    {
        RadialCell radialCell = RadialCell.Create(node);
        Vector2 position = radialCell.Position;
        size = radialCell.size;
        x = position.x;
        y = position.y;

        uGUI_ItemIcon icon = node.icon;
        if (icon == null) return;

        Vector2 vector = new(radialCell.size, radialCell.size);
        icon.SetBackgroundSize(vector);
        icon.SetActiveSize(vector);
        float foregroundSize = radialCell.size * (float)Config.IconForegroundSizeMult;
        icon.SetForegroundSize(foregroundSize, foregroundSize, true);
        icon.SetBackgroundRadius(radialCell.size / 2f);
    }

    // Nautilus's hideRootCraftNodes option hides a leaf sibling's icon whenever it gets Collapse()'d, expecting vanilla's next Expand() of that level to reactivate it. Radial layout keeps every sibling visible regardless of expand state and never revisits a level just to reactivate icons, so that icon stays hidden forever. Runs after Nautilus's own Collapse postfix so this is the last word.
    [HarmonyPatch(typeof(uGUI_CraftingMenu), nameof(uGUI_CraftingMenu.Collapse))]
    [HarmonyPostfix]
    [HarmonyAfter("com.snmodding.nautilus")]
    private static void CollapsePostfix(uGUI_CraftingMenu.Node parent)
    {
        if (parent.childCount == 0 && parent.icon != null)
        {
            parent.icon.SetActive(active: true);
        }
    }

    [HarmonyPatch(typeof(uGUI_CraftingMenu), nameof(uGUI_CraftingMenu.Action))]
    [HarmonyPostfix]
    public static void ActionPostfix(uGUI_CraftingMenu __instance, uGUI_CraftingMenu.Node sender)
    {
        bool client = __instance._client != null;
        bool interactable = __instance.interactable;
        if(!client || !interactable || !__instance.ActionAvailable(sender))
        {
            if(sender.icon == null)
            {
                return;
            }
            float num = 1f + Random.Range(-0.2f, 0.2f);
            sender.icon.PunchScale(5f, 0.5f, num, 0f);
        }
    }
}