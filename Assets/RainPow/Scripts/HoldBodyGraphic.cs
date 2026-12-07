using UnityEngine;
using UnityEngine.UI;

// Dibuja el cuerpo de una nota larga como un trapecio entre la cabeza y el final.
// Se pone en el hijo "Body" del prefab, en lugar del componente Image.
[RequireComponent(typeof(CanvasRenderer))]
public class HoldBodyGraphic : MaskableGraphic
{
    Vector2 tailOffset;    // posición del final respecto a la cabeza (espacio local de la nota)
    float headHalfWidth;
    float tailHalfWidth;

    public override bool Raycast(Vector2 sp, Camera eventCamera) { return false; }

    public void SetShape(Vector2 tailOffset, float headHalfWidth, float tailHalfWidth)
    {
        if (this.tailOffset == tailOffset &&
            Mathf.Approximately(this.headHalfWidth, headHalfWidth) &&
            Mathf.Approximately(this.tailHalfWidth, tailHalfWidth))
            return;

        this.tailOffset = tailOffset;
        this.headHalfWidth = headHalfWidth;
        this.tailHalfWidth = tailHalfWidth;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        UIVertex v = UIVertex.simpleVert;
        v.color = color;

        v.position = new Vector2(-headHalfWidth, 0f);
        vh.AddVert(v);
        v.position = new Vector2(headHalfWidth, 0f);
        vh.AddVert(v);
        v.position = tailOffset + new Vector2(tailHalfWidth, 0f);
        vh.AddVert(v);
        v.position = tailOffset + new Vector2(-tailHalfWidth, 0f);
        vh.AddVert(v);

        vh.AddTriangle(0, 2, 1);
        vh.AddTriangle(0, 3, 2);
    }
}