Lumen UI Redesign Assets — Priority 1~3 (전투 HUD·증강 선택 제외)
================================================================

※ 이전 ZIP(Lumen_UI_Redesign_Assets.zip)에 포함된 전투 HUD·증강 카드 5레이어를 제외한
  1순위(사망 강화·보스 HUD·모드 문양·보유 증강 바),
  2순위(배너·상호작용·선조 내레이션·몬스터 월드 UI),
  3순위(타이틀 메뉴·공통 팝업 3종) 신규 이미지 에셋만 담았습니다.

[01_DeathEnhancement_And_BossHUD] (13종)
- DeathCard_MaxBadge_Bg / Border (240x56) : 사망 강화 MAX 배지 (카드 본체는 기존 5레이어 재사용)
  * 사망 강화 Ash 팔레트: Bg #1A1D24 | Border/Divider/IconFrame #8B929E (Hover #DCE0E8) | IconBack #12151B
- BossBar_Track (720x18) / BossBar_Frame (736x26) / BossGroggy_Track (504x8)
  * 중앙 하단 배치, 기존 BossHUD.prefab 상대 위치 유지
  * HP Fill #A8484E | DamageTrail #C29048 | Groggy Fill #C99B3B | Frame(담백한 아이언) #747C8C / 어둠 #807698
- LightStack_Off / LightStack_On (64x64) : 보스 빛 스택 마커 (Off #6C7280 / On #F4DA82)
- ModeEmblem_Light / ModeEmblem_Dark (256x256) : 빛(#F8F0C0/#D8C080)·어둠(#E8D8F8/#B098E0) 2D 컬러 문양
- BossNameTag_Back / Frame (760x136) : 보스 등장 컷신 네임태그 (Bg #12151E / Frame #D8C080)
- AugmentSlot_Bg / Border (128x128) : 보유 증강 바 8각 슬롯 (Bg #161A24 / 속성별 #D8C080·#9C7FE0·#B8C0C8)

[02_Banners_Interact_Narration_WorldUI] (12종)
- StageBanner_Back / Frame (720x88) : 스테이지·클리어 단일 한글 문장 배너 (Bg #12151E / Frame #D8C080)
- WaveBanner_Back / Frame (340x44) : 웨이브 배너 (Bg #161A24 / Frame #8C94A4)
- InteractPrompt_Back / Border (380x58, 9-slice 권장: L/R 20px) + KeyBg / KeyBorder (64x64)
  * Bg #161A24 | Border #747C8C | KeyBg #242A38 | KeyBorder #D8C080
- Ancestral_Bg (760x92) / Ancestral_Rail (760x20) : 선조 내레이션 (Bg #10131B / Rail #A89870)
- MonsterHp_Track (160x12) / MonsterHp_Frame (168x18) : 몬스터 월드 체력바 (Fill #A8484E / Frame #6C7482)
  * 좌측 빛 스택은 박스 없이 ModeEmblem_Light + xN 텍스트만 배치

[03_Title_And_Popups] (11종)
- TitleMenu_SelectBg / SelectFrame (440x58) : 타이틀 메뉴 선택 레일 (Bg #181C26 / Frame #D8C080)
- Popup_Bg / Popup_Border (256x256, 9-slice 권장: L/R/T/B 64px) : 3종 팝업 공용 어둠 스타일 모서리 이중 호 창
  * Bg #161922 | Border #D8C080(영구 강화) 또는 #949AA8(설정·초기화)
- Popup_ButtonBg / ButtonBorder (240x54) : 일반(#808896) / 포커스(#D8C080) / 위험(#A8484E)
- Slider_Track (300x12) / Slider_Handle (48x48 다이아몬드)
- Toggle_Bg / Border / Check (64x64 8각 챔퍼 토글)

[04_Colored_Reference_Layers]
- 위 흰색 틴트용 레이어에 권장 색상을 미리 입힌 참고용 버전

[05_Previews]
- 1~3순위 전체 1920x1080 시안 및 레이어 구성표 (14종)
