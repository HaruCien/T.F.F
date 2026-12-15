# T.F.F

VR 소화기 사용 체험 (Meta Quest 3S)
핀 뽑기 → 조준 → 누르기 → 쓸듯이 뿌리기를 직접 해보고 점수로 평가받는 훈련 콘텐츠

## 개발 환경
- Unity **6000.3.22f1** (URP)
- Meta XR SDK
- 대상 기기: Meta Quest 3S

## 처음 받을 때
1. 이 저장소를 Clone (GitHub Desktop 추천)
2. Unity Hub → **Add → Add project from disk** → 받은 `T.F.F` 폴더 선택
3. 처음 열 때는 Library 폴더를 새로 만드느라 시간이 좀 걸립니다

> Library, Temp, Logs 폴더는 `.gitignore`로 빠져 있습니다. 각자 PC에서 자동으로 생깁니다.

## 역할
| | 담당 |
|---|---|
| A | 소화기 잡기·핀·분사, 통합, Quest 빌드 |
| B | 불·연기·분사 이펙트, 공간, `cshFire` |
| C | 소화기 프리팹, UI, `cshFireTraining` (안내·점수·결과) |

## 규칙
- 스크립트 이름은 `csh`로 시작
- 불 오브젝트 Tag는 `Fire`
- 숫자 값은 전부 `public` (Inspector에서 조정)
- 결과물은 프리팹으로
- 스테이지 씬은 **A만** 수정
- 각자 작업은 자기 폴더에 (`Assets/C/` 처럼), 충돌 방지용
- `.meta` 파일도 꼭 같이 커밋

## 연결 함수 (이름 바꾸지 않기)
| 함수 | 호출하는 쪽 |
|---|---|
| `cshFire.TakeDamage(float amount)` | A |
| `cshFireTraining.OnPinRemoved()` | A |
| `cshFireTraining.OnSprayStart()` | A (트리거 누를 때마다, 핀 안 뽑았어도) |
| `cshFireTraining.OnSpraying(Vector3 sprayDir, bool hitFire, float distance)` | A (분사 중 매 프레임, 안 맞으면 distance = -1) |
| `cshFireTraining.OnFireOut()` | B |
| `cshFireTraining.OnFireSpread()` | B |
| `cshFireTraining.ShowMessage(string msg)` | 누구나 |
