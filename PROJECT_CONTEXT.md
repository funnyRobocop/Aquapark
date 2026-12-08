# PROJECT_CONTEXT — KingOfTheHill (Aquapark)

Справочник по текущему устройству проекта для расширения игры «по аналогии».
Каноническое имя продукта: **KingOfTheHill**. Рабочее имя папки/репозитория: `Aquapark`.
Движок: **Unity**. Сетевой слой: **Photon Fusion 2, Shared Mode**.

> Документ описывает только существующее состояние. Он не заменяет `AGENTS.md`
> и `code-style.md`; при конфликте приоритет у проектных правил.

---

## 1. Движок, сборка, сеть

| Параметр | Значение |
| --- | --- |
| Unity | `6000.3.27f2` (revision `22188f149405`) |
| Render pipeline | URP `17.3.0`, Shader Graph `17.3.0` |
| Ключевые пакеты | Input System `1.20.1`, Cinemachine `3.1.7`, Addressables `2.11.2`, Localization `1.5.13`, UniTask, VContainer `1.19.0`, ProBuilder `6.1.4` |
| Целевая платформа | **WebGL** (проект также открывается как WindowsEditor) |
| Product / Company | `KingOfTheHill` / `Funnyrobocop` |
| WebGL | статический батчинг включён, динамический выключен, managed stripping `Low`, IL2CPP |
| Платформенный SDK | Yandex Games (`PluginYourGames`), кастомный WebGL-шаблон |
| Сцены в Build Settings | `MainMenu` (0), `Level1` (1), `Level2` (2), `Level3` (3), `Level4` (4) |
| Fusion | **2.1.1 Stable, build 2177** (`Assets/Photon/Fusion/build_info.txt`) |
| Fusion AppId | `0d8ac3b6-14df-47ce-9aee-fc792f06b7a9` (`PhotonAppSettings`) |
| Режим | `GameMode.Shared`, `PlayerCount = 8` |
| Регионы | `""` (auto), `eu`, `us`, `usw`, `sa`, `asia` |

Важно: `Assets/Photon/Fusion/package.json` содержит `version: 1.1.0`, но фактическая
сборка Fusion — **2.1.1 Stable (2177)**. Ориентироваться на `build_info.txt` и
`release_history.txt`.

Конфигурация Fusion (`NetworkProjectConfig.fusion`): `HubMode = 1`,
`LagCompensation = false`, `PhysicsForecast = true`,
`AllowClientServerModesInWebGL = false`.

Сеть в Shared Mode:
- клиента нет как отдельной роли; каждый объект имеет собственного State Authority;
- `MatchManager` спавнит только `runner.IsSharedModeMasterClient`;
- при выходе мастера authority мигрирует, `MatchManager` остаётся жить (`DontDestroyOnLoad`);
- `NetworkRunner` — префаб `Assets/Project/Prefabs/System/NetworkRunner.prefab`
  (`NetworkRunner`, `RunnerEnableVisibility`, `RunnerCallbacks`);
- `RunnerCallbacks.playerPrefab` → `Assets/Project/Prefabs/Player/Player.prefab`;
- `RunnerCallbacks.matchManagerPrefab` → `Assets/Project/Prefabs/System/MatchManager.prefab`.

---

## 2. Игровой цикл и ротация уровней

### Запуск сессии

`FusionNetworkManager` (объект `FusionManager` в `MainMenu`):
1. Создаёт `NetworkRunner` из префаба и инжектит `RunnerCallbacks` через VContainer.
2. Задаёт регион и `AppVersion`.
3. Формирует `NetworkSceneInfo` с **аддитивной** загрузкой уровня:
   `SceneRef.FromIndex(_gameModel.LevelIndex)`.
4. Вызывает `Runner.StartGame` с `GameMode.Shared`, `PlayerCount = 8`,
   `ObjectProvider = VContainerFusionObjectProvider`.
5. Показывает прогресс загрузки (0 → 35 % → 95 % → 100 %).
6. `MainMenu` остаётся загруженной; уровень грузится поверх неё аддитивно.

`RunnerCallbacks.OnSceneLoadDone`:
- спавнит локального игрока (`Player.prefab`) с выбранным скином;
- спавнит `MatchManager` (только Shared Master);
- скрывает loading UI.

### Состояния гонки (`InGameManager`, `NetworkBehaviour`)

```
Waiting → Game → EndGame → ShowResults → (KeepPlaying) → Waiting / следующий уровень
```

- **Waiting**: игроки спавнятся на `StartingPoint (0..7)`, жмут `Enter` для Ready.
  - все готовы → отсчёт `3.1 с` → старт;
  - ≥ 2 игроков → лобби-таймер `30 с`;
  - 8 игроков → автостарт.
- **Game**: гонка `300 с`.
  - первый финиш перезапускает таймер на `60 с`;
  - если никто не финишировал за `120 с`, включается принудительный таймер `60 с`;
  - финиш — `FinishTrigger` → `InGameManager.RequestFinish` → `SlotFinishPlace`
    (место 1-based) → игрок скрывается, камера уходит в спектатор.
- **EndGame**: задержка `endGameDelay` (0 с).
- **ShowResults**: показ результатов `resultsDelay = 10 с`; параллельно
  `keepPlayingTimer = 10 с`, по истечении — авто-переход дальше.

### Финиш и победа

- `FinishTrigger.OnTriggerEnter` проверяет тег `Player`, берёт `PlayerRaceData`
  и вызывает `InGameManager.RequestFinish(player)`.
- Хост (State Authority) вызывает `RegisterFinish`, пишет место в
  `SlotFinishPlace` и рассылает `RPC_SetFinished`.
- Победа = `SlotFinishPlace == 1`. В мультиплеере (`TotalPlayers > 1`) это
  добавляет `SessionGoldCount`.
- Очки: `finish * 10 + gold * 100 + kicks + throws`
  (`GameModel.CalculatePoints`), уровень аккаунта: `Points / 500 + 1`.

### Ротация уровней (`MatchManager`)

- `levelBuildIndexes = [1, 2, 3, 4]` (Level1…Level4), задано в префабе.
- `RequestNextLevel` (только State Authority):
  1. `CurrentLevelIndex = (CurrentLevelIndex + 1) % 4`;
  2. `RoundNumber++`;
  3. RPC всем клиентам: обновить `GameModel.LevelIndex`, показать loading;
  4. выгрузить старые аддитивные сцены (`buildIndex > 0`, кроме целевой);
  5. `Runner.LoadScene(buildIndex, LoadSceneMode.Additive)`.
- `RunnerCallbacks.OnSceneLoadStart/Done` управляют loading UI.
- `MainMenu` никогда не выгружается во время сессии.

---

## 3. Эталонный уровень — `Level1`

Сцена: `Assets/Project/Scenes/Level1.unity` (build index 1).
Геометрия: `Assets/Project/Prefabs/Levels/Level1.prefab` (346 дочерних объектов),
исходные OBJ/MTL/Textures — в `Assets/Project/Prefabs/Levels/2`, `3`, `4`.

### Иерархия сцены

```
GameScope                    (LifetimeScope: CameraManager, VFXManager)
Cameras                      (CameraManager)
├── MainCamera               (Camera, AudioListener, CinemachineBrain, URP camera data)
├── FlyingCameraSpline       (SplineContainer)
├── PlayerNormalCamera       (CinemachineCamera + OrbitalFollow + RotationComposer
│                             + BasicMultiChannelPerlin + InputAxisController + Deoccluder)
├── FlyingCameraTarget
├── FlyingCamera             (CinemachineCamera + SplineDolly + RotationComposer)
├── BackPlayerRagdollCamera  (CinemachineCamera)
└── Pivot ×2
VFXManager                   (VFXManager)
LightsSunny                  (свет)
SM_SimpleSky_Dome_01         (скайдом)
water_001                    (вода)
InGameManager                (NetworkObject, InGameManager)
├── StartingPoint (0..7)      (StartingPointBehaviour)
SimulationTime               (SimulationTimeProvider)
Canvas: UI                   (LevelUI, HoldEscToExit)
Level1                       (static)
├── Part1..Part4             (геометрия уровня)
├── WaterObjects
└── AirObjects (14)          (воздушный декор; удаляется при Quality != High)
Triggers                     (layer 11)
├── NetCheckpoint1/2         (BoxCollider, CheckpointTrigger)
├── KillZone                 (BoxCollider, KillZone)
├── FinishZone               (BoxCollider, FinishTrigger)
└── FinishZoneTest           (неактивен)
Interact                     (37 интерактивных объектов)
InteractStatic               (layer 13 Wall)
├── Towers, Puff, Tower, Tower (1), Flag, Flag (1)
└── (статические коллайдеры окружения)
Test                         (Test2 — отладочный)
```

### `Interact` — состав Level1

| Тип | Кол-во | Компоненты / поведение |
| --- | ---: | --- |
| `Trampoline` | 1 | дочерний `Batut`: `Trampoline`, `BoxCollider`, `Rigidbody`; триггер `TrampolineSensor` |
| `Batut` | 1 | `Trampoline`, `BoxCollider`, kinematic `Rigidbody`; слой `Floor` (12) |
| `SpikesPendulum` | 3 | `Collider`: `Pendulum` + 2 `BoxCollider` + kinematic `Rigidbody`; `Trigger`: `Bumper`; слой `IgnoreCam` (6) |
| `Hammer` | 4 | `Collider`: `Pendulum` + `CapsuleCollider` + `Rigidbody`; `Triger`: `Bumper` |
| `Chain` | 2 | визуальная цепь (Mesh + Renderer), слой `IgnoreCam` |
| `Tube` | 2 | трубы/тоннели, дочерние коллайдеры |
| `obstacle_7_002` | 2 | `Mover` + `BoxCollider` + kinematic `Rigidbody`; движущаяся платформа |
| `obstacle_7_001_Net` | 2 | статичная сетка/ограждение, `BoxCollider` |
| `Gates` | 1 | 6 секций `GateTrap` ( `BoxCollider` + `Rigidbody` ) |
| `Rotator` | 3 | `Rotator` + `Rigidbody` + 2 `CapsuleCollider` |
| `RotatorSmall` | 4 | `Rotator` + `Rigidbody` + 3 `CapsuleCollider`; слой `IgnoreCam` |
| `Coconut` | 5 | `NetworkObject`, `NetworkTransform`, `SphereCollider`, `Rigidbody`, `ThrowableItem`; слой `Item` (10) |
| `Ball` | 4 | то же, что Coconut |
| `AppleRed / Green / Yellow` | 3 | то же, что Coconut |

### Обязательные теги

`Player`, `MainCamera`, `CinemachineTarget`, `CanExplode` (см. `TagManager.asset`).
Для геймплея критичен **`Player`**: его проверяют `FinishTrigger`,
`CheckpointTrigger`, `KillZone`, `Trampoline`, `Bumper`.

### Слои и физика

| Индекс | Имя | Назначение в проекте |
| ---: | --- | --- |
| 6 | `IgnoreCam` | динамические препятствия (Rotator, Hammer, SpikesPendulum) |
| 7 | `Tube` | трубы/тоннели |
| 8 | `Player` | корень `Player.prefab` |
| 9 | `PlayerRigs` | риги/косметика игрока |
| 10 | `Item` | бросаемые предметы |
| 11 | `Triggers` | чекпоинты, kill zone, финиш |
| 12 | `Floor` | батуты и опорные поверхности |
| 13 | `Wall` | статические коллайдеры окружения |
| 14 | `Weapon` | оружие |

Матрица коллизий почти полностью включена. Единственные исключения:
`Debris ↔ IgnoreCam`. Отдельной «камерной» маски в физике нет — `IgnoreCam`
означает именно слой препятствий, а не отключение коллизий с камерой.

### Паттерн препятствия (локальный, не сетевой)

```
Root (Transform, часто пустой)
└── Collider (Rigidbody kinematic + Collider + ObstacleScript)
    └── View (MeshFilter + MeshRenderer)
```

- Скрипты `Mover`, `Rotator`, `Pendulum`, `GateTrap`, `Trampoline`, `Bumper`
  работают в `FixedUpdate` и берут время из `SimulationTimeProvider.Time`
  (это `NetworkRunner.SimulationTime`, а не `Time.time`).
- `Rigidbody` у препятствий **kinematic**, движение через
  `MovePosition` / `MoveRotation`.
- На препятствиях **нет** `NetworkObject` / `NetworkTransform`. Состояние
  локальное; синхронизируется только общее время симуляции.
- Сетевые объекты в уровне — только бросаемые предметы:
  `NetworkObject` + `NetworkTransform` + `Rigidbody` + `SphereCollider` +
  `ThrowableItem` + `NetworkObjectPrefabData`.
- Триггеры: `BoxCollider.isTrigger`, слой `Triggers` (11), тег `Untagged`;
  внутри скрипта проверяется `other.CompareTag("Player")` и
  `GetComponentInParent<PlayerRaceData>()`.

---

## 4. Персонажи и магазин

### Префаб игрока

`Assets/Project/Prefabs/Player/Player.prefab`

Корень:
- `Transform`, слой **8 Player**, тег **Player**;
- `NetworkObject`, `NetworkTransform`, `NetworkObjectPrefabData`;
- `CapsuleCollider`: radius `0.5`, height `2`;
- `Rigidbody`: mass `1`, interpolate, `constraints = 80`
  (freeze rotation X/Z), collision detection `Continuous`;
- `InputHandler`, `PlayerController`, `PlayerRaceData`, `PlayerPush`,
  `PlayerGrab`, `PlayerView`, `PlayerWeapon`, `PlayerPipeSlide`.

Дочерние узлы:
- `View` — `Animator` (`Assets/Project/Art/Animation/PlayerAnimator.controller`);
  сюда инстансится меш скина (дочерний индекс 0);
- `NormalCameraTarget`, `CameraTarget` — цели Cinemachine;
- `GroundCheck` — проверка земли;
- `HoldPoint` + отдельные `TomatoHoldPoint`, `RoosterHoldPoint`,
  `PineappleHoldPoint`, `PizzaHoldPoint`, `BigSausageHoldPoint`, `ColaHoldPoint`;
- `GunPoint`, `MuzzlePoint`, `StunVFXPoint`.

Логика:
- `PlayerController` — Rigidbody-движение, прыжок, dash, coyote time, склоны,
  ступени, стан;
- `PlayerRaceData` — сетевое состояние гонки: `StartingPointIndex`, `IsReady`,
  `HasFinished`, `FinishPlace`, чекпоинт, телепорт, RPC;
- `PlayerView` — сетевая анимация: `[Networked]` bool/float для непрерывных
  состояний и int-счётчики для одноразовых триггеров; скин через
  `[Networked] SkinId`;
- `PlayerGrab` / `PlayerWeapon` / `PlayerPush` / `PlayerPipeSlide` — предметы,
  оружие, толчок, трубы.

### Скины (визуал)

`Assets/Project/Prefabs/Player/Skins/*.prefab` — 13 префабов:
`Banana`, `BigSausage`, `Broccoli`, `Carrot`, `Cola`, `Corn`, `Cucumber`,
`Duck`, `Pineapple`, `Pizza`, `Rooster`, `Terminator`, `Tomato`.

У корня скина: `Transform`, `Animator`, `LODGroup`, ~108 дочерних объектов.
**Нет** коллайдера, `NetworkObject` и игровых скриптов — это чистая визуальная
модель. При спавне `PlayerView` берёт `avatar` из Animator скина, отключает его
Animator и оставляет меш под `Player/View`.

### Регистрация нового персонажа в магазине

Магазин не имеет отдельного каталога: `ShopUI` строит список из
`IPlayerSkinLoader.PlayerSkinAll` (`PlayerSkinLoader.asset`).

Порядок добавления:
1. Добавить значение в `enum PlayerSkin`
   (`Assets/Project/ScriptableObjects/PlayerSkinLoader.cs`).
2. Положить префаб в `Assets/Project/Prefabs/Player/Skins/`.
3. Положить иконку в `Assets/Project/Art/UI/Skins/`.
4. Пометить префаб и иконку как **Addressable** в группе
   `Default Local Group` (`Assets/AddressableAssetsData`).
5. Добавить запись `PlayerSkinData` в `PlayerSkinLoader.asset`:
   `SkinId`, `SkinType`, `NameRu`, `NameEn`, `SpriteReference`, `PrefabReference`.
6. Цена считается автоматически: `Common = 1000`, `Rare = 5000`
   (`PlayerSkinData.Price`).

Покупка/выбор:
- `GameModel.PurchaseSkin` / `SelectSkin` → `PurchasedSkinIdList`,
  `SelectedSkinId` → `SaveService` (Yandex saves);
- `ShopUI` показывает `Buy` / `Select` / `Selected` / `Blocked`;
- `SkinPreviewUI` инстансит префаб через `AssetReference` в `spawnPoint`;
- при спавне игрока `RunnerCallbacks` передаёт `SelectedSkinId` в
  `PlayerView.InitializeBeforeSpawn`.

Известный пробел: в `enum PlayerSkin` есть `Cactus` (8) и `Strawberry` (12),
но соответствующих префабов и записей в `PlayerSkinLoader.asset` нет.

---

## 5. Ассеты, материалы, «неиспользуемое»

### Общий low-poly материал окружения

`Assets/Project/Art/Materials/Color.mat` — URP Lit, emission включён,
GPU instancing включён. Альбедо и emission ссылаются на один атлас:

`Assets/ithappy/Platformer_2_Obstacles/Textures/Textures.png`

Это общий атлас для low-poly окружения. Новые пропсы окружения следует
окрашивать через этот материал/атлас, а не создавать отдельный материал на
каждый объект.

### Неиспользуемые папки (0 ссылок из Build Scenes + Project-префабов/SO/материалов)

Кандидаты на удаление. Перед чисткой проверить `Resources.Load`, Addressables
и ручные ссылки в инспекторе.

- `Assets/ithappy/Location_3_Winter`
- `Assets/ithappy/Platformer_3_Chocolate`
- `Assets/ithappy/Platformer_5_Fruits`
- `Assets/ithappy/Platformer_6_Winter`
- `Assets/ithappy/Platformer_10_Neon`
- `Assets/ithappy/Platformer_11_Space`
- `Assets/ithappy/Platformer_12_Underwater`
- `Assets/ithappy/Platformer_13_Steampunk`
- `Assets/ithappy/Platformer_14_Sci-Fi`
- `Assets/20 Logos PSD` (все подпапки)
- `Assets/TutorialInfo`
- `Assets/Layer Lab/Scripts`
- `Assets/Project/Art/_Unused` (26 PNG: старые логотипы, фоны, иконки)

Частично используемые (не удалять без проверки):
`ithappy/Battle_Stadium` (549 из 1036), `ithappy/Platformer Deathrun` (5/272),
`ithappy/Platformer_2_Obstacles` (65/527 — включает используемый атлас),
`Layer Lab/GUI-Neon2` (79/1776), `ComicEffects/Vol_01` (9/549),
`ithappy/Recolor Tool` (2/31).

Методика: `AssetDatabase.GetDependencies` от сцен в Build Settings и всех
префабов/ScriptableObject/материалов внутри `Assets/Project`. Ссылки из
`Resources.Load` и строковые пути этим методом не учитываются.

---

## 6. Переопределения правил `AGENTS.md` для этого проекта

1. **Имя продукта — KingOfTheHill.** `Aquapark` — имя папки/репозитория;
   в UI и логотипах встречается `AquaPark`. Новые документы и UI-тексты
   вести от `KingOfTheHill`, если не указано иное.
2. **Не вводить assembly definitions.** Проект живёт в `Assembly-CSharp`;
   правила «не более 4 asmdef» не применяем, пока нет измеренной причины.
3. **Пространство имён — `NonameGame`.** Не создавать новые namespace-границы
   механически по папкам.
4. **Сохранять VContainer и существующие синглтоны.** `RootScope` создаётся
   автоматически через `VContainerSettings`; `InGameManager.Instance`,
   `MatchManager.Instance`, `FusionNetworkManager.Runner` — часть текущей
   архитектуры. Новые глобальные менеджеры/EventBus/ServiceLocator не добавлять.
5. **Препятствия — локальные, не сетевые.** Новые препятствия делать
   `MonoBehaviour` + kinematic `Rigidbody` + `Collider`, время брать из
   `SimulationTimeProvider`. `NetworkObject` добавлять только бросаемым
   предметам и объектам, которым действительно нужна синхронизация состояния.
6. **Уровни — только аддитивно через Fusion.** Не загружать `Level*` как
   единственную активную сцену в билде; `MainMenu` остаётся загруженной.
   Новый уровень = сцена + build index + запись в `MatchManager.levelBuildIndexes`.
7. **Фиксированный набор слоёв и тегов.** Не добавлять новые слои без
   необходимости; использовать `Player` (8), `Item` (10), `Triggers` (11),
   `Floor` (12), `Wall` (13), `IgnoreCam` (6). Тег `Player` обязателен для
   всего, что должно реагировать на триггеры.
8. **Арт окружения — через `Color.mat` и атлас.** Не создавать материал на
   каждый пропс; UV-развёртка и перекраска — через Recolor Tool ithappy.
9. **Скины — через Addressables + `PlayerSkinLoader.asset`.** Не хардкодить
   пути к префабам в коде магазина.
10. **Сохранения — через `SaveService` / Yandex.** Не добавлять параллельную
    схему сохранений; новые поля — в `GameModel`/`SavesYG_Game`.
11. **Локализация — Unity Localization (`MyStrings`).** Не хардкодить
    пользовательский текст в UI-скриптах.
12. **Проверка — WebGL + Unity MCP.** Для сетевых изменений обязателен
    PlayMode-прогон с двумя клиентами (ParrelSync) или явная пометка
    `degraded`, если проверка не выполнена.

---

## 7. Быстрые рецепты расширения

### Новый уровень
1. Скопировать структуру `Level1` (GameScope, Cameras, VFXManager, свет,
   InGameManager + StartingPoint, SimulationTime, Canvas UI, Triggers,
   Level-геометрия, Interact, InteractStatic).
2. Добавить сцену в Build Settings после существующих уровней.
3. Добавить build index в `MatchManager.levelBuildIndexes` (порядок = порядок
   ротации).
4. Проверить: 8 стартов, 2+ чекпоинта, KillZone, FinishZone, тег `Player`
   на игроке, слой `Triggers` на триггерах.

### Новое препятствие
1. Скопировать префаб из `Assets/Project/Prefabs/Obtacles/`.
2. Корень → `Collider` (kinematic `Rigidbody` + коллайдер + скрипт) →
   `View` (MeshFilter + MeshRenderer).
3. Скрипт — `MonoBehaviour`, `FixedUpdate`, время из
   `SimulationTimeProvider.Time`.
4. Слой — `IgnoreCam` (6) или `Floor` (12) по типу; тег — `Untagged`.
5. Не добавлять `NetworkObject`, если не нужна синхронизация состояния.

### Новый бросаемый предмет
1. Корень: `NetworkObject`, `NetworkTransform`, `NetworkObjectPrefabData`,
   `Rigidbody`, `Collider`, `ThrowableItem`.
2. Слой — `Item` (10).
3. Добавить в `InGameManager._throwableItems` уровня для сброса между раундами.

### Новый персонаж
См. раздел 4: `enum PlayerSkin` → префаб → иконка → Addressables →
`PlayerSkinLoader.asset`.

---

## 8. Открытые вопросы и риски

- `MatchManager.SyncIndexWithLoadedScene` использует
  `SceneManager.GetActiveScene().buildIndex`. При первом спавне активной может
  быть `MainMenu` (buildIndex 0), тогда индекс не найдётся в
  `[1,2,3,4]`. Стоит проверить фактическое поведение первого перехода.
- `Assets/Photon/Fusion/package.json` (`1.1.0`) расходится с фактической
  сборкой `2.1.1`; при обновлении Fusion не ориентироваться на package.json.
- В `enum PlayerSkin` есть `Cactus` и `Strawberry`, но нет префабов/записей в
  каталоге.
- `Level2_Editor.unity` и `Level3_Editor.unity` не входят в Build Settings —
  это рабочие сцены, не уровни ротации.
- Часть `ithappy`-паков и `ComicEffects` используется частично; перед удалением
  проверять ссылки вручную.
- `InGameManager` содержит диагностические `Debug.Log` каждые 3 секунды в
  состоянии `Game`; для WebGL-релиза это стоит учитывать.