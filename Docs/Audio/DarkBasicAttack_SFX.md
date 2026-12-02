# 어둠 기본 공격 3타 효과음 시안

제작일: 2026-11-17. 사용자의 요청으로 생성한 최초 시안이며, 팀 확정·청취 평가 전입니다.

## 기획 근거

- [상세기획 1번 9항](https://app.notion.com/p/410bb7fd237c81cfb062c078bdcedb43): 1·2타는 반대 방향의 짧은 대각 베기, 3타는 더 넓은 수평 베기. 1·2타 피해 [120%], 3타 [200%].
- [상세기획 8번 3·4항](https://app.notion.com/p/410bb7fd237c81b28497e552ffa1d69d): 바람 가르는 소리와 낮은 울림, 3타는 더 묵직하게. 플레이어 소리는 2D.
- 기존 `Assets/10.Sounds`에는 `.gitkeep`만 있어 재사용 가능한 음원이 없었습니다.

## 추가 파일

위치: `Assets/10.Sounds/SFX/Player/DarkBasicAttack/`

| 타 | 파일 | 길이 | 피크 | 제작 방향 |
| --- | --- | --- | --- | --- |
| 1타 | `SFX_Player_Dark_Slash_01.wav` | 0.30초 | -7.00 dBFS | 짧은 첫 대각 베기 |
| 2타 | `SFX_Player_Dark_Slash_02.wav` | 0.30초 | -7.00 dBFS | 반대 방향으로 되돌리는 짧은 베기 |
| 3타 | `SFX_Player_Dark_Slash_03.wav` | 0.70초 | -3.00 dBFS | 넓은 수평 베기 마무리, 더 큰 저음 본체와 여운 |

세 파일 모두 44.1 kHz, 스테레오, PCM 16비트 WAV입니다. 무음·비정상 샘플·최대치 샘플이 없고, 시작·끝 프레임은 0입니다. 1·2타는 짧은 본체와 빠른 감쇠, 3타는 더 높은 레벨과 긴 감쇠로 구분했습니다. 이 수치 검사는 청취 품질이나 프롬프트 일치를 보장하지 않습니다.

## 생성 출처와 가공

- Agent Audio `6b7aa5fe0d1b9b88e0b0bcfe338a10efcc6a9507`, Stable Audio 3 Medium, TFLite/LiteRT CPU. `audio_status` 확인 후 `generate_audio`를 stdio MCP로 순서대로 호출했습니다.
- 런타임 pin: `779434a908193105335fd8d833418603625b2859`. 모델 pin: `da6edc54ddba10bfd79a077102ded687f80e882b`.
- 각 3초 원본에서 베기 한 번을 추출했습니다. DC 제거, 앞뒤 선형 페이드, 피크 게인 조정 후 PCM16으로 저장했습니다. 원본에 남은 반복 이벤트는 1·2타 편집 구간에서 제외했습니다.
- 전체 프롬프트, 원본 해시, 편집 구간, 페이드, 최종 해시·수치는 같은 폴더의 `DarkBasicAttack_SFX.json`에 기록했습니다.
- 도구 소스는 MIT이며 모델·출력의 이용 조건과는 구분됩니다. [Agent Audio 라이선스 안내](https://github.com/AIEGOBOT/agent-audio#license)와 [모델 카드](https://huggingface.co/stabilityai/stable-audio-3-optimized)를 사용자가 검토해야 합니다. Stability AI Community License·Gemma 약관은 대신 동의하지 않았고, 상업 이용·출처 표기 면제 여부를 확정하지 않았습니다.

## 가져오기와 연결

- 새 폴더와 음원에 고유 GUID의 `.meta`를 추가했습니다. 짧은 효과음용으로 PCM / Decompress On Load / Preload Audio Data / 스테레오 유지 / 2D 설정을 기록했습니다.
- 요청 범위는 에셋 추가입니다. 기존 스크립트·프리팹·씬과 공격 타이밍은 수정하지 않았습니다. 각 타의 실제 휘두름 이벤트에 대응하는 파일을 연결해야 합니다. 공중 휘두름용으로 생성했으므로 적 명중이나 빛 스택 폭발에 사용하는 별도 효과음을 대체하지 않습니다.
- 기획 1·2타 간격은 [0.3초], 3타 후 간격은 [0.5초]입니다. 현재 `DarkBasicAttack.cs`의 3타 후 간격은 0.8초로 달라, 추후 연결·밸런스 확인 때 구분해야 합니다. 이 작업에서는 변경하지 않았습니다.
- Unity Editor 가져오기·Play Mode 재생, 반복 시 피로도, 실제 청취 품질은 미검증입니다. 전체 볼륨·M키 음소거·피치 변동 등도 추후 기존 오디오 시스템과 연결할 때 검증해야 합니다.

청취용 1→2→3 미리듣기는 0·0.3·0.6초 오프셋으로 만든 별도 파일이며 프로젝트 Assets에는 포함하지 않았습니다.
