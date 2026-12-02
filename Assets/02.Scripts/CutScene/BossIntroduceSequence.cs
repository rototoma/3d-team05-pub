using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 보스 등장 컷신 중간의 보스 소개 연출. Timeline Signal(BossIntroduce)에서 Play()를 부른다.
/// 1. 게임 시간을 멈춘다. Timeline·보스 애니메이션·파티클·카메라가 모두 그 자리에 선다.
/// 2. 화면을 덮는 흰 섬광이 번쩍이고, 가장 밝을 때 소개 이미지와 이름 띠를 띄운다.
/// 3. 이미지는 보이는 동안 오른쪽으로 천천히 흐른다.
/// 4. 다시 흰 섬광이 번쩍이고, 가장 밝을 때 이미지와 이름 띠를 지우며 게임 시간을 되돌린다.
/// 연출은 실제 시간(unscaled)으로 돈다. DOTween이라 Timeline 스크럽 미리보기에는 보이지 않는다.
/// 엘리트 등장 연출처럼 다른 연출이 이어 붙일 수 있도록, 이미지가 나타나는 순간(Shown)과 시간을 되돌린 순간(Finished)을 알린다.
/// </summary>
public class BossIntroduceSequence : MonoBehaviour
{
    private const string TimeScaleReason = "BossIntroduce";

    /// <summary>첫 섬광이 가장 밝을 때 소개 이미지를 띄운 직후.</summary>
    public event System.Action Shown;
    /// <summary>둘째 섬광이 가장 밝을 때 이미지를 지우고 게임 시간을 되돌린 직후. 연출이 중간에 끊겨도 한 번 부른다.</summary>
    public event System.Action Finished;

    [Header("구성")]
    [Tooltip("화면을 덮는 흰 섬광. 컷신 캔버스의 맨 앞(마지막 자식)에 두고 평소에는 꺼 둔다")]
    [SerializeField] private Image _flash;
    [Tooltip("소개 이미지. 화면에 꽉 차게 늘려 두고 평소에는 꺼 둔다")]
    [SerializeField] private RectTransform _introduceImage;
    [Tooltip("이미지와 함께 띄울 이름 띠")]
    [SerializeField] private UI_BossIntroNameBanner _nameBanner;

    [Header("섬광")]
    [Tooltip("섬광이 가장 밝아질 때까지 걸리는 시간(초). 확정 전 값")]
    [Min(0f)]
    [SerializeField] private float _flashInDuration = 0.08f;
    [Tooltip("섬광이 걷히는 시간(초). 확정 전 값")]
    [Min(0f)]
    [SerializeField] private float _flashOutDuration = 0.3f;

    [Header("소개")]
    [Tooltip("첫 섬광이 가장 밝을 때부터 둘째 섬광이 가장 밝을 때까지(초). 이미지와 이름 띠가 보이는 시간. 확정 전 값")]
    [Min(0f)]
    [SerializeField] private float _showDuration = 2f;
    [Tooltip("보이는 동안의 이미지 배율(씬의 Scale 대신 이 값을 쓴다). 1보다 커진 만큼 생긴 여백 안에서 왼쪽 끝부터 오른쪽 끝까지 흐른다")]
    [Min(1f)]
    [SerializeField] private float _imageScale = 1.1f;

    /// <summary>소개 이미지가 보이는 시간(초). 함께 띄울 이름 띠의 머무는 시간으로 쓴다.</summary>
    public float ShowDuration => _showDuration;

    private Sequence _sequence;
    private TimeScaleHandle _freezeHandle;
    private Vector3 _imageRestScale;
    private Vector2 _imageRestPosition;
    private bool _hasPlayed;
    private bool _isRunning; // 시간을 멈춘 뒤 아직 Finished를 알리지 않았는지

    private void Awake()
    {
        if (_introduceImage != null)
        {
            _imageRestScale = _introduceImage.localScale;
            _imageRestPosition = _introduceImage.anchoredPosition;
        }
    }

    // 연출 도중 꺼지거나 사라져도 게임 시간이 멈춘 채 남지 않게 한다.
    private void OnDisable()
    {
        Stop();
    }

    private void OnDestroy()
    {
        Stop();
    }

    /// 소개 연출을 한 번 재생한다. 두 번째 호출부터는 무시한다. (Timeline Signal용)
    public void Play()
    {
        TryPlay();
    }

    /// <summary>
    /// 컷신을 건너뛸 때 부른다. 진행 중인 연출을 끊어 이미지·이름 띠·섬광을 숨기고 게임 시간을 되돌린다.
    /// 아직 재생 전이면 이후 재생도 막는다.
    /// </summary>
    public void Cancel()
    {
        _hasPlayed = true;
        Stop();
    }

    /// 소개 연출을 한 번 재생한다. 재생을 시작했으면 true, 이미 재생했거나 구성이 비어 건너뛰었으면 false.
    public bool TryPlay()
    {
        if (_hasPlayed) return false;

        if (_flash == null || _introduceImage == null)
        {
            Debug.LogWarning($"[{nameof(BossIntroduceSequence)}] 섬광 또는 소개 이미지가 연결되지 않아 소개 연출을 건너뜁니다.", this);
            return false;
        }

        _hasPlayed = true;
        _isRunning = true;
        _freezeHandle = TimeScaleManager.Hold(0f, this, TimeScaleReason);

        SetFlashAlpha(0f);
        _flash.gameObject.SetActive(true);

        float firstPeak = _flashInDuration;
        float secondPeak = firstPeak + _showDuration;
        float scrollMargin = (_imageScale - 1f) * _introduceImage.rect.width * 0.5f;

        _sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);

        _sequence.Insert(0f, _flash.DOFade(1f, _flashInDuration));
        _sequence.InsertCallback(firstPeak, ShowIntroduce);
        _sequence.Insert(firstPeak, _flash.DOFade(0f, _flashOutDuration));
        _sequence.Insert(firstPeak, DOTween.To(SetImageOffsetX, -scrollMargin, scrollMargin, _showDuration).SetEase(Ease.Linear));

        _sequence.Insert(secondPeak - _flashInDuration, _flash.DOFade(1f, _flashInDuration));
        _sequence.InsertCallback(secondPeak, HideIntroduceAndResume);
        _sequence.Insert(secondPeak, _flash.DOFade(0f, _flashOutDuration));

        _sequence.OnComplete(() =>
        {
            _sequence = null;
            _flash.gameObject.SetActive(false);
        });

        return true;
    }

    private void ShowIntroduce()
    {
        _introduceImage.localScale = new Vector3(_imageScale, _imageScale, 1f);
        _introduceImage.gameObject.SetActive(true);

        // 이름 띠는 둘째 섬광이 덮을 때 지우므로, 그때까지 스스로 사라지지 않게 보이는 시간만큼 머물게 한다.
        if (_nameBanner != null)
        {
            _nameBanner.Show(_showDuration);
        }

        Shown?.Invoke();
    }

    private void HideIntroduceAndResume()
    {
        HideIntroduce();
        Resume();
        NotifyFinished();
    }

    // 시간을 되돌린 뒤 한 번만 알린다. 다음 재생을 위해 구독은 부른 쪽이 정리한다.
    private void NotifyFinished()
    {
        if (!_isRunning) return;

        _isRunning = false;
        Finished?.Invoke();
    }

    private void HideIntroduce()
    {
        if (_introduceImage != null)
        {
            _introduceImage.gameObject.SetActive(false);
            _introduceImage.localScale = _imageRestScale;
            _introduceImage.anchoredPosition = _imageRestPosition;
        }

        if (_nameBanner != null)
        {
            _nameBanner.Hide();
        }
    }

    private void Resume()
    {
        TimeScaleManager.Release(_freezeHandle);
        _freezeHandle = null;
    }

    private void Stop()
    {
        if (_sequence != null)
        {
            _sequence.Kill();
            _sequence = null;
            HideIntroduce();

            if (_flash != null)
            {
                _flash.gameObject.SetActive(false);
            }
        }

        Resume();
        NotifyFinished();
    }

    private void SetImageOffsetX(float offsetX)
    {
        _introduceImage.anchoredPosition = new Vector2(_imageRestPosition.x + offsetX, _imageRestPosition.y);
    }

    private void SetFlashAlpha(float alpha)
    {
        Color color = _flash.color;
        color.a = alpha;
        _flash.color = color;
    }
}
