using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Ludo.Board2D
{
    public class TokenController2D : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("Token Identity")]
        public int SeatIndex;
        public int TokenId;
        public int CurrentRelativeStep = -1;

        [Header("Components")]
        [SerializeField] private SpriteRenderer _pawnRenderer;
        [SerializeField] private CircleCollider2D _collider;
        [SerializeField] private GameObject _highlightRing;
        [SerializeField] private GameObject _selectionArrow;

        private bool _isSelectable;
        private bool _isHovered;
        private Vector3 _baseHighlightScale = Vector3.one * 1.4f;
        private Vector3 _baseScale = Vector3.one;

        public event Action<TokenController2D> OnClicked;

        public SpriteRenderer PawnRenderer => _pawnRenderer;
        public bool IsSelectable => _isSelectable;

        private void Awake()
        {
            if (_pawnRenderer == null)
                _pawnRenderer = GetComponentInChildren<SpriteRenderer>();

            if (_collider == null)
                _collider = GetComponent<CircleCollider2D>();

            SetSelectable(false);
        }

        private void Update()
        {
            if (_isSelectable)
            {
                // Pulsing and rotating golden ring
                if (_highlightRing != null && _highlightRing.activeSelf)
                {
                    float pulse = 1.0f + 0.15f * Mathf.Sin(Time.time * 6f);
                    _highlightRing.transform.localScale = _baseHighlightScale * pulse;
                    _highlightRing.transform.Rotate(0, 0, -60f * Time.deltaTime);
                }

                // Bobbing indicator arrow above pawn
                if (_selectionArrow != null && _selectionArrow.activeSelf)
                {
                    float bob = 0.78f + 0.12f * Mathf.Sin(Time.time * 8f);
                    _selectionArrow.transform.localPosition = new Vector3(0, bob, 0);
                }
            }
        }

        public void Initialize(
            int seatIndex,
            int tokenId,
            Color color,
            Sprite pawnSprite,
            Sprite ringSprite,
            Sprite arrowSprite)
        {
            SeatIndex = seatIndex;
            TokenId = tokenId;
            CurrentRelativeStep = -1;

            if (_pawnRenderer != null)
            {
                _pawnRenderer.color = Color.white; // Pawn sprite already baked with rich shading & team color
                if (pawnSprite != null) _pawnRenderer.sprite = pawnSprite;
                _pawnRenderer.sortingOrder = 20;
            }

            if (_highlightRing != null)
            {
                var ringRenderer = _highlightRing.GetComponent<SpriteRenderer>();
                if (ringRenderer != null)
                {
                    ringRenderer.color = Color.white;
                    if (ringSprite != null) ringRenderer.sprite = ringSprite;
                    ringRenderer.sortingOrder = 18;
                }
            }

            if (_selectionArrow != null)
            {
                var arrowRenderer = _selectionArrow.GetComponent<SpriteRenderer>();
                if (arrowRenderer != null)
                {
                    arrowRenderer.color = Color.white;
                    if (arrowSprite != null) arrowRenderer.sprite = arrowSprite;
                    arrowRenderer.sortingOrder = 25;
                }
            }

            SetSelectable(false);
        }

        public void BindComponents(SpriteRenderer pawnSr, CircleCollider2D col, GameObject ringGo, GameObject arrowGo)
        {
            _pawnRenderer = pawnSr;
            _collider = col;
            _highlightRing = ringGo;
            _selectionArrow = arrowGo;
        }

        public void SetBaseScale(Vector3 scale)
        {
            _baseScale = scale;
            if (!_isHovered)
            {
                transform.localScale = _baseScale;
            }
        }

        public void SetSelectable(bool selectable)
        {
            _isSelectable = selectable;

            if (_collider != null)
            {
                _collider.enabled = selectable;
            }

            if (_highlightRing != null)
            {
                _highlightRing.SetActive(selectable);
            }

            if (_selectionArrow != null)
            {
                _selectionArrow.SetActive(selectable);
            }

            if (!selectable)
            {
                _isHovered = false;
                transform.localScale = _baseScale;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!_isSelectable) return;

            SetSelectable(false);
            OnClicked?.Invoke(this);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!_isSelectable) return;

            SetSelectable(false);
            OnClicked?.Invoke(this);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_isSelectable) return;
            _isHovered = true;
            transform.localScale = _baseScale * 1.15f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_isSelectable) return;
            _isHovered = false;
            transform.localScale = _baseScale;
        }

        public void ResetRotation()
        {
            transform.rotation = Quaternion.identity;
        }
    }
}
