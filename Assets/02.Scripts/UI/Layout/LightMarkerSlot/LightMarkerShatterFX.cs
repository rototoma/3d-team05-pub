using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 폭발 조각. 터지면 켜짐 스프라이트를 격자로 잘라 만든 조각이 회전하며 사방으로 흩어진다.
public class LightMarkerShatterFX : LightMarkerFX
{
    [Header("구성")]
    [Tooltip("조각으로 자를 아이콘. 아이콘의 켜짐 스프라이트와 그려지는 크기를 쓴다")]
    [SerializeField] private LightMarkerIconFX _icon;
    [Tooltip("조각을 붙일 곳. 칸 가운데")]
    [SerializeField] private RectTransform _layer;

    [Header("조각")]
    [Tooltip("켜짐 스프라이트를 가로·세로 몇 칸으로 잘라 조각을 만들지")]
    [SerializeField] private Vector2Int _grid = new Vector2Int(2, 3);
    [Tooltip("조각이 바깥으로 날아가는 거리(px)")]
    [SerializeField] private Vector2 _distance = new Vector2(18f, 34f);
    [SerializeField] private Vector2 _lifetime = new Vector2(0.45f, 0.7f);
    [Tooltip("수명 동안 도는 최대 각도(도). 방향은 무작위")]
    [SerializeField] private float _spin = 240f;
    [SerializeField] private float _endScale = 0.5f;

    private Sprite[] _sprites;
    private Image[] _shards;
    private Rect[] _cells; // 조각마다 원래 스프라이트 안의 위치(0~1 비율)

    // 켜지거나 꺼질 때는 날아가던 조각을 그대로 둔다.
    public override void PlayOn() { }

    public override void PlayOff() { }

    // 조각을 제자리에서 바깥으로 회전하며 날려 보낸다.
    public override void PlayBurst()
    {
        if (!PrepareShards()) return;

        Vector2 iconSize = GetIconDrawSize();
        Vector2 cellSize = new Vector2(iconSize.x / _grid.x, iconSize.y / _grid.y);

        for (int i = 0; i < _shards.Length; i++)
        {
            Image shard = _shards[i];
            RectTransform rect = shard.rectTransform;
            Rect cell = _cells[i];
            Vector2 start = new Vector2((cell.center.x - 0.5f) * iconSize.x, (cell.center.y - 0.5f) * iconSize.y);

            // 가운데에서 조각 방향으로 날아간다. 가운데 조각은 무작위 방향
            Vector2 direction = start.sqrMagnitude > 0.01f ? start.normalized : Random.insideUnitCircle.normalized;
            direction = (direction + Random.insideUnitCircle * 0.35f).normalized;
            Vector2 drift = direction * Random.Range(_distance.x, _distance.y);
            float spin = Random.Range(-_spin, _spin);
            float lifetime = Random.Range(_lifetime.x, _lifetime.y);

            DOTween.Kill(shard);
            rect.sizeDelta = cellSize;
            rect.anchoredPosition = start;
            rect.localEulerAngles = Vector3.zero;
            rect.localScale = Vector3.one;
            UI_FXUtil.SetAlpha(shard, 1f);
            shard.gameObject.SetActive(true);

            float progress = 0f;
            Prepare(DOTween.To(() => progress, value =>
                {
                    progress = value;
                    ApplyShard(shard, start, drift, spin, value);
                }, 1f, lifetime)
                .SetEase(Ease.Linear)
                .SetTarget(shard)
                .OnComplete(() => shard.gameObject.SetActive(false)));
        }
    }

    public override void Snap(bool on)
    {
        HideShards();
    }

    // 날아가던 조각은 스스로 사라지게 둔다.
    public override void Kill() { }

    public override void ForgetCreatedObjects()
    {
        DestroySprites();
        _shards = null;
        _cells = null;
    }

    private void OnDestroy()
    {
        DestroySprites();
    }

    private void ApplyShard(Image shard, Vector2 start, Vector2 drift, float spin, float t)
    {
        RectTransform rect = shard.rectTransform;
        float move = 1f - (1f - t) * (1f - t) * (1f - t); // OutCubic
        rect.anchoredPosition = start + drift * move;
        rect.localEulerAngles = new Vector3(0f, 0f, spin * move);

        float scale = Mathf.Lerp(1f, _endScale, t);
        rect.localScale = new Vector3(scale, scale, 1f);
        UI_FXUtil.SetAlpha(shard, 1f - t * t);
    }

    // 조각 스프라이트와 Image를 처음 한 번만 만든다. 켜짐 스프라이트의 텍스처를 그대로 쓰므로 새 이미지가 필요 없다.
    private bool PrepareShards()
    {
        if (_shards != null) return true;

        Sprite onSprite = _icon != null ? _icon.OnSprite : null;
        if (onSprite == null || _layer == null || _grid.x <= 0 || _grid.y <= 0) return false;

        int count = _grid.x * _grid.y;
        Rect source = onSprite.textureRect;
        _sprites = new Sprite[count];
        _shards = new Image[count];
        _cells = new Rect[count];

        for (int y = 0; y < _grid.y; y++)
        {
            for (int x = 0; x < _grid.x; x++)
            {
                int i = y * _grid.x + x;
                Rect cell = new Rect((float)x / _grid.x, (float)y / _grid.y, 1f / _grid.x, 1f / _grid.y);
                Rect pixels = new Rect(
                    source.x + cell.x * source.width,
                    source.y + cell.y * source.height,
                    cell.width * source.width,
                    cell.height * source.height);

                _cells[i] = cell;
                _sprites[i] = Sprite.Create(onSprite.texture, pixels, new Vector2(0.5f, 0.5f), onSprite.pixelsPerUnit);
                _shards[i] = UI_FXUtil.CreateImage("FX_Shard", _layer, _sprites[i], Color.white, null, Vector2.one);
                _shards[i].gameObject.SetActive(false);
            }
        }

        return true;
    }

    // 아이콘이 preserveAspect로 실제 그려지는 크기. 조각을 같은 크기로 잘라 붙이기 위해 쓴다.
    private Vector2 GetIconDrawSize()
    {
        Image icon = _icon != null ? _icon.Icon : null;
        Vector2 area = icon != null ? icon.rectTransform.rect.size : _layer.rect.size;
        Vector2 sprite = _icon.OnSprite.rect.size;
        float fit = Mathf.Min(area.x / sprite.x, area.y / sprite.y);
        return sprite * fit;
    }

    private void HideShards()
    {
        if (_shards == null) return;

        foreach (Image shard in _shards)
        {
            if (shard == null) continue;

            DOTween.Kill(shard);
            shard.gameObject.SetActive(false);
        }
    }

    private void DestroySprites()
    {
        if (_sprites == null) return;

        foreach (Sprite sprite in _sprites)
        {
            DestroyCreated(sprite);
        }

        _sprites = null;
    }
}
