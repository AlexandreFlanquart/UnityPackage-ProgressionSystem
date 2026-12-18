# CLAUDE.md

Guide pour Claude Code sur ce package.

## Identité

- **UPM :** `com.myunitypackage.progressionsystem` — namespace `MyUnityPackage.ProgressionSystem`, assembly `MyUnityPackage.ProgressionSystem`
- **Unity min :** 6000.0
- **Dépendances (non déclarées, installées dans le projet) :** Toolkit (`ServiceLocator`, `MUPLogger`, `UI_Base`, `CanvasHelper.Shown/Hidden`), TextMeshPro. I2 Localization optionnel (`I2LOC_PRESENT`, jamais dans `references`).

## Organisation

```
Runtime/Scripts/
├── Quest*.cs, ObjectiveBase.cs, IQuestObjective.cs   logique runtime des quêtes (classes pures, testées)
├── QuestManager.cs                                   charge/active/récompense/pilote les écrans
├── QuestState.cs                                     DTO de sauvegarde des quêtes
├── ProgressionText.cs                                traduction optionnelle (I2)
├── Levels/                                           LevelProgression (pure), LevelProgressionSO, LevelManager
├── Combo/                                            ComboCounter (pure), ComboPraiseSO ; widget dans UI/Combo/
├── Rewards/                                          RewardSO, XpRewardSO
├── ScriptableObjects/                                QuestDataSO, QuestStepDataSO, ObjectiveDataSO (IsValid + OnValidate)
└── UI/                                               écrans UI_*, widgets (QuestUI, ObjectiveUI), Levels/ (LevelBarUI, LevelTrackUI, RewardItemUI, UI_LevelUpPopup)
Runtime/Sprites/    ProgressFill.png
Tests/Editor/       LevelProgressionTests, QuestTests, ComboTests
Samples~/           SampleScene (quêtes) et LevelSample (niveaux + quêtes) — renommé en Samples/ pour l'éditer
Samples~/Prefabs/   un prefab par écran (UI_*) + widgets : copiés dans les projets (jamais de variants), les GUID des scènes de sample pointent dessus
```

## Règles du package

- **Aucune persistance** : l'état s'expose par `GetState()` / `LoadState()` (DTO `[Serializable]` avec `schemaVersion`), la sauvegarde appartient au jeu ou au package Requests. Ne jamais écrire en PlayerPrefs ici.
- **Écrans** : `UI_<Nom> : UI_Base`, `Show()` / `Hide()` (jamais `SetActive`), prefab `UI_<Nom>` avec `BG - Image` et `SafeArea`, enregistrés dans le `ServiceLocator`, listeners retirés dans `OnDestroy`. Chaque écran a un champ `sortingOrder` appliqué dans `Awake` (Unity ne garde pas `overrideSorting` sur la racine d'un prefab). Les racines de prefab restent **actives**.
- **Données** : `XxxSO` avec `[Tooltip]` ; `QuestDataSO` / `QuestStepDataSO` valident leurs données (`IsValid`), `QuestManager.Init` ignore une quête invalide avec un message.
- **Textes affichés** : passer par `ProgressionText.Localize/Format` ; les formats et en-têtes sont des champs sérialisés (valeurs par défaut en français).
- **Récompenses** : `RewardSO.Grant()` ; format du libellé par `amountFormat` / `DefaultAmountFormat`.
- **Quêtes** : `Quest.Active` et `QuestStep.Start/Stop` sont idempotents (les objectifs ne s'abonnent jamais deux fois) ; `Quest.LoadState` ne déclenche ni récompense ni notification. `QuestManager` n'annonce rien tant que `_loading` est vrai (notifier, `UI_QuestCompletedPopup`).
- **Enchaînement d'UI par événements** : pas de prédicat sondé. `LevelBarUI` attend `CanvasHelper.Shown` de son écran et `UI_LevelUpPopup.Closed` ; les popups lèvent `Closed` à la fin de leur file. `IsCovered` n'existe plus que pour compatibilité.
- **Noms d'objets d'UI** : `Rôle - Type` (`Close - Button`, `Title - Text (TMP)`, `Rewards - Panel`…).
- Ne pas renommer un champ sérialisé sans `[FormerlySerializedAs]` ; un nouveau fichier a son `.meta` commité avec lui.

## Validation

- `unity recompile --json` propre, tests EditMode (`LevelProgressionTests`, `QuestTests`) au vert.
- L'UI se valide en Play mode avec de vrais clics (raycast à l'écran, pas `onClick.Invoke()` : un `CanvasGroup` ou un `BG - Image` qui bloque ne se voit qu'ainsi).
- Livraison : skill `package-release` (remettre `Samples/` en `Samples~` avant de commiter).
