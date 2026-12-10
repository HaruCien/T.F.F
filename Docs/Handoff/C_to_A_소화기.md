# 소화기, 안내 UI 전달 (C에서 A님께)

## 소화기 프리팹
| 프리팹 | 설명 |
|---|---|
| `Assets/C/Prefabs/Extinguisher` | 진짜 버전. 에셋스토어 모델에 호스만 새로 만들어 붙임 |
| `Assets/C/Prefabs/Extinguisher_Simple` | 임시 버전 (기본 도형). 모델 패키지 없어도 보임 |

두 개 구조가 같아서 잡기 설정은 아무 쪽에서 하셔도 됩니다.

```
Extinguisher
├── Body       본체 (Capsule Collider). 잡기는 여기에
│   ├── Model    본체 모델
│   └── Hose     호스 (본체에 고정, 노즐이 앞을 봄)
├── Pin        안전핀 (Box Collider). Body랑 따로라 뽑는 처리 가능
└── Nozzle     호스 끝 빈 오브젝트. 파란 화살표(+Z)가 분사 방향
```
- 높이 약 0.5m, 손잡이는 뒤(-Z), 노즐은 앞(+Z)
- Rigidbody, 스크립트는 안 넣었습니다

## 진짜 모델 받는 법
에셋스토어 모델은 라이선스 때문에 공개 저장소에 올리면 안 돼서 GitHub에는 없습니다. 원래 모델은 호스가 본체에 붙어 있어서 본체랑 핀을 떼어 냈고, 그 파일은 카톡으로 보내드렸습니다.
1. 에셋스토어에서 Add to My Assets (무료, 라이선스용): [Fire Extinguisher Realistic](https://assetstore.unity.com/packages/3d/props/fire-extinguisher-realistic-230711)
2. 카톡으로 받은 `Extinguisher_AK_model.unitypackage`를 Unity 창에 끌어다 놓고 Import
3. `Assets/C/Prefabs/Extinguisher`를 열어서 모델이 보이면 끝. 패키지를 안 넣으면 호스만 보이니까 그땐 `Extinguisher_Simple`을 쓰시면 됩니다

모델 폴더(`Assets/C/Models/Extinguisher_Store`)는 `.gitignore`에 들어 있어서 GitHub에 안 올라갑니다.

콜라이더 크기, 위치, Pivot, 호스 모양 같은 건 필요한 대로 바꾸셔도 됩니다. 바꾼 건 일일 보고에 한 줄만 남겨 주시면 다른 버전도 맞추겠습니다.

## 안내 UI (12/9 추가)
`Assets/C/Prefabs/TrainingUI` 하나를 스테이지 씬에 놓으면 됩니다. `cshFireTraining`이 여기 붙어 있고 UI 연결도 다 돼 있습니다.
- 모양: 받침대에 꽂힌 점검표 클립보드 (판 0.92m x 0.66m, 종이 위에 World Space Canvas)
- 위치: 프리팹 기준점이 받침대 바닥이라 **바닥(y=0)에 그대로** 놓으면 판 중심이 1.35m 높이에 옵니다. 시작 위치 앞 2m 정도 추천. 글자가 보이는 쪽이 -Z라서 플레이어가 +Z 방향을 보고 서 있으면 회전은 그대로 두시면 됩니다
- 불 개수: `Start Fire Count`를 스테이지 불 개수에 맞춰 주세요 (기본 3). 다르면 결과 화면이 안 뜨거나 일찍 뜹니다
- 바람: `Use Wind`, `Wind Direction` (바람이 불어가는 방향)
- 결과 화면을 다 보여주고 5초 뒤 씬을 다시 불러옵니다. 스테이지 씬이 Build Profiles의 Scene List에 있어야 됩니다
- 키보드 테스트 기능이 켜져 있으니 빌드 전에 `Debug Keys` 체크를 꺼 주세요
- 걸어 다녀도 글씨가 읽히게 안내판이 플레이어 쪽으로 천천히 돕니다. `cshLazyFollow`의 `Target`에 `XR Origin (XR Rig) > Camera Offset > Main Camera` 를 넣어 주세요 (XRI 리그 기준. 비워 두면 그냥 고정입니다)

## 불러주실 함수
| 언제 | 호출 |
|---|---|
| 핀 뽑힘 | `OnPinRemoved()` |
| 트리거 누름 (핀 안 뽑았어도) | `OnSprayStart()` |
| 분사 중 매 프레임 | `OnSpraying(분사 방향, 불 맞았는지, 거리)`, 안 맞으면 거리 `-1` |

핀을 안 뽑았는데 트리거를 눌러도 `OnSprayStart()`를 불러주시면 "안전핀을 먼저 뽑으세요" 안내랑 순서 감점은 제 쪽에서 합니다.

예시 (분사 중일 때, 이름은 편하신 대로):
```csharp
public cshFireTraining training;   // Inspector에서 TrainingUI 끌어다 넣기

// SphereCast 결과로
bool hit = (맞은 게 Tag "Fire");
training.OnSpraying(nozzle.forward, hit, hit ? hitInfo.distance : -1f);
```

점수가 어떻게 계산되는지는 `Docs/점수_규칙.md`에 있습니다.
