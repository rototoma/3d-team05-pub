using UnityEngine;
using UnityEngine.Rendering.Universal;

// 아지랑이(화면 왜곡) 파티클은 URP Opaque Texture를 읽는다.
// 현재 파이프라인 에셋이 Opaque Texture를 지원하지 않으면(예: Mobile 품질) 화면이 검게 찍히지 않도록 이 오브젝트를 꺼 둔다
public class LandingHeatHazeGuard : MonoBehaviour
{
    private void Awake()
    {
        UniversalRenderPipelineAsset urp = UniversalRenderPipeline.asset;

        if (urp == null || !urp.supportsCameraOpaqueTexture)
        {
            gameObject.SetActive(false);
        }
    }
}
