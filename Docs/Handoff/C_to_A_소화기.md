# 소화기 프리팹 전달 (C → A)

## 왜 임시 버전이 있나
- 소화기 모델은 에셋스토어 무료 에셋을 쓸 예정인데, 에셋스토어 라이선스상 **공개 저장소에 원본을 올리면 안 됩니다.** (T.F.F가 Public)
- 그래서 모델 없이도 바로 잡기·핀·분사 작업을 시작할 수 있게, **기본 도형으로 만든 임시 소화기**를 먼저 올려 두었습니다.
- 진짜 모델은 각자 에셋스토어에서 받으시면 됩니다 (무료). 구조는 임시 버전과 똑같이 맞출 예정입니다.

## 진짜 모델 받는 법
1. 링크에서 **Add to My Assets**: [Fire Extinguisher Realistic](https://assetstore.unity.com/packages/3d/props/fire-extinguisher-realistic-230711) (AK STUDIO ART, 무료)
2. Unity `Window > Package Manager > My Assets` → Download → Import
3. 들어온 폴더(`Assets/AK STUDIO ART`)는 `.gitignore`에 들어 있어서 GitHub에 안 올라갑니다

## 위치
`Assets/C/Prefabs/Extinguisher_Simple`

## 구조
```
Extinguisher_Simple
├── Body     본체 (Capsule Collider). 잡기는 여기에 붙이시면 됩니다
├── Pin      안전핀 (Box Collider, 노란 링). Body와 따로 있어서 뽑는 처리 가능
└── Nozzle   호스 끝 빈 오브젝트. 파란 화살표(+Z)가 분사 방향
```
- 높이 약 0.5m (실제 소화기 크기)
- Rigidbody, 스크립트는 안 넣었습니다

## 마음대로 바꾸셔도 됩니다
- 잡기 쉽게 콜라이더 크기, 위치, Pivot 등은 **필요한 대로 수정하셔도 됩니다.**
- 바꾸신 내용만 일일 보고에 한 줄 남겨 주시면 진짜 모델 버전에도 똑같이 맞추겠습니다.

## 연결 함수 (cshFireTraining)
| 언제 | 호출 |
|---|---|
| 핀 뽑힘 | `OnPinRemoved()` |
| 트리거 누름 | `OnSprayStart()` |
| 분사 중 매 프레임 | `OnSpraying(분사 방향, 불 맞았는지, 거리)` → 안 맞으면 거리 `-1` |
| 핀 안 뽑고 누름 | `ShowMessage("안전핀을 먼저 뽑으세요")` |

- 참조는 Inspector에서 `cshFireTraining`이 붙은 오브젝트를 드래그해서 연결하시면 됩니다.
- 지금은 빈 버전이라 호출되면 Console에 로그만 찍힙니다.
