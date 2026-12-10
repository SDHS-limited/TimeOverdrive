using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class DashAfterimage : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private Color startColor;
    private float lifetime;
    private float timeLeft;

    public void Initialize(SpriteRenderer source, Color tint, float duration)
    {
        gameObject.layer = source.gameObject.layer;
        transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        transform.localScale = source.transform.lossyScale;

        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.sprite = source.sprite;
        spriteRenderer.sharedMaterial = source.sharedMaterial;
        spriteRenderer.sortingLayerID = source.sortingLayerID;
        spriteRenderer.sortingOrder = source.sortingOrder - 1;
        spriteRenderer.flipX = source.flipX;
        spriteRenderer.flipY = source.flipY;

        startColor = source.color * tint;
        spriteRenderer.color = startColor;
        lifetime = duration;
        timeLeft = duration;
    }

    private void Update()
    {
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        Color color = startColor;
        color.a *= timeLeft / lifetime;
        spriteRenderer.color = color;
    }
}
