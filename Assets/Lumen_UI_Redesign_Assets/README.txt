Lumen UI Redesign Image Assets
==============================

[01_CombatHUD_Sprites]
- 인게임 전투 HUD 단색 스프라이트 (Solid, ChamferBar, SkewStripLeft/Right, RoundedDiamond, Pill, Crosshair, IconPlaceholder_Empty)
- 업데이트된 체력바 색상(채도 완화):
  * HP Fill:  #A8484E (RGB 168, 72, 78)
  * HP Trail: #C29048 (RGB 194, 144, 72)
  * HP Text:  25px Bold (#FFFFFF)

[02_AugmentCard_Layers_Tintable]  <-- Unity Image.color 틴트용 흰색 분리 레이어 (권장)
- CardBackground.png (880x1240) : 모서리 컷 카드 배경 (FX_Dim / FX_CardFlash 실루엣 기준)
- CardBorder.png     (880x1240) : 어둠 스타일 통일 외곽 테두리 전용 (구분선 분리)
- CardDivider.png    (720x48)   : 중앙 구분선 + 빈 다이아몬드 전용
- IconBack.png       (560x560)  : 아이콘 원형 어두운 바탕
- IconFrame.png      (560x560)  : 어둠 스타일 이중 원형 아이콘 테두리

속성별 권장 틴트 색상:
- 빛(Light)  : CardBg #221F18 | Border/Divider/IconFrame #D8C080 (Hover #F5E3A8) | IconBack #17140F | BadgeBg #3E331E | BadgeText #F8F0C0
- 어둠(Dark) : CardBg #1E1B2E | Border/Divider/IconFrame #9C7FE0 (Hover #CBB4FF) | IconBack #141120 | BadgeBg #38285C | BadgeText #E8D8F8
- 공통(Common): CardBg #1D262F | Border/Divider/IconFrame #B8C0C8 (Hover #E4ECF4) | IconBack #141B22 | BadgeBg #2D394A | BadgeText #F8F8F8

[03_AugmentCard_Layers_Colored]
- 위 5레이어에 빛/어둠/공통 색을 미리 입힌 버전 (참고/바로 사용 가능)

[04_AugmentCard_Flat2D_Previous]
- 이전 단계의 일체형 2D 플랫 카드 베이스 3종 (백업/참고용)

[05_Previews]
- 1920x1080 합성 시안 및 5레이어 구성표
