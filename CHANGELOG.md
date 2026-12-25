## [1.0.4] - 2026-12-25
⚠️ Breaking:
- **Toolkit 1.0.14 or later is required**: update the Toolkit before this package, or it does not compile.
- **Auto mode, level 1 rewards**: they are given by `LevelManager.LoadState` only, no longer on start (they were given again on every launch of a game that loads its save later) nor by `ResetProgress`. Migration: call `LoadState(null)` for a new player, or in a game without a save. Nothing to do if level 1 has no reward.
- **`I2LOC_PRESENT` is no longer used**: texts go through `ToolkitLocalization.Translator`, set once by the game. Nothing to do if the game sets `ProgressionText.Translator`, which still comes first.

### Added
- `UI_QuestPanel.allowUntrack` (on by default): off, the track button only tracks and is hidden on the tracked quest
- `LevelBarUI.onLevelCrossed` (UnityEvent): raised each time the bar fills up and crosses a level, to hook an effect in the inspector
- `Hide()` on `UI_QuestCompletedPopup` and `UI_LevelUpPopup`: closes the popup, drops what was still queued and raises `Closed`
- Sample prefab `UI_QuestCompletedPopup`: put it under `@UI`, `QuestManager.Init` finds it. Its card fits the quest, with or without message and rewards
- `QuestState.completed`: a completed quest stays completed when an update adds steps to it. Older saves load as before (`QuestsState.schemaVersion` is now 2)
- `LevelTrackUI.RefreshTexts()`: fills the reward labels again after a language change
- `LevelManager.GetXpToNextLevel(level)`: XP needed to leave any level, not only the current one

### Changed
- `QuestManager` and `LevelManager` of a newly loaded scene replace the previous ones in the `ServiceLocator`, even if the old scene is not unloaded yet
- `LevelProgression.LoadState` keeps the claimed levels that are not reached (locked level, XP curve changed by an update): their rewards are never given twice
- `QuestManager.LoadState` restores every quest before starting any objective, and raises `OnQuestStateChanged` once
- `QuestManager` works without `UI_QuestPanel`: the quests are loaded, without cards. Call `Init` once the quest UI is loaded: a second call does not create the missing cards
- `LevelBarUI`: the XP text counts along with the fill, level by level, instead of changing at the end
- `UI_LevelUpPopup` on its own (Show On Level Up on) closes when a progression is loaded or reset, or when the claim mode changes, as it already did with an `XpGainPresenter`
- `Quest.OnStarted` and `OnProgressionChanged` are raised before the objectives start, so a quest completed at once is announced in the right order. A custom objective that already has progress in `Start` must report it with `SetProgress` or `AddProgress`

### Fixed
- Quests: rewards given twice after a scene change, the objectives of the previous scene were still listening
- Quests: a quest restored with its step already complete was stuck
- Quests: a quest activated by another one completing during `LoadState` was turned off again by its own saved state
- Quests: rewards given twice when a handler of `OnProgressionChanged` restarted the quest and its next step was already done
- Quests: `ResetProgress` closes the quest completed popup of the previous player
- Levels: error when `LevelManager` was read before its `Awake`
- Levels: `RefreshLevel` raised `OnXpChanged` when no level was unlocked, and `XpGainPresenter` ignored a level it unlocked
- Levels: `PendingClaimCount` is 0 in Auto mode
- UI: popup, banner or XP bar stuck or lost when its object is disabled while it plays; the interrupted announcement plays again
- UI: `UI_QuestTracker.SetCollapsed` called before `Awake` was lost
- UI: hiding `UI_LevelUpPopup` from the game blocked `XpGainPresenter`
- UI: `XpGainPresenter` played its intro again with nothing to show when it was cut at the very end, and failed when the progression was loaded or reset from `UI_LevelUpPopup.Closed`
- UI: `LevelBarUI` showed a wrong level when refreshed while crossing one (language change)

## [1.0.3] - 2026-12-18
### Added
- Combo praises: `ComboCounter` (streak and best streak, not saved), `ComboPraiseSO` (one entry per praised streak: text or term, colour, optional sound) and the `ComboPraiseUI` widget (`RegisterSuccess` / `RegisterFailure` / `ResetCombo`, word that pops and fades, never blocks a click). Sample prefab `ComboPraiseUI` and asset `ComboPraise_Sample`
- `UI_QuestTracker.stepPanels`: panels tied to a quest step by its index (0 = first), shown only while the tracked quest is on that step and hidden for a completed quest. Several entries may share a step, e.g. one under the expanded panel and one under the collapsed panel. `Quest.IsOnStep(stepIndex)`
- `ObjectiveUI.hideCountIfSingle`: hides the count and the progress bar of an objective whose max is 1, so the row shows its text only
- `XpGainPresenter`: plays each XP gain as one sequence — optional intro (`onGainIntro` UnityEvent + `gainIntroDuration`, e.g. an XP icon flying to the bar), `LevelBarUI` fill, then `UI_LevelUpPopup` for the levels gained. `autoPlay` on: plays as soon as the bar's screen is shown; off: waits for `await PlayPending()`, called by the game. Hiding the screen cuts the sequence and keeps the gain pending. `Finished`, `IsPending`; registered in the `ServiceLocator`
- `LevelBarUI.PlayFill(ct)` (awaitable fill from what it shows to the current progression) and `animateOnXpChange` (on: standalone, animates by itself on each gain)
- `UI_LevelUpPopup.Play(levels, ct)` (awaitable, completes once closed) and `showOnLevelUp` (on: standalone, opens by itself at each level up); `Closed` event
- `UI_QuestCompletedPopup`: optional full-screen popup shown by `QuestManager` when a quest is completed during play (title, completion message, rewards, Continue button, queue, `sortingOrder` 60, `autoHideDelay` 0 = wait for the button, `Closed` event)
- `QuestDataSO.completionMessage` / `Quest.completionMessage`: optional text or localization term shown by that popup (e.g. what to do next)
- `QuestManager.ActivateQuest(id, showViewButton)` / `UI_QuestNotifier.ShowQuestUnlocked(quest, showViewButton)`: `false` hides the notifier's "view" button for that announcement (journal not reachable yet). Defaults to `true`
- `UI_QuestTracker` collapse: a compact panel (title and step count) next to the full one; a click on either switches to the other. Optional fields `expandedPanel`, `collapsedPanel`, `collapseButton`, `expandButton`, `collapsedTitleText`, `collapsedProgressText`, `startCollapsed`; `SetCollapsed`, `ToggleCollapsed`, `IsCollapsed`, `CollapsedChanged`. The state is kept when the tracked quest changes and is not saved. The prefab ships with the compact panel (`Collapsed - Panel`)
- Tooltips on every serialized field of `QuestDataSO`, `QuestStepDataSO`, `ObjectiveDataSO` and `LevelProgressionSO`
### Changed
- The quest list and the quest details are one screen, `UI_QuestPanel` (formerly `UI_QuestList`, same GUID): the details area is filled with the quest selected in the list, side by side. A tap on a card selects it, `QuestUI.selectedImage` marks it, `UI_QuestPanel.Select` / `ClearSelection` / `SelectedQuest`, optional `detailsRoot`. `QuestManager.ShowQuest` opens the journal on a quest. The prefabs `UI_QuestList` and `UI_QuestDetails` become `UI_QuestPanel`. Its content (title, close, tabs, list, details) sits under `SafeArea/Frame - Image`, a stretched frame a game can give art to and size without moving the children
- `LevelBarUI` and `UI_LevelUpPopup` are views: the gain order (bar, then popup) belongs to `XpGainPresenter`. The bar no longer waits for its screen or the popup by itself
- A quest completed while a save is restored (`LoadState`, `ResetProgress`) is no longer announced by `UI_QuestNotifier`, like the steps; its rewards are still granted
- Needs the Toolkit version that adds `CanvasHelper.Shown` / `Hidden`
- **Breaking:** the UI prefabs (`UI_QuestPanel`, `UI_QuestNotifier`, `UI_QuestTracker`, `UI_LevelUpPopup`, `LevelBarUI`, `LevelTrackUI`, `QuestUITemplate`) moved from `Runtime/Prefabs` to `Samples~/Prefabs`, GUIDs unchanged. They are starting points to import with the sample and keep as standalone prefabs in the game, not prefabs to inherit from. A project that has prefab variants of the old package prefabs must flatten them first (Prefab > Unpack Completely, saved over the same asset keeps its GUID)
### Removed
- `UI_QuestDetails` and its prefab: merged into `UI_QuestPanel`. `QuestManager.ShowQuestDetails`, `HideQuestDetails`, `ShowExtendedQuestUI` and `HideExtendedQuestUI` are obsolete and forward to the panel. `QuestUI.openDetailsOnHover` is gone: a tap selects the quest, there is no hover mode
- `LevelBarUI.IsCovered`, `animateFill`, `levelUpPopup`, `AnimationFinished`, `IsAnimating` and the screen wait: use an `XpGainPresenter`

## [1.0.2] - 2026-12-06
### Added
- `QuestManager.ResetProgress` / `Quest.Reset`: back to a never started state (account switch, new game). Call it before `LoadState`, which leaves the quests missing from its snapshot untouched
- `ProgressionText.Translator`: lets the game provide the translation (I2 under `Assets` cannot be referenced by the package assembly)
- Step titles (`QuestStepDataSO.title`, `QuestStep.Title`) and an optional step list in `UI_QuestDetails` (`QuestStepUI`: done / current with count / upcoming)
- Optional "view" button on `UI_QuestNotifier`, and `QuestManager.ShowQuest`
- `QuestManager.RefreshTexts` and public `LevelBarUI.Refresh`, for a language change while playing
- `QuestManager.OnQuestStateChanged` is also raised when the tracked quest changes
- `LevelBarUI`: minimum fill duration and start delay so that a small gain is visible, `IsCovered` to wait while something hides the bar, optional pulse and gain sound (Toolkit `SoundSO`)
- `UI_LevelUpPopup`: optional level message (`LevelProgressionSO` per level, `LevelManager.GetMessage`) and sound
- Level conditions: `LevelManager.SetLevelCondition` / `RefreshLevel` (`LevelProgression.CanReach` / `Refresh`) hold a level back until the game allows it
### Changed
- XP is always kept: `TotalXp` goes on counting past the max level and while a level is locked (it was discarded past the max level)
### Fixed
- `UI_QuestDetails` threw without an objective template
- Screens hidden at start lost their sorting order once nested under another canvas (details drawn under the list): it is applied again on `Show()`

## [1.0.1] - 2026-11-30
### Changed
- Screens now follow the Toolkit convention: they derive from `UI_Base` (shown with `Show()` / `Hide()`), one `UI_<Name>` prefab each with `BG - Image` and `SafeArea`. Renamed classes (scripts keep their GUID, so scene references survive; code citing the old names must be updated):
  - `ExtendedQuestUI` -> `UI_QuestDetails`
  - `NotifierQuestUI` -> `UI_QuestNotifier` (`SetupAndShow` -> `ShowQuestUnlocked`)
  - `TrackedQuestUI` -> `UI_QuestTracker`
  - `LevelUpPopupUI` -> `UI_LevelUpPopup`
  - `QuestManager.ShowExtendedQuestUI` / `HideExtendedQuestUI` -> `ShowQuestDetails` / `HideQuestDetails` (the old methods stay as `[Obsolete]` aliases)
- The quest list is now a screen, `UI_QuestList` (tabs included): `QuestManager.questsContainer` is optional and defaults to its cards container.
- Each screen has a `sortingOrder` field applied at start, so it draws and receives clicks above lower screens once nested under `@UI`.
- All UI objects follow the `Role - Type` naming; prefabs are designed for the `@UI` canvas scaler (reference 800x600).
- `RewardSO.AmountLabel` is no longer virtual: set the `amountFormat` field, or override `DefaultAmountFormat` in a reward type.

### Added
- Quest state for saving: `Quest.GetState` / `LoadState`, `QuestManager.GetState` / `LoadState` (`QuestState`, `QuestsState`), `IQuestObjective.Restore` (default no-op, implemented by `ObjectiveBase`). Loading announces nothing and grants nothing.
- `schemaVersion` in `ProgressionState` and `QuestsState`.
- `QuestManager.quests`: assignable list of quests (Resources folder kept as fallback when empty).
- `LevelManager.PendingClaimCount` and `OnPendingClaimsChanged`; optional claim badge on `LevelBarUI`.
- `UI_LevelUpPopup` closes by itself after `autoHideDelay` (3 s by default) when there is nothing to claim.
- Optional I2 Localization (`I2LOC_PRESENT`) through `ProgressionText` for the texts built by the code.
- Level system: `LevelProgressionSO`, `LevelProgression`, `LevelManager` (Auto / Claim reward modes, `GetState` / `LoadState`; no persistence in the package)
- Reward system: `RewardSO`, `XpRewardSO`; quest rewards (`QuestDataSO.rewards`) granted at quest completion
- UI: `LevelBarUI`, `UI_LevelUpPopup`, optional `LevelTrackUI` / `LevelNodeUI`, `RewardItemUI`, `UI_QuestList`
- Quest UI: completed state on `QuestUI`, details with Track / Close buttons, progress bars, rewards on quest cards, `Quest.OnTrackChanged`, `QuestManager.OnQuestStateChanged`, dark theme prefabs
- `QuestUI.openDetailsOnHover` (off by default): a tap opens the details, hover is desktop-only
- The tracker shows the live objectives of the current step; the notifier announces step completed and quest completed (with rewards), with a fade animation
- EditMode tests for `LevelProgression`, `Quest`, `QuestStep`, quest state, quest data validation, texts and reward labels
- Sample scenes `SampleScene` (quests) and `LevelSample` (levels, rewards and quests), following the scene hierarchy convention (`///DEV/Managers`, screens under `@UI`)
- `CLAUDE.md` of the package
- All UI texts and sample content are in French

### Fixed
- `QuestManager.Init` created every runtime quest twice
- Removed an editor-only `using` (Plastic SCM) in `UI_QuestDetails` and `UI_QuestTracker` that broke player builds
- `QuestStep.Stop()` was never called: finished steps kept listening to game events
- `ExtendedQuestUI.Setup` threw on a completed quest
- `ObjectiveUI`, `UI_QuestTracker` and `QuestUI` never unsubscribed from their events
- Duplicate `ObjectiveTemplate (1)` / `RewardTemplate (2)` removed from the `UI_QuestDetails` prefab
- Activating an already active quest counted every progress twice (objectives subscribed twice); `QuestStep.Start/Stop` and `Quest.Active` are now idempotent
- Activating a completed quest threw `ArgumentOutOfRangeException`; it is now ignored
- `Quest.Active(false)` did not stop the objectives of the current step
- Quests without step, steps without objective, empty or duplicate ids: `QuestDataSO.IsValid` / `QuestStepDataSO.IsValid`, editor warnings in `OnValidate`, invalid quests ignored with an error by `QuestManager.Init`
- `QuestManager` no longer throws when the tracker or details UI is missing, or when `questsContainer` has no template
- `UI_QuestNotifier` and `UI_LevelUpPopup` stayed blocked after being disabled while displaying (queued notifications and level-ups are now shown when they come back)
- `QuestManager.ActivateQuest` threw on an unknown quest id
- Quest details panel: the Track and Close buttons did not react (its `CanvasGroup` blocked raycasts), and it reappeared when the quest list was reopened
- Quest list panel is now a modal canvas (own sorting order): clicks no longer go through it to the HUD buttons behind
- Only one quest can be tracked at a time (the previous one used to stay flagged as tracked)

## [1.0.0] - 2025-11-07
### Added
- Quest Manager
- Quest 
- Objectives
- UI Quest
- Notifier Quest
- Tracker Quest
- Sample Scene

[1.0.0]: https://github.com/AlexandreFlanquart/UnityPackage-ProgressionSystem/releases/tag/v1.0.0
[1.0.1]: https://github.com/AlexandreFlanquart/UnityPackage-ProgressionSystem/releases/tag/v1.0.1
