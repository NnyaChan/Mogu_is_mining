# 로드맵

> 기능을 구현하거나 기획이 바뀌면 이 문서를 갱신할 것.

## ✅ 구현 완료

- [x] 5층 랜덤 맵 생성 (Tilemap, 층별 광물 min~max)
- [ ] 흙 바리에이션 (`FloorData.soilTiles`): 광물을 깔고 남은 칸을 흙 종류 수로 똑같이 나눠 섞어 깖. 코드 완료, 에셋 연결·플레이 테스트 대기 (비어 있으면 기존 `soilTile` 하나로 채움). `BlockCatalog` 타일 등록도 종류별 칸(`soilTiles`, `stoneTiles` …)으로 나눔 → 다시 연결 필요
- [x] 블록 테두리 (`Map/BlockOutline`): 남은 블록(흙·광물) 덩어리 바깥에 두르는 테두리(블록과 맞닿은 빈 칸 쪽에 깖. 안쪽을 깎는 방식을 거쳐 바깥 방식으로 확정). 0.5칸 LineMap에 한 칸 = 사분면 4칸으로 깔고, 블록이 깨지면 주변 3x3만 다시 계산. 층별 타일은 `FloorData.outline`. 씬 연결·테스트 완료. 층별 타일은 1~2층만 연결 (→ 아래 "정리 필요")
- [x] 플레이어 좌우 이동, 벽타기(스페이스바, 파낸 공간 안에서만)
- [x] 벽타기 시작 점프 (스페이스바만 눌러 시작, `Back_Jump` 제자리 클립 + 코드 이동(`FixedUpdate`), 높이 `climbJumpHeight`·곡선 `climbJumpCurve`, 점프 중 이동·채굴·E키·다이너마이트 불가. 플레이 테스트 완료)
- [x] 마우스 8방향 조준 + 포인터
- [x] 누르고 있기 채굴, 곡괭이 단계별 채굴 시간표 (BlockCatalog)
- [ ] 흙 채굴 시간을 층별 → 1층 기준값 전체 적용으로 변경 (`BlockCatalog.GetMiningTime`, 2026-12-10). 곡괭이 단계별 층 제한은 유지 (`soilTimes`의 -1 칸 = 그 층의 흙·광물 채굴 불가, 예전 시트 기준). 플레이 테스트 전
- [x] 채굴 균열 애니메이션
- [ ] 블록 파괴 파티클 (`Effect` 프리팹, 코드 완료 · 씬 연결/테스트 필요). 층별 기본 흙 스프라이트로 그림 교체 (2026-12-11, 코드 완료 · 플레이 테스트 전)
- [x] 깊이/구역 판정 (광산 진입, 상단 4칸 귀환 구역)
- [x] 정산 화면 흐름 (`SettlementUI`): "정산 중" 문구(`settlingObject`)를 2초(`settlingSeconds`) 보여 준 뒤 끄고, 오늘 획득 금액이 있으면 정산 화면(`resultScreen`), 없으면 빈 화면(`emptyScreen`)을 켠다. 넘어가기를 누르면 켰던 오브젝트(문구·화면·버튼)를 끄고 다음으로. 패널은 씬 재로드로 사라진다. (2026-12-11부터 암전·까마귀가 정산보다 먼저 재생되고, 검은 화면이 정산·상점 뒤에 남는다) 넘어가기 버튼은 평소 꺼 두고 화면이 켜질 때 함께 켠다. 정산 화면의 "저장 중"과 `emptyMessage`는 삭제. MainScene 연결 완료
- [ ] 사운드 (`AudioManager`, 싱글톤 + DontDestroyOnLoad): 기본 BGM(일차가 바뀌어도 끊기지 않음), 걷기·벽타기(움직이는 동안 반복, `PlayerManager.IsWalking`/`IsClimbMoving`), 광석 깨기(`MiningController.OnBlockBroken`, 다이너마이트로 부서진 블록은 제외), 다이너마이트 폭발(`DynamiteThrower.OnExploded`, 단계별 크기 `explosionVolumes`), 버튼 클릭(씬의 모든 Button + 상점 칸은 `RegisterButtons`), 까마귀 울음(`BlackoutFader.OnCrowSpawned`). 소리·크기는 인스펙터에서 교체. 코드 완료 · `AudioManager` 프리팹 StartScene·MainScene 배치 완료. **미완성: 소리 파일 미연결** (프리팹 인스펙터에 클립을 넣은 뒤 테스트 필요)
- [x] 카메라 경계 교체 (`CameraBoundsSwitcher`: `ZoneDetector.OnInMineChanged`를 받아 `CinemachineConfiner2D`의 경계를 지상용/광산용 콜라이더로 바꿈. 지상에서는 지상만, 광산 안에서는 광산만 보임. MainScene에 지상/광산 경계 콜라이더 제작·연결 완료)
- [x] 랜턴 (동굴로 광산에 입장한 뒤 10초/칸 감소) + UI
- [x] 낮/밤 하늘: 랜턴 3칸 이하면 밤하늘 (`Map/SkySwitcher.cs`)
- [x] 랜턴 소진 → 암전 → 다음 날 (씬 재로드)
- [x] 깊이 게이지 UI
- [x] 캐릭터 애니메이션 (앞/뒷모습, 대기·이동·벽타기·채굴, 채굴 애니메이션 재시작 + 채굴 시간에 맞춘 속도). 채굴 애니메이션은 채굴 시간에 따라 단계별로 고른다 (`PlayerAnimation.frontMineTiers`/`backMineTiers`, 기본: 0.4초 이하 가볍게 툭 `Front_Mine_C`/`Back_Mine_A`, 0.8초 이하 보통 `Front_Mine_A`/`Back_Mine`, 그보다 느리면 크게 `Front_Mine_B`/두 번 치기 `Back_Mine_B`). 고른 클립을 '채굴 시간 ÷ 클립 길이'(반올림)번 반복해 느린 블록일수록 여러 번 친다. 애니메이션 코드는 `PlayerManager`에서 `PlayerAnimation`으로 분리함 (분리 후 플레이 테스트 전)
- [ ] 손에 든 도구: 곡괭이 단계별 `Weapon` 스프라이트(`ItemCatalog.pickaxeSprites`), Lv6 마법봉 전용 채굴 애니메이션(앞모습 `R_Front_Magic` 좌우 공용 / `Back_Magic`, 채굴 시간과 별도로 원래 속도 재생, 한 번 재생 중 여러 블록 파괴 가능, 버튼을 떼면 바로 종료) + 마법봉 전용 파괴 이펙트(`BlockBreakEffect.magicBreakParticlePrefab`). 너무 빠른 채굴(클립을 `maxMineAnimSpeed`배보다 빠르게 틀어야 하는 블록)은 `Front_Mine_Fast`/`Back_Mine_Fast`를 채굴 시간과 별도로 원래 속도 재생 (2026-12-11, 마법봉과 같은 방식. 컨트롤러에 상태 추가 필요). 코드 완료, 에디터 작업(Weapon 오브젝트·클립 경로·마법봉 상태 Speed 파라미터·스프라이트 연결)·플레이 테스트 전
- [x] 세이브 (`1. Scripts/Save/`: `PlayerData`, `SaveSystem`, `ItemTable`). 일차/소지금/곡괭이/클로/아이템/배송 주문 저장, 일차 종료 시 자동저장 (임시 키 F5/F9/F12는 삭제), 곡괭이 단계는 `PlayerData.pickaxeLevel` 기준 (→ `09_Save_Data_Test.md`)
- [x] 해당 일차의 획득 광물 저장 (`MiningController.OnBlockMined` → `GameManager` → `PlayerData.todayMinerals`, 흙 제외)
- [x] 일차 기능: 랜턴 소진 → 암전 → Day+1 → 자동저장 → 씬 재로드. 지상(광산 밖)에서 랜턴이 닳지 않아 하루가 끝나지 않는 것은 **정상(의도된 설계)**. 까마귀 회수·귀가/취침 등 나머지는 연출 영역이라 아래 "순서 목록에 없는 것"으로 이동
- [x] 광물 정산 (`BlockCatalog` 에셋의 가격표, `Settlement` 계산, `SettlementUI` 정산 화면 + `SettlementSlotUI` 광물 한 칸 프리팹을 스크롤 목록으로 표시, 아이콘은 `BlockCatalog.mineralIcons`, 넘어가기 버튼). 일차 종료 시 정산 → 소지금 반영 → 광물 목록 비움 → 저장 → 암전. 정산 화면이 씬에 없으면 자동 정산. 정산·암전 중에는 캐릭터 이동/방향 전환/벽타기 입력이 멈추고 조준 포인터가 숨겨진다
- [x] 세이브 슬롯 + 시작 화면 (`UI/TitleMenu`, `UI/SaveSlotList`, `UI/SaveSlotUI`, `UI/SaveNamePopup`): `StartScene`에서 이어하기(슬롯 목록에서 선택)/새로하기(이름 입력 창 → 새 슬롯, 빈 칸에 안내문구 "파일 명을 정해주세요", 클릭해야 입력 시작, 비우면 파일N)/종료. 슬롯마다 파일 이름(새로하기 때만 정함, 기본 파일1·파일2…), 일차, 저장 날짜(현실 시간) 표시. 저장은 슬롯별 `saves/slot_{번호}.json`. 불러오기 화면의 삭제 모드 → 슬롯 선택 → 확인 창(`UI/SaveDeletePopup`, 슬롯 칸 미리보기)으로 세이브 삭제 (→ `09_Save_Data_Test.md`)
- [x] 일차 표시 UI (`UI/DayDisplay.cs`): 씬의 TMP 텍스트에 현재 일차를 표시한다. GameManager는 씬 재로드 후에도 남아 씬 UI 참조가 끊기므로, 텍스트 연결은 씬 쪽 컴포넌트가 맡는다. DebugMode로 일차를 바꾸면 바로 반영된다

- [x] 디버그 모드 (`1. Scripts/DebugMode.cs`): 체크박스를 켜면 플레이 중 인스펙터에서 곡괭이/클로 단계, 소지금, 일차, 랜턴 남은 시간·정지를 실시간 조정. `MiningController`의 곡괭이 슬라이더는 제거 (곡괭이 단계는 `PlayerData.pickaxeLevel`만 기준). 디버그 모드를 켠 실행에서는 저장이 `save_debug.json`으로만 가서 지금 슬롯의 세이브 파일이 보호된다 (→ `09_Save_Data_Test.md`). 시작 화면 없이 `MainScene`을 바로 실행하면 디버그 모드가 자동으로 켜진다 (가장 최근 슬롯 데이터를 읽기만 함, 슬롯 파일 생성 없음)
- [x] 상호작용 (`1. Scripts/Interaction/`): E키로 주변 오브젝트 실행. 지상 동굴 ↔ 광산 안 동굴 이동(`CaveEntrance`), 침대 → 일차 종료(`Bed`, 새 하루는 `Bed.wakeUpPoint` 기상 위치에서 시작). 타일맵은 그림만 맡고, 판정은 `Interactable` 레이어의 트리거 영역이 맡는다. 범위 안에 들어가면 그 대상의 E키 안내(`Interactable.prompt`, 비우면 안내 없음)를 켜고 벗어나면 끈다(`PlayerInteractor.Update`, 대상이 바뀔 때만 SetActive. 입력이 멈춘 동안·이벤트 없는 날의 표지판(`CanInteract`)은 안내 없음)
- [x] 조난 처리: 지하(`Zone.Underground`)에서 랜턴이 꺼지면 오늘 광물을 종류별로 절반만 남기고(내림, 3개 → 1개, `Settlement.ApplyRescuePenalty`), 구출비용을 뺀다(랜턴이 꺼진 순간의 층 기준 1~5층 5/15/30/50/75G, `GameManager.rescueCostByFloor`, 인스펙터에서 수정). 소지금은 마이너스 가능(한도 없음)
- [ ] 조난 구조 흐름 (2026-12-11, 코드 완료·씬 연결/테스트 전): 랜턴 소진(지하) → 암전 → 구조 청구서 팝업(`RescuePopupUI`: 구출비용 + 사라진 광물, NEXT) → 구출비용 즉시 차감 → 지상 잔디밭(`RescueSpot`)에서 눈을 뜸 → 광산 재입장 불가 → 직접 침대로 가서 자면 정산·상점 (→ `04_Lantern_Day.md`)
- [x] 일차 종료 저장 흐름: 정산 → 넘어가기(정산 화면 닫힘) → 상점 → 넘어가기 → 상점 화면에 "저장 중"(`ShopUI.savingText`, 최소 0.5초) → 저장 → 화면을 끄지 않고 바로 씬 재로드 (상점을 먼저 끄면 재로드 전 한 프레임 동안 정산 패널이 비쳐 보여서 2026-12-11 변경). (암전은 2026-12-11부터 일차 종료 직후, 정산 전) 저장에 실패하면 저장 실패 팝업(`UI/SaveFailPopup`: 뒷 배경 + 안내 TMP + 다시 시도 버튼)을 띄우고 성공할 때까지 다시 시도 (돌아가기 버튼 없음). 팝업이 씬에 없으면 에러 로그만 남기고 진행. 팝업이 떠 있는 동안 `IdleReturnToTitle` 방치 타이머는 멈춘다 (`SaveFailPopup.IsAnyOpen`). StartScene의 새로하기도 슬롯 생성(`SaveSystem.CreateSlot`, 실패 시 null)에 실패하면 같은 팝업으로 다시 시도하고, 팝업이 없으면 게임을 시작하지 않는다 (`TitleMenu`)
- [x] 암전 애니메이션: `BlackoutFader.animator`의 기본 상태(Entry에 연결된 상태, 이름 무관)를 0초부터 한 바퀴 끝까지 재생한 뒤 까마귀 → 정산 → 상점 → 저장 → 씬 재로드. 새 일차 시작 시 밝아지는 연출은 없음(바로 밝은 화면). Animator가 없으면 암전 없이 넘어간다 (투명도 페이드 코드와 `GameManager.blackoutSeconds`는 삭제)
- [x] 암전 까마귀 연출 (`UI/CrowFlyby`, `BlackoutFader.crowPrefab`): 완전히 암전된 뒤 까마귀(`Crow` 프리팹, `Crow_Fly` 루프)가 화면 세로 가운데를 오른쪽 밖 → 왼쪽 밖으로 지나가고, 꼬리(`Crow_Trail`, 애니메이션으로 켜고 끔)와 회전까지 포함해 화면을 완전히 벗어나면 정산으로 넘어간다. 오늘 획득액이 0인 날은 까마귀 없이 암전 후 바로 정산(`FadeOut(withCrow)`). Overlay 암전 위에 그리기 위해 실행 시 SpriteRenderer를 UI Image로 바꿔 암전 이미지의 자식으로 넣는다 (이동은 `Update`에서 직접 계산 → 아래 "수정 필요" 참고)

- [ ] 획득 광물 팝업 (`UI/MineralPickupFeed` + `UI/MineralPickupPopupUI`, 2026-12-11): `MiningController.OnBlockMined`(흙 제외, 다이너마이트 포함) → 우측 상단 컨테이너 아래에서 위로 광물 아이콘(`GameManager.BlockCatalog.GetIcon`) + "+ N" 팝업. 같은 종류 0.3초 안이면 합침, 여러 종류는 순서대로 하나씩(앞 팝업이 `spawnSpacing` 100px 올라간 뒤 다음, 겹치지 않음), 최대 4개(넘으면 오래된 것부터 지움). 수치는 인스펙터. 코드 완료, **씬 배치·프리팹 연결·플레이 테스트 전**
- [ ] 설정 창 (`UI/SettingsMenu`): ESC(임시 키, PlayerInput `Player/Pause`)로 열고 닫음. 열려 있는 동안 일시정지(`GameManager.SetPaused` → `Time.timeScale = 0` + `IsPlaying` false). 배경음/효과음 크기 슬라이더(`AudioManager.BgmVolume`/`SfxVolume`, 항목별 크기에 곱함, PlayerPrefs 저장), 계속하기, 메인화면으로 → 저장 안 됨 안내 창(메인화면으로 = `GameManager.ReturnToTitle` / 게임으로 돌아가기 = 안내 창만 닫고 설정 창으로). 일시정지 중 누른 클릭은 채굴로 이어지지 않음(`TileBreaker`). 코드 완료, **입력 액션 추가·씬 배치·플레이 테스트 전**. 설정 창 아트·정식 키는 미정
- [ ] 1일차 튜토리얼 (`UI/TutorialManager`): 단계(이동 → 땅 파기 → 벽타기 → 아이템 → 랜턴 → 침대 → 끝)마다 안내 오브젝트를 켜고 끄고 가이드창 문구를 바꾼다 (→ `07_UI.md`). 진행 조건: 광산 입장(`ZoneDetector.OnInMineChanged`), `ZoneDetector.Depth >= digDepth(3)`, 벽타기 성공(`PlayerManager.IsClimbing && !IsClimbJumping`), 인벤토리 위 좌클릭(`InventoryUI.IsPointerOver`), 좌클릭(PlayerInput `Player/Mine` → `OnClick`). 클릭으로 넘어가는 단계(아이템·랜턴·침대)에서는 곡괭이 채굴 불가(`TutorialManager.BlocksMining` → `TileBreaker`, 단계를 넘긴 클릭의 프레임도 막음). 클릭 유도 오브젝트는 땅 파기용/아이템용 두 개를 따로 배치. 문구는 인스펙터에서 수정. 가이드창은 아이템 단계에서 `guideItemAnchor`, 침대 단계에서 `guideCenterAnchor` 위치로 옮기며, 랜턴 단계에서 원래 위치(시작 때 기억)로 돌아온다. 코드 완료, **씬 배치·PlayerInput 이벤트 연결·플레이 테스트 전**

## 🔜 개발 예정 순서 (사용자 확정)

> 이 순서대로 진행한다. 순서를 바꾸자고 제안할 수는 있지만 임의로 건너뛰지 말 것.
> 각 항목의 "포함 범위"는 해당 단계에서 같이 처리하면 좋은 것들.

> 완료된 항목(캐릭터 애니메이션, 세이브, 획득 광물 저장, 광물 정산, 조난 처리)은 위 "구현 완료"로 옮기고, 남은 항목의 번호를 1번부터 다시 매겼다. README의 개발 예정 표와 번호가 같다.

1. [ ] **일차 기능** (진행 중)
   - 완료: 침대(또는 지상 판정에서 랜턴 소진) → 암전 + 까마귀 → 정산 → 상점 → 저장 중 표시 + 자동저장(실패 시 다시 시도 팝업) → 씬 재로드 (위 "구현 완료" 참고)
   - 남은 것: 지상 귀환 → 까마귀 회수 → 귀가/취침 연출과 지상 맵 (아래 "순서 목록에 없는 것" 참고)
2. [ ] **인벤토리 기능** (진행 중)
   - 완료: 채굴 화면에 항상 보이는 소모 아이템 칸(`InventoryUI` + `InventorySlotUI`. 다이너마이트 칸은 토글로 Lv1~3 패널을 펼치고 합산 개수 표시, 사용·광산 퇴장 시 패널 닫힘), 칸 클릭 → `Inventory.TryUse`(하루 진행 중 + 광산 안 + 보유량 확인 후 1개 소모), 칸은 씬에 고정 배치, 칸 위 클릭은 채굴로 이어지지 않음(`TileBreaker`), DebugMode에서 아이템 개수 조정
   - 완료: 받은 아트로 MainScene 배치(`Item_list` 아래 칸 4개) + 플레이 테스트 (2026-12-04). 다이너마이트 합산 0개면 칸 비활성화(아이콘 어둡게 + 토글 잠금)
   - 남은 것: 사용 불가 안내 문구
3. [ ] **인터넷 쇼핑**: 곡괭이 강화 + 아이템 구입 (**미완성**: 코드 완료 2026-12-04, 상점 아트 수급 문제로 씬 배치·테스트 전. 상점 화면이 씬에 없으면 상점을 건너뛰고 바로 저장하므로 게임 진행은 문제없음)
   - 완료: 정산 → 상점 → 저장 흐름(`GameManager`), 품목 데이터 `ItemCatalog.shopItems`, 계산 `Economy/Shop`(1개씩 구매, 소지금 이하만, 곡괭이·클로는 앞 단계부터 순서대로 여러 단계 가능), 화면 `UI/ShopUI` + `UI/ShopSlotUI`(보유 골드, 품목 목록, 넘어가기, "저장 중"), 다음 날 시작 때 배송 대기 목록 지급(`Shop.Deliver`, 인벤토리 칸 갱신). 최대 보유량 폐지
   - 완료: `TestItemCatalog` 에셋에 14개 품목 아이콘 연결
   - 완료 (2026-12-11, 코드): 엔딩 아이템 "운석 파괴"(`ItemTable.Meteor` = `meteor`). 사는 즉시 엔딩 컷신(`UI/EndingCutscene`, Animator 상태 재생) → 마지막 장면 그대로 암전 → "저장 중" 없이 저장 → 다음 날 계속. 한 번만 구매(`PlayerData.endingSeen`, 상점 줄 숨김). 엔딩 후 배경 전환(`Map/EndingBackground`)
   - 남은 것: Unity 에디터 작업 (→ 아래 "Unity 에디터에서 적용할 작업"의 A, C)
4. [ ] **아이템별 개별 기능** (씬 연결·플레이 테스트 완료 2026-12-04. 남은 것은 아트·안내 문구)
   - 완료: 클로(벽타기 속도 × 클로 배율, `PlayerManager.ClimbSpeed`), 보조배터리(랜턴 3칸 회복, 가득 차 있으면 소모 안 함, `LanternManager.RestoreSegments`), 효과 수치 에셋 `ItemCatalog`(`GameManager.itemCatalog`로 연결, 상점 때 가격 등 항목 추가), `BuffManager`(지속 효과 남은 시간·배율, 효과 중 다시 쓰면 시간 추가) + 에너지 음료(20초, 채굴 시간 ÷1.2) / 커피(10초, 걷기·벽타기 ×1.2)
   - 완료: 다이너마이트 Lv1~3 (`Item/DynamiteThrower`: 채굴 취소 + 던지기 애니메이션(발밑 그림 표시 없음, 손에 든 다이너마이트는 단계별 스프라이트 `ItemCatalog.dynamiteSprites` — 코드 완료, 스프라이트 연결·플레이 테스트 전) → 애니메이션이 끝나면 다이너마이트 이미지가 마지막으로 보인 위치의 칸 중심 원형 범위 파괴 + 폭발 이펙트(`explosionEffectPrefab`, 중심 칸 정중앙, 크기 = 파괴 지름 + 1(2r+2칸, 반경 0이면 2칸, 기준 `effectBaseDiameter`), 사용 불가 층에서도 나옴. 코드 완료 2026-12-11, 프리팹 연결·플레이 테스트 전), 광물 획득. 사용 불가 층은 소모만. 던지는 동안 이동·벽타기·E키·채굴 불가, 다이너마이트 중복 사용 불가)
   - 남은 것: 폭발 이펙트 프리팹 연결·테스트, 사용 불가 안내 문구
   - 다이너마이트 확정 사항 (2026-12-03): 던지기 애니메이션이 끝난 뒤 폭발, 던지기부터 폭발까지 플레이어 이동 불가, 폭발 중심 = 사용한 칸 → 2026-12-11 다이너마이트 이미지가 마지막으로 보인 위치로 변경
5. [ ] **뉴스 (시세 변동 기능)**
   - 완료 (2026-12-09, 코드): 광산 입구 옆 표지판 상호작용(`Interaction/EventSign`) → 시세 이벤트 창(`UI/MarketEventUI`: 이벤트 그림·하단 문구·상승/하락 표시 이미지, E키/ESC로 닫기(2026-12-11), 이벤트 여부에 따라 표지판 타일 교체(2026-12-11), 열려 있는 동안 일시정지, 이벤트 없는 날은 반응 없음), 이벤트 데이터 `MarketEventCatalog`(SO, 8종 초기값), 그날 이벤트 선택 `Economy/MarketEvents`(4일차 확정, 이후 1/4, 20일차까지 중복 없음, 최근 10일 최대 3개, 슬롯 시드로 고정), 발생 기록 저장(`PlayerData.marketEventHistory`), 정산 가격 반영
   - 남은 것: Unity 에디터 작업 (→ 아래 "Unity 에디터에서 적용할 작업"의 B)
6. [ ] **구매한 물건 획득 연출** (풍선 배송)
7. [ ] **빌드 테스트 및 오류 수정**

### 🛠 Unity 에디터에서 적용할 작업

> 코드는 끝났고 에디터에서 사용자가 해야 하는 일만 모은 목록. 끝나면 체크하고 해당 항목을 "구현 완료"로 옮긴다.

#### A. 인터넷 상점 (3번)

- [ ] **상점 칸 프리팹**: 루트에 `ShopSlotUI`, 자식으로 아이콘 Image / 이름 TMP / 가격 TMP / 설명 TMP(선택) / 구매 Button → 인스펙터 연결
- [ ] **상점 화면 배치** (MainScene Canvas): 패널(평소엔 꺼 둠) 안에 보유 골드 TMP, Scroll View(Content에 Vertical Layout Group + Content Size Fitter 권장), 넘어가기 버튼, "저장 중" 텍스트(선택, 꺼 둠)
- [ ] **`ShopUI` 연결**: 켜져 있는 오브젝트에 `ShopUI`를 붙이고 `panel` / `moneyText` / `slotPrefab` / `content` / `nextButton` 연결 (`scrollRect`, `savingText`는 선택). 필수 4개(`panel`·`nextButton`·`slotPrefab`·`content`) 중 하나라도 비면 상점을 건너뛴다
- [ ] **플레이 테스트** (DebugMode로 소지금 올려서): 정산 → 상점 전환, 구매 시 골드 차감, 곡괭이·클로는 다음 단계 한 줄만 보임, 돈 부족 시 구매 버튼 꺼짐, 넘어가기 → "저장 중" → 씬 재로드, 다음 날 아이템·곡괭이/클로 단계 지급과 인벤토리 칸 갱신

#### C. 엔딩 (3번)

- [ ] **엔딩 컷신 배치** (MainScene): 상점보다 위에 그려지는 컷신 오브젝트(평소엔 꺼 둠) + Animator(엔딩 상태, 반복 끔). 켜져 있는 오브젝트에 `EndingCutscene`을 붙이고 `root` / `animator` / `stateName` 연결. 컷신 root의 맨 아래 자식으로 엔딩 암전 오브젝트(Image + Animator `Blackout_Out.controller`, 평소엔 꺼 둠, `BlackoutFader`는 붙이지 않음)를 만들어 `blackoutAnimator`에 연결. 저장 실패 팝업은 Hierarchy에서 컷신보다 아래(나중 순서)에 둘 것
- [ ] **배경 전환**: 켜져 있는 오브젝트에 `EndingBackground`를 붙이고 `beforeEnding`(기존 배경 타일맵) / `afterEnding`(새 배경 타일맵) 연결
- [ ] **플레이 테스트**: DebugMode로 소지금을 올려 운석 파괴 구매 → 컷신 → 다음 날 배경 바뀜, 상점에 운석 파괴 줄 없음

#### B. 시세 이벤트 (5번)

- [x] **에셋 만들기** (완료, `MarketEventCatalog.asset`): `3. Prefabs/ScriptableObject/`에서 Create → MyGame → Market Event Catalog. 이벤트 8개와 발생 규칙은 기획값으로 미리 채워져 있으니 이벤트마다 `image`(이벤트 내용 그림)만 넣는다. 하단 문구는 필요하면 인스펙터에서 수정
- [x] **`GameManager` 연결** (StartScene·MainScene 완료): `Market Event Catalog` 칸에 위 에셋 연결 (비어 있으면 이벤트가 발생하지 않음)
- [ ] **표지판 판정 영역**: `Interactable` 아래에 자식 오브젝트 → Collider2D(**Is Trigger**) + 다른 상호작용 오브젝트와 같은 레이어 → **이 콜라이더 오브젝트에** `EventSign` 붙이기 (그림 오브젝트 `EventSing`에 붙이면 E키가 인식되지 않음)
- [ ] **시세 이벤트 창 배치** (MainScene Canvas): 패널(평소엔 꺼 둠) 안에 뒷 배경, 이벤트 그림 Image, 하단 문구 TMP, 닫기 Button
- [ ] **`MarketEventUI` 연결**: Canvas 아래 켜져 있는 오브젝트에 붙이고 `panel` / `eventImage` / `captionText` / `priceUpObject` / `priceDownObject` 연결, PlayerInput 이벤트 `Player/Interact`·`Player/Pause`에 `MarketEventUI.OnCloseInput` 추가
- [ ] **플레이 테스트**:
  - DebugMode로 일차를 3으로 두고 하루를 끝내면 4일차에 이벤트 확정 (Console `[시세] 4일차 이벤트: ...`)
  - 표지판에서 E → 창이 뜨고 캐릭터·시간이 멈춤, ESC로 설정 창이 열리지 않음, 닫기 → 다시 움직임
  - 이벤트가 없는 날(1~3일차)은 E를 눌러도 반응 없음
  - 이벤트 광물을 캐서 정산하면 이벤트 가격으로 계산됨
  - 하루 도중 메인화면으로 나갔다 다시 들어와도 같은 이벤트

### 도전 영역 (여유가 있을 때)

8. [ ] 총 광물 수량 저장 (누적 통계)
9. [ ] 도감 기능
10. [ ] 업적 기능 (기획서의 "도전과제")

### 순서 목록에 없는 것 (필요 시점에 끼워 넣기)

- 지상 맵 (집, 침대, 까마귀) 및 연출: 지상 귀환 → 까마귀 회수 → 귀가/취침 흐름. 하루 종료 트리거는 침대 상호작용으로 확정
- 핸드폰 정산 화면 UI 배치: 현재는 기능 확인용 임시 화면(`SettlementUI`). 핸드폰 모양과 아트 스타일, 레이아웃을 정해 배치해야 한다. 폰트는 한글 폰트 제작 후 적용 (→ `07_UI.md`)
- 세이브 호출 위치를 일차 종료 시점에서 취침 시점으로 이동 (취침 흐름이 생길 때)
- 특수 광물 → 도감(9번)과 함께 기획 확정 필요

## ❓ 결정이 필요한 항목

구현 전 사용자에게 확인할 것.

- Lv3 곡괭이의 흑요석 채굴 가능 여부 (시트 빈칸, 코드 0.9초)
- Lv3~Lv5 곡괭이 이름 (지금은 `ItemCatalog.shopItems`에 임시 이름 "곡괭이 Lv3" 등. 정해지면 인스펙터에서 수정)
- 특수 광물, 도전과제 내용
- 15일 이후 목표 (엔딩은 2026-12-11 "운석 파괴" 구매로 정함. 엔딩 이후 진행·추가 목표는 미정)
- `ItemCatalog` 수치를 코드 초기값으로 미리 채워 둘지, `BlockCatalog`처럼 비워 두고 인스펙터에서 직접 입력할지 (지금은 기획값으로 미리 채워 둠)
- 보조배터리 사용 조건: 지금은 "완전히 가득 찼을 때만" 막는다. 광산 안에서는 랜턴이 계속 닳으므로 거의 가득 찬 상태에서 쓰면 몇 초만 회복되고 1개가 소모된다. 예: "3칸 이상 비었을 때만 사용 가능"으로 바꿀지

## 🧹 정리 필요 (사용자가 Unity 에디터에서 직접)

- 블록 테두리 층별 타일 (`TestFloors.asset`의 `outline`): 3~5층 미연결. 1~2층도 추후 테두리 아트 수정 후 다시 연결 필요

## 🛠 수정 필요 (보류 중)

- 까마귀 이동을 **DOTween 에셋으로 교체** (추후)
  - 현재: `CrowFlyby.Update`에서 매 프레임 `transform.position`을 직접 옮기고, 화면 밖 도착을 `IsDone`으로 알린다. `BlackoutFader.FadeOut`은 `IsDone`을 기다린다
  - 변경: DOTween 트윈(예: `DOMoveX(endX, 시간).SetEase(Ease.Linear).SetUpdate(true)`)으로 바꾸고, `BlackoutFader`는 트윈 완료(`WaitForCompletion`)를 기다린다. `SetUpdate(true)`로 지금처럼 timeScale과 무관하게 움직인다
  - SpriteRenderer → UI Image 변환과 크기/시작·끝 위치 계산은 그대로 둔다 (DOTween은 이동만 맡는다)
- (해결됨) Break(균열) 애니메이션이 곡괭이 위에 그려지던 문제는 프리팹 저장 후 해결됨
