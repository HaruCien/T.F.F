# 소화기 프리팹 전달 (C → A)

## 프리팹 2개
| 프리팹 | 설명 |
|---|---|
| `Assets/C/Prefabs/Extinguisher` | **진짜 버전.** 에셋스토어 모델 + 새로 만든 호스 |
| `Assets/C/Prefabs/Extinguisher_Simple` | 임시 버전 (기본 도형). 모델 패키지 없이도 보임 |

두 개 구조가 똑같아서, 잡기 설정은 아무 쪽에서 해도 됩니다.

## 구조
```
Extinguisher
├── Body       본체 (Capsule Collider). 잡기는 여기에 붙이시면 됩니다
│   ├── Model    소화기 본체 모델
│   └── Hose     호스 (본체에 고정, 노즐이 정면을 봄)
├── Pin        안전핀 (Box Collider). Body와 따로 있어서 뽑는 처리 가능
└── Nozzle     호스 끝 빈 오브젝트. 파란 화살표(+Z)가 분사 방향
```
- 높이 약 0.5m (실제 소화기 크기), 손잡이는 뒤(-Z), 노즐은 앞(+Z)
- Rigidbody, 스크립트는 안 넣었습니다

## 진짜 모델 받는 법
에셋스토어 모델은 라이선스상 **공개 저장소에 올리면 안 돼서** GitHub에는 없습니다. 원래 모델은 호스가 본체에 붙어 있어서 본체·핀을 따로 떼어 냈고, 그 파일을 구글 드라이브에 올려 두었습니다.
1. 에셋스토어에서 **Add to My Assets** (무료, 라이선스용): [Fire Extinguisher Realistic](https://assetstore.unity.com/packages/3d/props/fire-extinguisher-realistic-230711)
2. **카톡에 올린 구글 드라이브 링크**에서 `Extinguisher_AK_model.unitypackage`를 받아서 Unity 창에 드래그 → Import
   - 저장소가 공개라 링크는 여기 안 적었습니다
3. `Assets/C/Prefabs/Extinguisher`를 열어서 모델이 보이면 끝
   - 패키지 안 넣으면 호스만 보입니다. 그럴 땐 `Extinguisher_Simple`을 쓰시면 됩니다
- 모델 폴더(`Assets/C/Models/Extinguisher_Store`)는 `.gitignore`에 들어 있어서 GitHub에 안 올라갑니다

## 마음대로 바꾸셔도 됩니다
- 잡기 쉽게 콜라이더 크기, 위치, Pivot, 호스 모양 등은 **필요한 대로 수정하셔도 됩니다.**
- 바꾸신 내용만 일일 보고에 한 줄 남겨 주시면 다른 버전에도 똑같이 맞추겠습니다.

## 연결 함수 (cshFireTraining)
| 언제 | 호출 |
|---|---|
| 핀 뽑힘 | `OnPinRemoved()` |
| 트리거 누름 | `OnSprayStart()` |
| 분사 중 매 프레임 | `OnSpraying(분사 방향, 불 맞았는지, 거리)` → 안 맞으면 거리 `-1` |
| 핀 안 뽑고 누름 | `ShowMessage("안전핀을 먼저 뽑으세요")` |

- 참조는 Inspector에서 `cshFireTraining`이 붙은 오브젝트를 드래그해서 연결하시면 됩니다.
- 지금은 빈 버전이라 호출되면 Console에 로그만 찍힙니다.
