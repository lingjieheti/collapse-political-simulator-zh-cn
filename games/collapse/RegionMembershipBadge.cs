using UnityEngine;

internal static partial class SaveNameLayout
{
    // A domestic district hides the flag before the badges are first created.
    // A fresh child follows the flag when it reappears without inheriting its hidden state or collider.
    public static SpriteRenderer CreateRegionMembershipBadge(
        SpriteRenderer flag, Sprite sprite, bool isSsg, float offset, string name)
    {
        var badge = new GameObject(name);
        badge.layer = flag.gameObject.layer;
        badge.transform.SetParent(flag.transform, false);
        badge.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
        badge.transform.localPosition = new Vector3(offset, 0.62f, -1f);
        var art = badge.AddComponent<SpriteRenderer>();
        art.sharedMaterial = flag.sharedMaterial;
        art.sortingLayerID = flag.sortingLayerID;
        art.sortingOrder = flag.sortingOrder + 5;
        art.sprite = sprite;
        art.enabled = false;
        badge.AddComponent<BoxCollider2D>().enabled = false;
        badge.AddComponent<MembershipBadgeHover>().isSSG = isSsg;
        return art;
    }
}
