# CLAUDE.md

Guide pour Claude Code sur ce package.

## Identité

- **UPM :** `com.myunitypackage.progressionsystem` — namespace `MyUnityPackage.ProgressionSystem`, assembly `MyUnityPackage.ProgressionSystem`
- **Unity min :** 6000.0
- **Dépendances (non déclarées, installées dans le projet) :** Toolkit ≥ 1.0.14 (`ServiceLocator`, `MUPLogger`, `UI_Base`, `CanvasHelper.Shown/Hidden`, `ToolkitLocalization`), TextMeshPro. Aucune dépendance à I2 : le jeu fournit la traduction par `ToolkitLocalization.Translator`.

## Organisation

```
Runtime/Scripts/
├── Quest*.cs, ObjectiveBase.cs, IQuestObjective.cs   logique runtime des quêtes (classes pures, testées)
├── QuestManager.cs                                   charge/active/récompense/pilote les écrans
├── QuestState.cs                                     DTO de sauvegarde des quêtes
├── ProgressionText.cs                                traduction optionnelle (ToolkitLocalization)
├── Levels/                                           LevelProgression (pure), LevelProgressionSO, LevelManager
├── Combo/                                            ComboCounter (pure), ComboPraiseSO ; widget dans UI/Combo/
├── Rewards/                                          RewardSO, XpRewardSO
├── ScriptableObjects/                                QuestDataSO, QuestStepDataSO, ObjectiveDataSO (IsValid + OnValidate)
└── UI/                                               écrans UI_*, widgets (QuestUI, ObjectiveUI), Levels/ (LevelBarUI, LevelTrackUI, RewardItemUI, UI_LevelUpPopup, XpGainPresenter)
Runtime/Sprites/    ProgressFill.png
Tests/Editor/       LevelProgressionTests, QuestTests, ManagerTests (QuestManager et LevelManager), ComboTests
Samples~/           SampleScene (quêtes) et LevelSample (niveaux + quêtes) — renommé en Samples/ pour l'éditer
Samples~/Prefabs/   un prefab par écran (UI_*) + widgets : copiés dans les projets (jamais de variants), les GUID des scènes de sample pointent dessus
```

## Règles du package

- **Aucune persistance** : l'état s'expose par `GetState()` / `LoadState()` (DTO `[Serializable]` avec `schemaVersion`), la sauvegarde appartient au jeu ou au package UserBackend. Ne jamais écrire en PlayerPrefs ici.
- **Écrans** : `UI_<Nom> : UI_Base`, `Show()` / `Hide()` (jamais `SetActive`), prefab `UI_<Nom>` avec `BG - Image` et `SafeArea`, enregistrés dans le `ServiceLocator`, listeners retirés dans `OnDestroy`. Chaque écran a un champ `sortingOrder` appliqué dans `Awake` (Unity ne garde pas `overrideSorting` sur la racine d'un prefab). Les racines de prefab restent **actives**.
- **Données** : `XxxSO` avec `[Tooltip]` ; `QuestDataSO` / `QuestStepDataSO` valident leurs données (`IsValid`), `QuestManager.Init` ignore une quête invalide avec un message.
- **Textes affichés** : passer par `ProgressionText.Localize/Format` ; les formats et en-têtes sont des champs sérialisés (valeurs par défaut en français).
- **Récompenses** : `RewardSO.Grant()` ; format du libellé par `amountFormat` / `DefaultAmountFormat`.
- **Quêtes** : `Quest.Active` et `QuestStep.Start/Stop` sont idempotents (les objectifs ne s'abonnent jamais deux fois). Le chargement se fait en deux temps : `Restore` (silencieux) sur toutes les quêtes, puis `Resume` (événements, objectifs démarrés) ; un objectif démarré trop tôt verrait des quêtes pas encore restaurées. `QuestManager` n'annonce rien tant que `_loading` est vrai (notifier, `UI_QuestCompletedPopup`), et lance un seul `OnQuestStateChanged`.
- **Managers** : enregistrés avec `replaceExisting: true` (la nouvelle scène peut être chargée avant que l'ancienne soit déchargée) ; `QuestManager.OnDestroy` arrête les objectifs, sinon ils donnent leurs récompenses une seconde fois.
- **Niveau 1 en mode Auto** : donné par `LevelManager.LoadState` seulement, jamais au démarrage (une sauvegarde peut arriver plus tard).
- **Enchaînement d'UI par événements** : pas de prédicat sondé. `XpGainPresenter` attend `CanvasHelper.Shown` de l'écran de la barre, puis joue la `LevelBarUI` et la `UI_LevelUpPopup` ; les popups lèvent `Closed` à la fin de leur file, `Hide()` compris.
- **Files d'attente d'UI** : retirer un élément après l'avoir montré, pas avant (`Peek` puis `Dequeue`), et relancer la file dans `OnEnable` : désactiver l'objet coupe la coroutine sans exécuter la suite.
- **Noms d'objets d'UI** : `Rôle - Type` (`Close - Button`, `Title - Text (TMP)`, `Rewards - Panel`…).
- Ne pas renommer un champ sérialisé sans `[FormerlySerializedAs]` ; un nouveau fichier a son `.meta` commité avec lui.

## Validation

- `unity recompile --json` propre, tests EditMode (`Tests/Editor`) au vert.
- L'UI se valide en Play mode avec de vrais clics (raycast à l'écran, pas `onClick.Invoke()` : un `CanvasGroup` ou un `BG - Image` qui bloque ne se voit qu'ainsi).
- Livraison : skill `package-release` (remettre `Samples/` en `Samples~` avant de commiter).
