# 지면 텍스처 생성 기록

도구: 내장 ImageGen. 새 이미지 생성, 불투명 배경. 레퍼런스 이미지 입력 없음.

프로젝트 저장 위치: `Assets/06.Materials/StageMap/GroundDetail/ForestFloor_Albedo.png`.

최종 생성 프롬프트:

```text
Use case: stylized-concept. Asset type: production game terrain diffuse/albedo texture for an existing Unity stylized low-poly dark fantasy forest, NOT a scene illustration. Create a single square seamless tileable forest-floor surface texture, perfectly orthographic straight top-down, edge-to-edge material with no perspective. A refined hand-painted game texture of soft dense moss cushions mixed with exposed compact fine-grained woodland soil, tiny subdued weathered stone chips, very occasional tiny decomposed leaf fragments. Moss about 55 percent, soil about 40 percent, small stone fragments about 5 percent. Organic interlocking uneven patches at small and medium scales, evenly distributed across tile; no central focal shape, no large obvious isolated clusters that reveal tiling. Muted sage/olive/moss greens and earthy cool brown-gray soil. Readable crafted medium detail and fine surface structure, restrained painterly brushwork, attractive high quality stylized PBR albedo, compatible with simple faceted trees and rocks. Flat diffuse illumination, absolutely NO cast shadows, NO directional baked lighting, no vignetting, no specular highlights. Avoid photographic noise, giant pebbles, cobblestone pavement, cracks, roots, twigs, flowers, mushrooms, grass blades, symbols, grid lines, borders, text. Seamless opposite edges, uniform scale and brightness. Prefer 2048 by 2048 pixel square texture. Opaque.
```

실제 출력은 1254×1254이며, 요청한 2048×2048 크기로 확대하지 않고 원본 그대로 저장했다.
