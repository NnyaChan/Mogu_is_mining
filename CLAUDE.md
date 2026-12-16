# Mole_Game

B급 병맛 감성의 2D 채굴 게임. 매일 랜덤으로 생성되는 5층 광산을 파 내려가 광물을 캐고,
랜턴(=하루 시간)이 꺼지기 전에 지상으로 돌아와 광물을 팔고 장비를 사는 루프.

- 엔진: Unity 6000.5.9f1 (URP 2D)
- 입력: New Input System (`Assets/Settings/InputSystem_Actions.inputactions`, PlayerInput 이벤트 방식)
- 씬: `Assets/0. Scenes/StartScene.unity`(시작 화면, 세이브 슬롯 선택) → `Assets/0. Scenes/MainScene.unity`(게임. 하루가 끝나면 이 씬을 다시 로드)

## 기획 문서 (작업 전 관련 문서를 먼저 읽을 것)

| 문서 | 내용 |
| --- | --- |
| `Docs/00_Overview.md` | 컨셉, 핵심 루프, 하루 흐름 |
| `Docs/01_Player_Controls.md` | 조작, 이동, 벽타기, 조준 |
| `Docs/02_Mine_Map.md` | 층 구조, 랜덤 맵 생성, 층별 광물 개수 |
| `Docs/03_Blocks_Mining.md` | 블록 종류, 곡괭이 단계, 채굴 시간표 |
| `Docs/04_Lantern_Day.md` | 랜턴, 귀환, 암전 패널티, 구조 |
| `Docs/05_Economy.md` | 판매(까마귀), 정산, 인터넷 상점, 뉴스 시세 |
| `Docs/06_Items.md` | 영구 아이템, 소모 아이템, 인벤토리 |
| `Docs/07_UI.md` | HUD와 화면 목록 |
| `Docs/08_Balance.md` | 층별 기대 수입, 일차별 진행 목표 (약 15일) |
| `Docs/09_Save_Data_Test.md` | 세이브 데이터 구조(테스트용 임시안), 저장 시점, 저장 키 |
| `Docs/Roadmap.md` | 구현 현황, 다음 할 일, 결정이 필요한 항목 |

- 각 문서의 **"미정"** 표시는 아직 기획이 정해지지 않은 부분이다. 임의로 수치를 정하지 말고 사용자에게 먼저 물어볼 것.
- 기능을 구현하거나 기획이 바뀌면 `Docs/Roadmap.md`와 해당 문서를 함께 갱신할 것.

## 폴더 규칙

- 스크립트: `Assets/1. Scripts/<시스템>/` (Map, Mining, UI, ScriptableObject, Save, Economy, Interaction, Item). 매니저류는 `1. Scripts/` 바로 아래.
- 데이터 에셋(ScriptableObject): `Assets/3. Prefabs/ScriptableObject/` (`TestFloors.asset`, `TestBlockCatalog.asset`)
- 타일 에셋: `Assets/4. Materials/Floor/...`
- 폴더/파일 이름은 Unity 에디터에서 사용자가 직접 바꾼다. (이름 변경 시 `.meta`가 함께 따라가야 한다)

## 아키텍처 요약

- `GameManager`: 싱글톤 + DontDestroyOnLoad. 상태(Playing/Ending/Cutscene), `PlayerData` 보유(일차 `Day` 포함), 하루 종료(침대, 또는 지상 판정에서 랜턴 소진) → 암전(`BlackoutFader`, 다 어두워지면 `CrowFlyby` 까마귀. 검은 화면은 재로드까지 남아 정산·상점의 배경) → 정산 → 상점 → Day+1 → 자동저장(상점 화면에 "저장 중", 실패 시 `SaveFailPopup`으로 다시 시도) → 씬 재로드. 지하에서 랜턴이 꺼지면(조난) 하루를 끝내지 않고 `RescueRoutine`: 광물 절반 손실 → 암전(까마귀 없음) → 구조 청구서 팝업(`RescuePopupUI`, `UI/`) → 구출비용 즉시 차감 → 지상 `RescueSpot`(`Map/`)으로 이동·`SetInMine(false)` → `BlackoutFader.FadeIn` → 다시 조작(`RescuedToday`면 광산 재입장 불가) → 침대에서 자면 평소 흐름. 구출비용은 `rescueCostByFloor`(층별 배열, 랜턴이 꺼진 순간의 층 = `Floor.GetFloorIndex(ZoneDetector.Depth)`). 수동 저장/불러오기 키는 없다.
- `PlayerData` / `SaveSystem` / `ItemTable` (`Save/`): 세이브 대상 데이터, JSON 저장·불러오기(슬롯별 `persistentDataPath/saves/slot_{번호}.json`, 지금 슬롯은 `SaveSystem.CurrentSlot`. 슬롯 이름·저장 시각도 `PlayerData`에 저장), 소모 아이템 ID·최대 보유량. 곡괭이 단계는 `PlayerData.pickaxeLevel`이 기준.
- `TitleMenu` + `SaveSlotList` + `SaveSlotUI` + `SaveNamePopup` + `SaveDeletePopup` (`UI/`): 시작 화면(`StartScene`). 이어하기 → 슬롯 목록(이름/일차/저장 날짜. 이름은 생성 때만 정하고 변경 없음, 삭제 모드 → 확인 창 → `SaveSystem.DeleteSlot`) → 고른 슬롯으로 `MainScene` 시작. 새로하기 → 이름 입력 창 → `SaveSystem.CreateSlot(이름)`으로 새 슬롯 생성 후 시작 (비우면 파일N).
- `DebugMode`: 체크박스를 켜면 플레이 중 인스펙터에서 PlayerData·랜턴 값을 실시간 조정. 켠 실행은 `GameManager.IsDebugSession`이 되어 저장이 `save_debug.json`으로만 간다 (슬롯 파일 보호). 시작 화면을 거치지 않고 `MainScene`을 바로 실행하면 자동으로 켜진다 (`GameManager.StartedWithoutTitle`. 시작 화면 씬에 놓인 `GameManager`는 해당 없음). 빌드에서는 씬 체크 상태와 관계없이 항상 꺼진다.
- `Settlement` (`Economy/`) + `SettlementUI` + `SettlementSlotUI`: 정산 계산·반영(가격·아이콘은 `BlockCatalog`에서 읽음, `GameManager`가 카탈로그를 넘겨줌), 정산 화면(광물 한 종류 = 슬롯 프리팹 한 칸, 스크롤 목록 + 넘어가기 버튼). 획득 광물은 `MiningController.OnBlockMined` → `GameManager` → `PlayerData.todayMinerals`.
- `RandomMapGenerator`: Floor 에셋을 읽어 Tilemap에 `SetTile`로 맵 생성. 오브젝트 위치(`WorldToCell`)가 맵 좌상단 기준점이며, 맵 범위(`TopCellY`/`BottomCellY`/`LeftCellX`/`RightCellX`)는 Awake에서 계산된다.
- `BlockOutline` (`Map/`): 남은 블록 덩어리 바깥 테두리(블록과 맞닿은 빈 칸 쪽에 깖). 0.5칸 `LineMap`에 한 칸 = 사분면 4칸으로 깔며, `RandomMapGenerator.OnGenerated` 때 전체, `MiningController.OnBlockBroken` 때 주변 3x3을 다시 계산. 층별 타일은 `FloorData.outline`.
- `ZoneDetector`: 플레이어 깊이(Depth) 계산, 귀환 가능 구역 판정. 광산 입장 상태(`InMine`)는 `CaveEntrance`가 `SetInMine`으로 설정한다.
- `LanternManager` (`UI/`): `InMine`일 때만 시간 감소, 0이 되면 `GameManager.EndDay`. 랜턴 칸 UI 생성·갱신도 함께 담당. 남은 칸이 바뀌면 `OnSegmentsChanged` → `SkySwitcher`(`Map/`, 3칸 이하면 밤하늘).
- `TileBreaker`(조준 + 채굴 입력 `Player/Aim`·`Player/Mine`) → `MiningController`(누르고 있는 시간 계산, 파괴) → `BlockBreakEffect`(균열 애니메이션 + 파괴 파티클(그림은 층별 기본 흙 스프라이트), 마법봉 전용 파티클. 한 번 재생 후 지우기는 `OneShotParticle.Spawn`). 곡괭이로 캔 블록인지는 이벤트 중 `MiningController.BreakingWithTool`로 구분. 맵 참조(타일맵, Floor)는 `TileBreaker`의 읽기 전용 프로퍼티로 다른 스크립트에 제공한다.
- `BlockCatalog`(SO): 타일→블록 종류 매핑 + 곡괭이 단계별 채굴 시간표 + 광물 기본 가격표 + 광물 아이콘(`GetIcon`) + 화면 표시용 한글 이름(`GetDisplayName`). 값은 인스펙터에서 직접 관리한다 (코드에 기본값 채우기 기능을 두지 않는다).
- 입력은 모두 PlayerInput 이벤트로 받는다. `Mouse.current`/`Keyboard.current` 직접 읽기는 쓰지 않는다 (예외: `IdleReturnToTitle`의 방치 감지).
- `Inventory` (`Item/`) + `InventoryUI` + `InventorySlotUI` (`UI/`): 채굴 화면에 항상 보이는 소모 아이템 칸(씬에 고정 배치. 다이너마이트 칸은 토글로 Lv1~3 패널을 펼침, 눌러서 쓰는 6칸 `InventoryUI.slots` 순서 = `ItemTable.Consumables`). 칸 클릭 → `Inventory.TryUse`(하루 진행 중·광산 안·보유량 확인 → 효과 → 1개 소모 → `OnItemCountChanged`). 아이템별 효과는 `Inventory.ApplyEffect`에서 나뉜다: 보조배터리 → `LanternManager.RestoreSegments`, 에너지 음료·커피 → `BuffManager`(`Item/`, 지속 효과 배율을 `MiningController`·`PlayerManager`가 읽음), 다이너마이트 → `DynamiteThrower`(`Item/`, 던지기 애니메이션 → 다이너마이트 이미지가 마지막으로 보인 위치(`PlayerManager.TryGetThrownDynamitePosition`)에서 폭발 이펙트 + 범위 파괴는 `MiningController.BreakBlock`). 클로는 `PlayerManager.ClimbSpeed`가 `PlayerData.clawLevel`로 계산. 효과 수치는 `ItemCatalog`(SO, `GameManager.ItemCatalog`로 접근, 상점 때 가격 등 항목 추가). 인벤토리(칸·토글·펼친 패널) 위에서 누른 클릭은 `TileBreaker`가 채굴로 보지 않는다.
- `Shop` (`Economy/`) + `ShopUI` + `ShopSlotUI` (`UI/`): 정산 다음에 여는 인터넷 상점. 품목은 `ItemCatalog.shopItems`(목록 순서 = 화면 순서). 1개씩 구매, 소지금 이하만, 곡괭이·클로는 다음 단계 한 줄만 보임. 산 물건은 `PlayerData.pendingOrders` → 다음 날 `GameManager.OnSceneLoaded`에서 `Shop.Deliver`로 지급. "저장 중"은 상점 화면(`ISavingIndicator`)이 표시. 상점 화면의 소모 아이템 보유 개수는 `ItemCountUI`(`UI/`, 보기 전용, 보유량 + 배송 대기, `ShopUI.OnPurchased`로 갱신). 최대 보유량은 없다. 엔딩 아이템 `meteor`(운석 파괴)는 배송 없이 `PlayerData.endingSeen`을 켜고, `ShopUI`가 그 자리에서 `EndingCutscene`(`UI/`, Animator 상태 재생)을 재생하고 마지막 장면 위로 엔딩 전용 암전(`blackoutAnimator`, 같은 `Blackout_Out` 컨트롤러)을 재생한 뒤 "저장 중" 없이 다음 날로 넘긴다. 한 번만 구매. 엔딩 뒤 배경은 `EndingBackground`(`Map/`)가 씬이 열릴 때 바꾼다.
- `AudioManager`: 싱글톤 + DontDestroyOnLoad. BGM·효과음(걷기/벽타기 반복, 광석 깨기, 다이너마이트 단계별 크기, 버튼 클릭, 까마귀). 소리는 인스펙터에서 교체. 씬이 열릴 때 `PlayerManager`·`MiningController.OnBlockBroken`·`DynamiteThrower.OnExploded`·`BlackoutFader.OnCrowSpawned`·씬의 모든 Button에 연결 (실행 중 만든 버튼은 `RegisterButtons`).
- `SettingsMenu` (`UI/`): 게임 씬 설정 창. ESC(임시, `Player/Pause`)로 열고 닫으며 열려 있으면 `GameManager.SetPaused`(timeScale 0, `IsPlaying` false). 배경음/효과음 크기는 `AudioManager.BgmVolume`/`SfxVolume`(PlayerPrefs). 메인화면으로 → 저장 안 됨 안내 → `GameManager.ReturnToTitle`.
- `PlayerInteractor` + `Interactable` (`Interaction/`): E키로 주변 트리거 영역을 찾아 실행. `CaveEntrance`(지상↔광산 이동), `Bed`(일차 종료), `EventSign`(오늘 시세 이벤트가 있으면 `MarketEventUI` 창 열기, 열려 있는 동안 `SetPaused`).
- `MarketEventCatalog`(SO) + `MarketEvents` (`Economy/`): 시세 이벤트 목록·발생 규칙, 게임 씬이 열릴 때 그날 이벤트를 골라 `GameManager.TodayMarketEvent`에 둔다(슬롯 시드 `PlayerData.marketSeed` + 일차로 고정, 기록은 `PlayerData.marketEventHistory`). 이벤트 광물은 그날 정산에서 이벤트 가격(`Settlement.Calculate`).
- `PlayerManager`: 좌우 이동, 벽타기(스페이스바), 순간이동, 바닥·벽타기 가능 판정. 일차 종료 연출 중에는 입력이 멈춘다. 벽타기 진입 시 점프(`IsClimbJumping`: `Back_Jump` 제자리 클립 + 코드가 위로 이동, 그동안 이동·채굴·E키·다이너마이트 불가). 다른 스크립트는 `PlayerManager`만 본다 (`BeginThrow`/`EndThrow`, `IsThrowing` 등).
- `PlayerAnimation`: `PlayerManager`와 같은 오브젝트. 앞/뒷모습 모델 전환, 좌우 반전, Animator 파라미터 전달, 채굴 애니메이션 단계·반복, 던지기·대기·점프 클립 재생(클립 길이 반환), 곡괭이 단계별 `Weapon` 스프라이트(`ItemCatalog.pickaxeSprites`), 던질 때 손에 든 다이너마이트 단계별 스프라이트(`ItemCatalog.dynamiteSprites`), Lv6 마법봉 전용 채굴 애니메이션(`L_/R_Front_Magic`, `Back_Magic`), 너무 빠른 채굴은 `Front_/Back_Mine_Fast`(마법봉과 같이 원래 속도로 이어 재생). `PlayerManager`가 한 방향으로만 부르고, 채굴 시작(`MiningController.OnMiningStarted`)은 직접 구독한다.
- `CutscenePlayer` (`UI/`): 컷신 재생 공통 부모 (root 켜기 → Animator 상태 재생 → 컷신 전용 암전). `EndingCutscene`과 `OpeningCutscene`이 상속한다.
- `OpeningCutscene` (`UI/`): 시작 컷신. 새로하기(`TitleMenu` → `OpeningCutscene.Requested`)로 게임 씬에 들어왔을 때만 재생, 재생 중 `GameState.Cutscene`(입력·방치 타이머 정지. 설정 창은 열 수 있고 열면 컷신·암전도 멈춤), 끝나면 서서히 걷히고 `OnFinished` → `TutorialManager` 시작.
- `TutorialManager` (`UI/`): 1일차에만 동작하는 튜토리얼 (시작 컷신이 있으면 끝난 뒤 시작). 단계별로 안내 오브젝트(WASD·화살표·가이드창·클릭 유도 2개·스페이스바·아이템/랜턴 강조 테두리)를 켜고 끄고 가이드창 문구를 바꾼다. 클릭은 PlayerInput `Player/Mine` → `OnClick`. 세이브 저장 없음.
- 시스템 간 연결은 `event Action` + `FindAnyObjectByType`로 느슨하게 연결되어 있다. 이 방식을 따를 것.

## Unity 작업 방식

- Claude는 Unity 에디터를 직접 실행하거나 볼 수 없다. 스크립트 수정 후 사용자가 Unity로 돌아가 컴파일/플레이 테스트한다.
- **Unity 파일은 읽기만 한다.** 씬(`.unity`), 프리팹(`.prefab`), 에셋(`.asset`, ScriptableObject 포함), `.meta`, `ProjectSettings/`, `Packages/` 등 Unity가 관리하는 파일은 내용 확인용으로만 읽고 절대 수정·생성·삭제하지 않는다 (sed, 스크립트 등 간접 수정도 금지). Claude가 바꾸는 것은 `.cs` 스크립트와 문서(`.md`)뿐이다. 씬 배치·컴포넌트 추가·인스펙터 연결이 필요하면 사용자에게 할 일을 안내한다.
- 컴파일 에러나 런타임 로그 확인이 필요하면 Editor.log를 읽을 것:
  - Windows: `%LOCALAPPDATA%\Unity\Editor\Editor.log`
- 새 스크립트는 `Assets/` 아래에 만들어도 된다 (`.meta`는 Unity가 자동 생성). 단, 기존 파일의 **이름 변경·이동은 하지 말 것** (`.meta`가 따로 놀아 참조가 깨진다). 필요하면 사용자에게 Unity에서 하도록 안내.
- 스크립트 작성 후에는 사용자가 해야 할 에디터 작업(오브젝트에 컴포넌트 붙이기, 인스펙터 연결, PlayerInput 이벤트 연결 등)을 단계별로 정리해서 알려줄 것.
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`는 Unity 자동 생성 폴더이므로 읽거나 수정하지 말 것.

## 코드 규칙

- 주석은 한국어. 클래스/메서드/프로퍼티 PascalCase, 필드 camelCase, 인스펙터 노출은 `[SerializeField]` private 우선.
- 맵 타일은 반드시 Tilemap `SetTile`로 처리. 블록을 개별 프리팹으로 만들지 말 것.
- 디버그 로그는 `[시스템명] 내용` 형식 (예: `[랜턴] 남은 칸: 3/10`).
- `.meta`, `.unity`, `.prefab`, `.asset` 파일은 읽기만 하고 편집하지 말 것 (→ "Unity 작업 방식"의 읽기 전용 규칙).
- `BlockType` enum 순서는 채굴 시간표의 열 순서이므로 바꾸지 말 것.
