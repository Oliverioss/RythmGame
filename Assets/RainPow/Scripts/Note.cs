using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Note : MonoBehaviour
{
    [HideInInspector] public float assignedTime; // cuándo hay que pulsarla
    [HideInInspector] public float endTime; // cuándo hay que soltarla (igual a assignedTime si es normal)
    [HideInInspector] public bool isHeld; // lo pone Lane al agarrarla
    public RectTransform body; // La parte del medio de las notas largas
    public RectTransform tail; // La nota final de las notas largas
    [Range(0.1f, 1f)] public float bodyWidth = 0.7f;
    [Range(0.1f, 1.5f)] public float tailScale = 0.8f;
    [Range(0f, 1f)] public float heldBodyAlpha = 1f; // Cambia la opacidad del cuerpo cuando se pulsa
    [Range(0.02f, 1f)] public float spawnScale = 0.15f; // A lo lejos, se ve más pequeña
    [Range(0f, 1f)] public float missedAlpha = 0.35f; // Cuando se falla hace como que no se vea tan nítida, como en bandori
    RectTransform rectTransform;
    Graphic bodyGraphic;
    HoldTaperEffect taperEffect;
    Vector2 baseSize;
    bool isHold;
    bool missed;
    bool heldApplied;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();

        if (body == null)
        {
            Transform bodyTransform = transform.Find("Body");
            if (bodyTransform != null) body = bodyTransform as RectTransform;
        }

        if (tail == null)
        {
            Transform tailTransform = transform.Find("Tail");
            if (tailTransform != null) tail = tailTransform as RectTransform;
        }

        if (body != null)
        {
            bodyGraphic = body.GetComponent<Graphic>();
            taperEffect = body.GetComponent<HoldTaperEffect>();
            if (taperEffect == null) taperEffect = body.gameObject.AddComponent<HoldTaperEffect>();
        }
    }

    void Start()
    {
        baseSize = rectTransform.sizeDelta;
        isHold = endTime > assignedTime; // Si termina mas tarde es que es una nota larga

        bool validTail = false;

        if (tail != null)
        {
            if (tail != rectTransform && tail != body)
            {
                validTail = true;
            }
        }
        if (body != null) // Por si no es not larga
        {
            body.gameObject.SetActive(isHold);
            // Todo centrado
            body.anchorMin = new Vector2(0.5f, 0.5f);
            body.anchorMax = new Vector2(0.5f, 0.5f);
            body.pivot = new Vector2(0.5f, 0f);
        }

        if (validTail)
        {
            tail.gameObject.SetActive(isHold);
            tail.anchorMin = new Vector2(0.5f, 0.5f);
            tail.anchorMax = new Vector2(0.5f, 0.5f);
            tail.pivot = new Vector2(0.5f, 0.5f);
        }

        Update();
    }

    void Update()
    {
        SongManager songManager = SongManager.instance;
        if (songManager == null) return;

        float songTime = (float)SongManager.GetAudioSourceTime();
        float noteDuration = songManager.getNoteTime();

        Transform parentTransform = rectTransform.parent;
        if (parentTransform == null) return;

        GetLaneEndpointsWorld(songManager,parentTransform,out Vector3 tapWorldPosition,out Vector3 vanishingPointWorldPosition,out float spawnDistance);

        float FractionAt(float targetTime) => (targetTime - songTime) / noteDuration * spawnDistance;
        Vector3 PositionAt(float fraction) => Vector3.LerpUnclamped(tapWorldPosition, vanishingPointWorldPosition, fraction);
        float ScaleAt(float fraction) => Mathf.Max(0.02f, Mathf.Lerp(1f, spawnScale, fraction / Mathf.Max(0.01f, spawnDistance)));

        float headFraction;
        if (isHeld)
        {
            headFraction = 0f;
        }
        else
        {
            headFraction = FractionAt(assignedTime);
        }
        float headScale = ScaleAt(headFraction);

        rectTransform.position = PositionAt(headFraction);
        rectTransform.sizeDelta = baseSize * headScale;

        // Para la nota larga
        if (isHold)
        {
            float tailFraction = Mathf.Min(FractionAt(endTime), spawnDistance);
            tailFraction = Mathf.Max(tailFraction, headFraction);
            float tailScaleFactor = ScaleAt(tailFraction);

            Vector3 headWorldPosition = PositionAt(headFraction);
            Vector3 tailWorldPosition = PositionAt(tailFraction);
            Vector3 directionWorld = tailWorldPosition - headWorldPosition;
            float worldLength = directionWorld.magnitude;

            if (body != null && worldLength > 0.0001f)
            {
                Vector3 upDirection = directionWorld.normalized;
                Vector3 forwardDirection = parentTransform.forward;
                Vector3 rightDirection = Vector3.Cross(upDirection, forwardDirection);

                if (rightDirection.sqrMagnitude > 0.0001f)
                {
                    rightDirection.Normalize();
                    forwardDirection = Vector3.Cross(rightDirection, upDirection).normalized;
                    body.rotation = Quaternion.LookRotation(forwardDirection, upDirection);
                }
                else
                {
                    body.up = upDirection;
                }

                body.position = headWorldPosition;

                float unitScaleY = Mathf.Max(0.0001f, Mathf.Abs(body.lossyScale.y));
                float bottomWidth = baseSize.x * bodyWidth * headScale;
                float topWidth = baseSize.x * bodyWidth * tailScaleFactor;

                body.sizeDelta = new Vector2(bottomWidth, worldLength / unitScaleY);

                if (taperEffect != null)
                {
                    float topWidthRatio;
                    if (bottomWidth > 0.0001f)
                    {
                        topWidthRatio = topWidth / bottomWidth;
                    }
                    else
                    {
                        topWidthRatio = 1f;
                    }
                    taperEffect.SetTopWidthRatio(topWidthRatio);
                }
            }

            bool hasValidTail = tail != null && tail != rectTransform && tail != body;
            if (hasValidTail)
            {
                tail.position = tailWorldPosition;
                tail.sizeDelta = baseSize * tailScale * tailScaleFactor;
            }

            if (isHeld && !heldApplied && !missed)
            {
                heldApplied = true;
                if (bodyGraphic != null)
                {
                    Color bodyColor = bodyGraphic.color;
                    bodyColor.a = heldBodyAlpha;
                    bodyGraphic.color = bodyColor;
                }
            }
        }

        float endCheckTime;
        if (isHold) // Si es la nota larga
        {
            endCheckTime = endTime; // Tiene un momento diferente donde hay que  desclickar
        }
        else
        {
            endCheckTime = assignedTime;
        }
        if (songTime > endCheckTime + noteDuration) Destroy(gameObject); // Se borra la nota 
    }
    void GetLaneEndpointsWorld(SongManager songManager, Transform parentTransform, out Vector3 tapWorldPosition, out Vector3 vanishingPointWorldPosition,out float spawnDistance)
    {
        Vector2 anchorReference = Vector2.zero;

        if (parentTransform is RectTransform parentRectTransform && rectTransform != null)
        {
            Rect parentRect = parentRectTransform.rect;
            anchorReference = parentRect.min + Vector2.Scale(parentRect.size, rectTransform.anchorMin);
        }

        tapWorldPosition = parentTransform.TransformPoint(new Vector3(anchorReference.x, anchorReference.y + songManager.noteTapY, 0f));

        if (songManager.vanishingPoint != null)
        {
            vanishingPointWorldPosition = songManager.vanishingPoint.position;
            spawnDistance = songManager.spawnDistance;
        }
        else
        {
            vanishingPointWorldPosition = parentTransform.TransformPoint(new Vector3(anchorReference.x, anchorReference.y + songManager.noteSpawnY, 0f));
            spawnDistance = 1f;
        }
    }
    public void MarkMissed() // Cambia como en el bandori la opacidads
    {
        if (missed) return;
        missed = true;

        foreach (Graphic graphic in GetComponentsInChildren<Graphic>(true))
        {
            Color color = graphic.color;
            color.a *= missedAlpha;
            graphic.color = color;
        }
    }
}

public class HoldTaperEffect : BaseMeshEffect // Es para la perspectiva de la nota larga
{
    float topWidthRatio = 1f;

    public void SetTopWidthRatio(float ratio) // Para que la parte de arriba de la nota larga se ensanche o no
    {
        topWidthRatio = Mathf.Clamp(ratio, 0.02f, 2f); // Para que no sea demasiado grande ni pequeño
        if (graphic != null)
            graphic.SetVerticesDirty();
    }
    public override void ModifyMesh(VertexHelper vertexHelper)
    {
        if (!IsActive() || vertexHelper.currentVertCount == 0) return;

        float height = ((RectTransform)transform).rect.height;
        if (height <= 0.001f) return;

        List<UIVertex> verts = new List<UIVertex>();
        vertexHelper.GetUIVertexStream(verts);

        for (int i = 0; i < verts.Count; i++)
        {
            UIVertex v = verts[i];

            float arribaFactor = Mathf.Clamp01(v.position.y / height);
            v.position.x *= Mathf.Lerp(1f, topWidthRatio, arribaFactor);

            verts[i] = v;
        }

        vertexHelper.Clear();
        vertexHelper.AddUIVertexTriangleStream(verts);
    }
    /*public override void ModifyMesh(VertexHelper vertexHelper) // Para la largura, porque cada una puede ser distinta
    {
        if (!IsActive() || vertexHelper.currentVertCount == 0) return;

        List<UIVertex> verts = new List<UIVertex>();
        vertexHelper.GetUIVertexStream(verts);

        float minY = float.MaxValue;
        float maxY = float.MinValue;
        for (int i = 0; i < verts.Count; i++)
        {
            float y = verts[i].position.y;
            if (y < minY) minY = y;
            if (y > maxY) maxY = y;
        }

        float height = maxY - minY;
        if (height <= 0.0001f) return;

        for (int i = 0; i < verts.Count; i++)
        {
            UIVertex v = verts[i];
            float t = Mathf.Clamp01((v.position.y - minY) / height);
            float scaleX = Mathf.Lerp(1f, topWidthRatio, t);
            v.position.x *= scaleX;
            verts[i] = v;
        }

        vertexHelper.Clear();
        vertexHelper.AddUIVertexTriangleStream(verts);
    }*/
}
