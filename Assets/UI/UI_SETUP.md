# UI: как собрать Canvas

Графика лежит в `Assets/UI/Sprite/Menu/`. Unity сам настроит её как Sprite с 9-slice границами
(если нет: **Tools → UI → Fix Menu Sprites**).

| Файл | Куда ставить |
|---|---|
| `button_normal / hover / pressed / disabled` | Button: Image = normal, Transition = **Sprite Swap** (Highlighted = hover, Pressed = pressed, Disabled = disabled). Image Type = **Sliced** |
| `panel` | фон окна паузы / настроек / подтверждения. Image Type = **Sliced** |
| `slider_track` | Slider → Background (Sliced) |
| `slider_fill` | Slider → Fill (Sliced) |
| `slider_handle` | Slider → Handle |
| `toggle_bg`, `toggle_check` | Toggle → Background и Checkmark |
| `bar_bg`, `bar_fill` | шкала страха. У `bar_fill` Image Type = **Filled**, Fill Method = Horizontal, Origin = Left |
| `divider` | линия под заголовком |
| `fear_vignette` | полноэкранная красная вспышка при испуге (Image на весь экран, Raycast Target выключен) |

Общие настройки для всех Canvas: **Canvas Scaler → Scale With Screen Size, 1920×1080, Match 0.5**.
У всех текстов, которые не кнопки, выключи **Raycast Target**.

## Сцена House

```
Canvas            Canvas Scaler (1920x1080) · GameHUD · PauseMenu · ProgressHUD (уже есть)
├─ FearFlash      Image (fear_vignette, цвет красный, Raycast Target выкл, растянуть на весь экран)  ← первым, чтобы быть под текстом
├─ HUD
│  ├─ ProgressText   (бывший "Progress Text": якорь и pivot слева-сверху, позиция 30 / -30)
│  ├─ FearBarBG      Image (bar_bg)  →  FearBar  Image (bar_fill, Filled)
│  ├─ FearText       (необязательно)
│  └─ InteractPrompt (бывший "Hint": якорь снизу по центру, Y ≈ 160)
├─ PausePanel     [выключен]  Dim (чёрный 60%) · Window (panel): Title, divider, кнопки
│                  Resume · Settings · LeaveHouse · MainMenu · Quit
└─ SettingsPanel  [выключен]  SettingsPanel: Window (panel) с 2 слайдерами, Toggle и кнопкой Back
```

Что перетащить в слоты:
- **GameHUD**: `Prompt Text` = InteractPrompt, `Fear Bar` = FearBar, `Fear Text` = FearText, `Fear Flash` = FearFlash.
- **PauseMenu**: `Pause Panel`, `Settings Panel`, `First Selected` = кнопка Resume,
  `Disable While Paused` = компонент **CinemachineInputAxisController** на FreeLook Camera.
- **SettingsPanel**: `Master Volume`, `Camera Sensitivity` (слайдеры), `Fullscreen` (Toggle), подписи значений (по желанию).

Кнопки паузы → OnClick (объект Canvas, компонент PauseMenu):

| Кнопка | Метод |
|---|---|
| Resume | `Resume` |
| Settings | `OpenSettings` |
| Leave house | `LeaveHouse` |
| Main menu | `GoToMainMenu` |
| Quit | `QuitGame` |
| Back (в настройках) | `CloseSettings` |

Пока `GameHUD` на Canvas есть, скрипты **не создают** собственный временный Canvas (`RuntimeHudCanvas`).
Лишние объекты в сцене, которые можно убрать: `Hint`/`Progress Text` переименовать как выше,
`PlayerSpawn` в корне сцены не используется (точка появления игрока создаётся внутри сгенерированной комнаты),
`Cube` в корне проверь, нужен ли.

## Сцена MainMenu (новая)

```
Main Camera       однотонный тёмный фон (Clear Flags: Solid Color)
GameAudio         компонент GameAudio (Ui Click, Purchase)
EventSystem       Input System UI Input Module
Canvas            Canvas Scaler (1920x1080) · MainMenu
├─ MainPanel      Title, Continue, NewGame, Settings, Quit
├─ SettingsPanel  [выключен]  (тот же префаб, что в House)
└─ ConfirmNewGamePanel [выключен]  "Начать заново? Прогресс будет удалён." · Yes · No
```

MainMenu: `Main Panel`, `Settings Panel`, `Confirm New Game Panel`, `Continue Button`, `First Selected` = NewGame, `Game Scene Name` = `Shop`.

| Кнопка | Метод |
|---|---|
| Continue | `Continue` (серая, пока нет сохранения) |
| New game | `NewGame` |
| Settings | `OpenSettings` |
| Quit | `QuitGame` |
| Yes (подтверждение) | `ConfirmNewGame` |
| No | `CancelNewGame` |
| Back (в настройках) | `CloseSettings` |

## Build Settings

Порядок сцен: **0 MainMenu, 1 Shop, 2 House**. Названия сцен в полях `Shop Scene Name`, `Main Menu Scene Name` и `Game Scene Name` должны совпадать.

В сцену **Shop** тоже можно добавить `PauseMenu` (Resume, Settings, Main menu, Quit), чтобы Esc работал и там.

## Что где хранится

- Настройки (громкость, чувствительность камеры, полный экран): PlayerPrefs, отдельно от сохранения.
- Esc / Start на геймпаде: пауза. Пауза также включается при потере фокуса окна (галочка `Pause When Focus Lost`).
