using Game;
using UnityEngine;

public abstract class PlantasonInteractable : MonoBehaviour
{
    protected PlantasonGame game;
    public string Prompt { get; protected set; }
    public Vector2Int GridCell { get; protected set; }

    public virtual void Initialize(PlantasonGame owner, Vector2Int cell, string prompt)
    {
        game = owner;
        GridCell = cell;
        Prompt = prompt;
        game.RegisterInteractable(this);
    }

    protected virtual void LateUpdate()
    {
        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
            spriteRenderer.sortingOrder = 20 - Mathf.RoundToInt(transform.position.y * 10f);
    }

    public abstract void Interact();
}
