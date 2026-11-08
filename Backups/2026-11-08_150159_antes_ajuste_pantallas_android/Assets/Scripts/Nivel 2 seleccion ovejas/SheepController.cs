using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
[RequireComponent(typeof(CanvasGroup))]
public class SheepController : MonoBehaviour,
    IPointerDownHandler,
    IDragHandler,
    IPointerUpHandler
{
    [Header("TIPO")]
    [SerializeField] private SheepType sheepType;


    [Header("SPRITES")]
    [SerializeField] private Sprite idleSprite;
    [SerializeField] private Sprite walkSpriteA;
    [SerializeField] private Sprite walkSpriteB;


    [Header("MOVIMIENTO")]
    [SerializeField] private float moveSpeed = 80f;

    [SerializeField]
    private float minimumSeparation = 90f;

    [SerializeField]
    private float targetReachDistance = 15f;


    [Header("ANIMACION")]
    [SerializeField]
    private float walkFrameInterval = 1f;


    [Header("RETORNO AL CAMPO")]
    [SerializeField]
    private float returnDuration = 0.4f;


    [Header("DESVANECIMIENTO")]
    [SerializeField]
    private float fadeDuration = 0.4f;


    private RectTransform rectTransform;
    private Image sheepImage;
    private CanvasGroup canvasGroup;

    private RectTransform movementArea;
    private RectTransform bagDropZone;

    private SheepGameManager gameManager;

    private Vector2 initialPosition;
    private Vector2 movementTarget;
    private Vector2 positionBeforeDrag;

    private bool hasTarget;
    private bool gameplayEnabled;
    private bool isDragging;
    private bool isReturning;
    private bool collected;

    private bool facingRight = false;
    private Vector3 initialScale;

    private float animationTimer;
    private bool useSecondWalkSprite;

    private int previousSiblingIndex;


    public SheepType Type => sheepType;
    public bool IsCollected => collected;
    public RectTransform RectTransform => rectTransform;


    private void Awake()
    {
        rectTransform =
            GetComponent<RectTransform>();

        sheepImage =
            GetComponent<Image>();

        canvasGroup =
            GetComponent<CanvasGroup>();

        initialScale = rectTransform.localScale;

        initialPosition =
            rectTransform.anchoredPosition;
    }


    public void Configure(
        SheepGameManager manager,
        RectTransform area,
        RectTransform dropZone)
    {
        gameManager = manager;
        movementArea = area;
        bagDropZone = dropZone;
    }


    // ======================================================
    // REINICIAR
    // ======================================================

    public void ResetSheep()
    {
        StopAllCoroutines();

        gameObject.SetActive(true);

        collected = false;
        isDragging = false;
        isReturning = false;

        hasTarget = false;

        rectTransform.anchoredPosition =
            initialPosition;

        facingRight = false;

        rectTransform.localScale = initialScale;

        sheepImage.sprite =
            idleSprite;

        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = false;

        gameplayEnabled = false;
    }


    public void SetGameplayEnabled(
        bool enabled)
    {
        gameplayEnabled = enabled;

        canvasGroup.blocksRaycasts =
            enabled &&
            !collected &&
            !isReturning;
    }


    public void SetIdleSprite()
    {
        if (idleSprite != null)
            sheepImage.sprite = idleSprite;
    }


    public void SetAlpha(float alpha)
    {
        canvasGroup.alpha = alpha;
    }


    // ======================================================
    // MOVIMIENTO AUTOMATICO
    // ======================================================

    private void Update()
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (!gameplayEnabled ||
            collected ||
            isDragging ||
            isReturning)
            return;


        MoveAutomatically();

        AnimateWalking();
    }


    private void MoveAutomatically()
    {
        if (!hasTarget)
        {
            ChooseNewTarget();
        }


        Vector2 current =
            rectTransform.anchoredPosition;


        Vector2 difference =
            movementTarget - current;


        if (difference.magnitude <=
            targetReachDistance)
        {
            ChooseNewTarget();

            return;
        }


        Vector2 direction =
            difference.normalized;


        // Vector de separación
        Vector2 separation =
            gameManager.GetSeparationVector(
                this,
                minimumSeparation
            );


        Vector2 finalDirection =
            direction +
            separation * 1.5f;


        if (finalDirection.sqrMagnitude > 0f)
        {
            finalDirection.Normalize();
        }

        //Orientar visualmente la oveja
        UpdateFacingDirection(finalDirection);

        Vector2 proposedPosition =
            current +
            finalDirection *
            moveSpeed *
            Time.deltaTime;


        proposedPosition =
            ClampToMovementArea(
                proposedPosition
            );


        // Solo mover si no invade
        // demasiado a otra oveja.
        if (gameManager.IsPositionFree(
                proposedPosition,
                this,
                minimumSeparation))
        {
            rectTransform.anchoredPosition =
                proposedPosition;
        }
        else
        {
            ChooseNewTarget();
        }
    }


    private void ChooseNewTarget()
    {
        if (movementArea == null)
            return;


        Rect areaRect =
            movementArea.rect;


        float halfWidth =
            rectTransform.rect.width * 0.5f;

        float halfHeight =
            rectTransform.rect.height * 0.5f;


        for (int attempt = 0;
             attempt < 25;
             attempt++)
        {
            float randomX =
                Random.Range(
                    areaRect.xMin + halfWidth,
                    areaRect.xMax - halfWidth
                );


            float randomY =
                Random.Range(
                    areaRect.yMin + halfHeight,
                    areaRect.yMax - halfHeight
                );


            Vector2 candidate =
                new Vector2(
                    randomX,
                    randomY
                );


            if (gameManager.IsPositionFree(
                    candidate,
                    this,
                    minimumSeparation))
            {
                movementTarget =
                    candidate;

                hasTarget = true;

                return;
            }
        }


        hasTarget = false;
    }


    private Vector2 ClampToMovementArea(
        Vector2 position)
    {
        Rect areaRect =
            movementArea.rect;


        float halfWidth =
            rectTransform.rect.width * 0.5f;

        float halfHeight =
            rectTransform.rect.height * 0.5f;


        position.x =
            Mathf.Clamp(
                position.x,
                areaRect.xMin + halfWidth,
                areaRect.xMax - halfWidth
            );


        position.y =
            Mathf.Clamp(
                position.y,
                areaRect.yMin + halfHeight,
                areaRect.yMax - halfHeight
            );


        return position;
    }


    // ======================================================
    // CAMBIO DE SPRITES
    // ======================================================

    private void AnimateWalking()
    {
        animationTimer +=
            Time.deltaTime;


        if (animationTimer <
            walkFrameInterval)
            return;


        animationTimer = 0f;

        useSecondWalkSprite =
            !useSecondWalkSprite;


        sheepImage.sprite =
            useSecondWalkSprite
            ? walkSpriteB
            : walkSpriteA;
    }


    // ======================================================
    // ARRASTRE
    // ======================================================

    public void OnPointerDown(
        PointerEventData eventData)
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (!gameplayEnabled ||
            collected)
            return;


        isDragging = true;

        positionBeforeDrag =
            rectTransform.anchoredPosition;


        previousSiblingIndex =
            rectTransform.GetSiblingIndex();


        // Mostrar por encima de
        // las demás ovejas.
        rectTransform.SetAsLastSibling();


        // Mientras el jugador la arrastra,
        // la oveja queda quieta.
        SetIdleSprite();
    }


    public void OnDrag(
        PointerEventData eventData)
    {
        if (global::Santiago.Pausa.PausaGlobal.Suspendido) return;
        if (!isDragging ||
            collected)
            return;


        Vector2 localPosition;


        if (RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                movementArea,
                eventData.position,
                eventData.pressEventCamera,
                out localPosition))
        {
            rectTransform.anchoredPosition =
                localPosition;
        }
    }


    public void OnPointerUp(
        PointerEventData eventData)
    {
        if (!isDragging ||
            collected)
            return;


        isDragging = false;


        rectTransform.SetSiblingIndex(
            previousSiblingIndex
        );

        if (global::Santiago.Pausa.PausaGlobal.Suspendido)
        {
            StartCoroutine(ReturnToField());
            return;
        }


        if (IsOverBag(
                eventData.pressEventCamera))
        {
            gameManager.TryCollectSheep(
                this
            );
        }
        else
        {
            StartCoroutine(
                ReturnToField()
            );
        }
    }


    // ======================================================
    // COMPROBAR CONTACTO CON MOCHILA
    // ======================================================

    private bool IsOverBag(
        Camera eventCamera)
    {
        if (bagDropZone == null)
            return false;


        Rect sheepScreenRect =
            GetScreenRect(
                rectTransform,
                eventCamera
            );


        Rect bagScreenRect =
            GetScreenRect(
                bagDropZone,
                eventCamera
            );


        return sheepScreenRect
            .Overlaps(
                bagScreenRect
            );
    }


    private Rect GetScreenRect(
        RectTransform target,
        Camera eventCamera)
    {
        Vector3[] corners =
            new Vector3[4];


        target.GetWorldCorners(
            corners
        );


        Vector2 bottomLeft =
            RectTransformUtility
            .WorldToScreenPoint(
                eventCamera,
                corners[0]
            );


        Vector2 topRight =
            RectTransformUtility
            .WorldToScreenPoint(
                eventCamera,
                corners[2]
            );


        return new Rect(
            bottomLeft.x,
            bottomLeft.y,
            topRight.x - bottomLeft.x,
            topRight.y - bottomLeft.y
        );
    }


    // ======================================================
    // VOLVER AL CAMPO
    // ======================================================

    private IEnumerator ReturnToField()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        isReturning = true;

        canvasGroup.blocksRaycasts =
            false;


        SetIdleSprite();


        Vector2 start =
            rectTransform.anchoredPosition;


        float elapsed = 0f;


        while (elapsed <
               returnDuration)
        {
            elapsed +=
                global::Santiago.Pausa.PausaGlobal.DeltaTime;


            float progress =
                Mathf.Clamp01(
                    elapsed /
                    returnDuration
                );


            rectTransform.anchoredPosition =
                Vector2.Lerp(
                    start,
                    positionBeforeDrag,
                    progress
                );


            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }


        rectTransform.anchoredPosition =
            positionBeforeDrag;


        isReturning = false;
        hasTarget = false;


        if (gameManager != null &&
            gameManager.GameActive)
        {
            gameplayEnabled = true;

            canvasGroup.blocksRaycasts =
                true;
        }
    }


    // ======================================================
    // OVEJA RECOLECTADA
    // ======================================================

    public void Collect()
    {
        if (collected)
            return;


        collected = true;
        gameplayEnabled = false;

        canvasGroup.blocksRaycasts =
            false;


        SetIdleSprite();


        StartCoroutine(
            FadeOut()
        );
    }


    private IEnumerator FadeOut()
    {
        while (global::Santiago.Pausa.PausaGlobal.Suspendido) yield return null;
        float startAlpha =
            canvasGroup.alpha;


        float elapsed = 0f;


        while (elapsed <
               fadeDuration)
        {
            elapsed +=
                global::Santiago.Pausa.PausaGlobal.DeltaTime;


            float progress =
                Mathf.Clamp01(
                    elapsed /
                    fadeDuration
                );


            canvasGroup.alpha =
                Mathf.Lerp(
                    startAlpha,
                    0f,
                    progress
                );


            yield return global::Santiago.Pausa.PausaGlobal.Esperar(null);
        }

        canvasGroup.alpha = 0f;

        gameObject.SetActive(false);
    }

    private void UpdateFacingDirection(Vector2 direction)
    {
        // Si prácticamente no hay movimiento horizontal,
        // mantenemos la orientación actual.
        if (Mathf.Abs(direction.x) < 0.01f)
            return;

        // ==================================================
        // MOVIMIENTO HACIA LA DERECHA
        // ==================================================

        if (direction.x > 0f)
        {
            if (!facingRight)
            {
                facingRight = true;
                rectTransform.localScale = new Vector3(-Mathf.Abs(initialScale.x), initialScale.y, initialScale.z);
            }
        }

        // ==================================================
        // MOVIMIENTO HACIA LA IZQUIERDA
        // ==================================================

        else
        {
            if (facingRight)
            {
                facingRight = false;
                rectTransform.localScale = new Vector3(Mathf.Abs(initialScale.x), initialScale.y, initialScale.z);
            }
        }
    }
}