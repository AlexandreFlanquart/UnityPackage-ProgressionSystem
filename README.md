# Progression System (Quêtes, niveaux et récompenses)

## Présentation

Système de progression pour les jeux Unity : **quêtes** (étapes, objectifs, récompenses), **niveaux** avec XP, et **récompenses** communes aux deux. Tout est piloté par des ScriptableObjects et des prefabs réglables dans l'inspecteur. Le package **ne sauvegarde rien** : il expose son état (`GetState` / `LoadState`) pour le package de sauvegarde ou le backend du jeu.

---

## Prérequis

- **Toolkit** (`com.myunitypackage.toolkit` : `ServiceLocator`, `MUPLogger`, `UI_Base`) et **TextMeshProUGUI** (`com.unity.ugui`) installés dans le projet. Ils ne sont pas déclarés dans `package.json` (UPM n'accepte pas les dépendances par URL git).
- **I2 Localization** : optionnel (voir « Localisation »).

---

## Architecture

| Élément | Rôle |
|---|---|
| `RewardSO` (+ `XpRewardSO`) | Une récompense. Un jeu dérive `RewardSO` pour ses propres types (monnaie, objet…). |
| `QuestDataSO`, `QuestStepDataSO`, `ObjectiveDataSO` | Données des quêtes. |
| `Quest`, `QuestStep`, `ObjectiveBase` | Logique runtime, testée en EditMode. |
| `QuestManager` | Charge les quêtes, les active, donne les récompenses, pilote les écrans. |
| `LevelProgressionSO`, `LevelProgression`, `LevelManager` | Niveaux, XP et récompenses de niveau. |
| **Écrans** `UI_QuestPanel`, `UI_QuestNotifier`, `UI_QuestTracker`, `UI_QuestCompletedPopup`, `UI_LevelUpPopup` | Héritent de `UI_Base` : affichés par `Show()` / `Hide()`, un prefab `UI_<Nom>` chacun (Canvas + CanvasGroup + CanvasHelper, `BG - Image`, `SafeArea`). |
| **Widgets** `QuestUI` (carte), `LevelBarUI`, `LevelTrackUI`, `RewardItemUI`, `ObjectiveUI` | Éléments placés dans le HUD ou dans un écran. |

Les écrans se retrouvent par le `ServiceLocator` ; chacun est facultatif (`QuestManager` ignore un écran absent).

---

## Quêtes

1. **Créer une quête**
   - Un asset `QuestDataSO` avec un **identifiant unique**, des étapes (`QuestStepDataSO`, au moins un objectif chacune) et des récompenses (`RewardSO`, données automatiquement à la fin de la quête).
   - Nouveaux types d'objectifs : dérivez `ObjectiveDataSO` (données) et `ObjectiveBase` (runtime : `Start` s'abonne aux événements du jeu, `Stop` s'en désabonne).
   - Une quête invalide (identifiant vide ou en double, aucune étape, étape sans objectif) est **ignorée au chargement** avec un message dans la console ; l'inspecteur affiche un avertissement dès l'édition.
2. **Mettre en place**
   - Les prefabs d'écran ne sont pas dans `Runtime` : ils sont fournis dans le sample **Quests and levels** (`Prefabs/`). Importez-le (Package Manager > Samples > Import) puis **utilisez les copies** dans votre projet : un prefab de package en lecture seule obligerait à des variants dont les overrides se perdent. Gardez-les comme prefabs autonomes et adaptez-les à votre direction artistique.
   - Placez `UI_QuestPanel`, `UI_QuestNotifier`, `UI_QuestTracker` sous `@UI`.
   - Placez un `QuestManager` (dans `Managers`) et renseignez sa liste `quests` : les `QuestDataSO` à charger. Si elle est vide, tous les `QuestDataSO` de `Resources/Quest/QuestSO` sont chargés.
   - **Appelez `QuestManager.Init()`** quand la scène est prête (par exemple dans le `Start` de votre jeu) : il crée une instance runtime (`Quest`) et une carte d'UI par quête.
   - Ouvrez le journal avec `UI_QuestPanel.Show()` (par exemple depuis un bouton du HUD).
3. **Activer**
   - `QuestManager.ActivateQuest("Quest1")` démarre et annonce la quête. Sans effet si elle est déjà active ou terminée. `ActivateQuest("Quest1", false)` l'annonce sans le bouton **Voir** (journal pas encore accessible).
   - `Quest.Active(false)` met une quête en pause (ses objectifs cessent de compter).
4. **Progression**
   - Quand tous les objectifs d'une étape sont terminés, l'étape est arrêtée et la quête passe à la suivante. À la dernière, la quête est complétée et ses récompenses sont données.
   - Événements : `Quest.OnProgressionChanged`, `OnCompleted`, `OnStarted`, `OnTrackChanged` ; `QuestManager.OnQuestStateChanged`.

### Écrans de quêtes

- **`UI_QuestPanel`** : le journal, un seul écran. À gauche (ou en haut) la liste : une carte par quête, en trois états (verrouillée, en cours, terminée), avec progression et récompenses, et les onglets **En cours / Terminées** (l'onglet sélectionné est le bouton non interactable : réglez sa couleur *Disabled*). À côté, la zone de détail remplie avec la quête sélectionnée : titre, description, objectifs de l'étape en cours, récompenses, bouton **Suivre / Ne plus suivre**. Elle se met à jour quand la quête progresse. Un tap sur une carte sélectionne la quête (`QuestUI.selectedImage` marque la carte) ; à l'ouverture, la quête suivie ou la première quête ouverte est sélectionnée. `QuestManager.ShowQuest(quest)` ouvre le journal sur une quête précise. `detailsRoot` (optionnel) est masqué tant qu'aucune quête n'est sélectionnée.
- Liste des étapes (optionnelle) : `stepTemplate` (un `QuestStepUI`) et `stepContainer` sur `UI_QuestPanel` ; chaque étape a un titre (`QuestStepDataSO`) et s'affiche « Fait », en cours (compteur) ou « Ensuite ».
- Bouton **Voir** (optionnel) : `viewButton` sur `UI_QuestNotifier` ouvre la liste et le détail de la quête annoncée.
- **`UI_QuestTracker`** : la quête suivie (une seule à la fois) avec ses objectifs en direct. Un clic le réduit en un panel compact (titre et compteur), un clic sur celui-ci le rouvre (`SetCollapsed`, `startCollapsed`). `stepPanels` lie des panels à une étape par son index (0 = première) : chacun n'est visible que pendant cette étape (plusieurs entrées possibles par étape, par exemple une sous le panel déplié et une sous le panel replié ; aucun panel une fois la quête terminée). `ObjectiveUI.hideCountIfSingle` masque le compteur et la barre d'un objectif à effectif unique.
- **`UI_QuestNotifier`** : bannière en file d'attente pour une quête débloquée, une étape terminée (`notifyStepCompleted`) ou une quête terminée avec ses récompenses (`notifyQuestCompleted`), avec animation.
- **`UI_QuestCompletedPopup`** (optionnel) : popup plein écran à la fin d'une quête, avec son titre, son `completionMessage` (champ du `QuestDataSO`, par exemple « Va voir la maison de Mélodie ») et ses récompenses ; bouton **Continuer**, file d'attente, événement `Closed`. Avec ce popup, décochez `notifyQuestCompleted` sur la bannière pour ne pas annoncer deux fois.
- Une sauvegarde chargée (`LoadState`) n'annonce rien : ni étape, ni quête terminée (les récompenses d'une quête complétée pendant le chargement sont tout de même données).
- Barres de progression : `QuestUI`, `UI_QuestPanel` et `ObjectiveUI` ont un champ `progressFill` (Image de type Filled). Utilisez le sprite `Runtime/Sprites/ProgressFill.png` (un sprite à coins arrondis se déforme en mode Filled).

### Ordre d'affichage

Chaque écran a un champ `sortingOrder` appliqué au démarrage : une fois sous `@UI`, il se dessine et reçoit les clics au-dessus du HUD (tracker 3 < liste 5 < détail 6 < notification 7 < popup de niveau 10 < popup de quête terminée 60). Les prefabs ont un `CanvasScaler` de référence 800×600 (celui de `@UI` des samples) ; sous `@UI` c'est le scaler de `@UI` qui s'applique.

---

## Combos et louanges

Un score de série : « Super ! » quand le joueur enchaîne les réussites. Rien n'est sauvegardé.

1. **Créer** un `ComboPraiseSO` (`ScriptableObjects/Progression/ComboPraiseSO`) : une entrée par palier (nombre exact de réussites d'affilée, texte ou terme de localisation, couleur, son `SoundSO` facultatif).
2. **Placer** le widget : copiez le prefab `ComboPraiseUI` du sample dans votre projet, mettez-le dans le Canvas du jeu et donnez-lui le `ComboPraiseSO`. Laissez son GameObject actif : il se masque avec son `CanvasGroup` et ne bloque aucun clic.
3. **Brancher** : `RegisterSuccess()` à chaque réussite (renvoie `true` quand une louange s'affiche, pour remplacer un autre message), `RegisterFailure()` à chaque erreur, `ResetCombo()` à chaque nouvelle manche.

`Count` et `Best` donnent la série en cours et la meilleure. Au-delà du dernier palier, rien ne s'affiche : ajoutez une entrée par longueur à féliciter. `ComboCounter` seul sert à compter sans affichage.

---

## Niveaux, XP et récompenses

1. **Créer** un `LevelProgressionSO` (`ScriptableObjects/Progression/LevelProgressionSO`) : XP requise et récompenses par niveau (le niveau 1 est le niveau de départ). Le menu contextuel *Fill XP from formula* remplit les XP avec `baseXp × growth^(n-1)`.
2. **Placer** un `LevelManager` (dans `Managers`) avec ce `LevelProgressionSO` et un mode :
   - **Auto** : les récompenses sont données dès que le niveau est atteint ;
   - **Claim** : le joueur les réclame (bouton de la popup ou de la liste, ou `LevelManager.Claim(level)`).
3. **Donner de l'XP** : `LevelManager.AddXp(int)`, ou une récompense `XpRewardSO` (quête, niveau…). Les XP reçues pendant un passage de niveau sont mises en file pour garder les événements dans l'ordre.
   - **Retour visuel et sonore** : `LevelBarUI` (`gainSound`, `pulseTarget`, `minFillDuration`) et `UI_LevelUpPopup` (`showSound`, message par niveau du `LevelProgressionSO`). Les sons sont des `SoundSO` du Toolkit (un `SFXManager` doit être dans la scène).
   - **Séquence de gain** : `XpGainPresenter` joue chaque gain d'XP en une séquence — intro optionnelle (`onGainIntro` + `gainIntroDuration`, pour brancher par exemple une icône d'XP aspirée vers la barre), remplissage de la `LevelBarUI` à travers les niveaux franchis, puis la `UI_LevelUpPopup` pour les niveaux gagnés. **Auto Play** coché : le gain se joue dès que l'écran de la barre (le `UI_Base` parent) est affiché. Décoché : le jeu appelle `await presenter.PlayPending()` aux moments qu'il choisit. Masquer l'écran coupe la séquence et garde le gain en attente. `Finished` / `IsPending` permettent d'enchaîner après. La barre (`Animate On Xp Change` décoché) et la popup (`Show On Level Up` décoché) ne sont alors que des vues ; cochés, elles fonctionnent seules sans présentateur.
   - **Niveau conditionnel** : `SetLevelCondition(level => …)` bloque un niveau tant que le jeu ne l'autorise pas (événement d'histoire) ; l'XP continue de s'accumuler. Appelez `RefreshLevel()` quand la condition change.
4. **UI** :
   - `UI_LevelUpPopup` : popup animée « Niveau X » avec les récompenses, en file d'attente si plusieurs niveaux sont gagnés d'un coup ; bouton Réclamer en mode Claim ; se ferme seule après `autoHideDelay` quand il n'y a rien à réclamer (0 = attendre le bouton) ;
   - `LevelBarUI` : barre d'XP animée, avec une pastille optionnelle (`claimBadge`) qui compte les niveaux à réclamer (`LevelManager.PendingClaimCount`, événement `OnPendingClaimsChanged`) ;
   - `LevelTrackUI` (optionnel) : liste défilante de tous les niveaux (verrouillé / à réclamer / réclamé).

### Récompenses

`RewardSO` (nom, icône, quantité, format du libellé) est utilisé par les niveaux et les quêtes. `XpRewardSO` donne de l'XP au `LevelManager` ; une quête peut donc donner de l'XP comme n'importe quelle autre récompense. Pour un nouveau type, dérivez `RewardSO`, implémentez `Grant()` et, si besoin, surchargez `DefaultAmountFormat` (voir `MUP_PS_CoinRewardSO` dans le sample).

---

## Sauvegarde : l'état est exposé, rien n'est persisté

La persistance (PlayerPrefs, Firestore via le package Requests…) est à la charge du jeu ou du package de sauvegarde.

- `LevelManager.GetState()` / `LoadState(ProgressionState)` : XP totale et niveaux réclamés. En mode Auto, `LoadState` réclame les niveaux non marqués comme réclamés.
- `QuestManager.GetState()` / `LoadState(QuestsState)` : pour chaque quête son statut, son étape et la progression des objectifs de l'étape, plus la quête suivie. Appelez `LoadState` **après `Init()`**. Rien n'est annoncé ni donné au chargement (pas de notification, pas de récompense).
- Lors d'un changement de joueur (déconnexion, autre compte), appelez `QuestManager.ResetProgress()` et `LevelManager.ResetProgress()` avant de charger : `LoadState` ne touche pas aux quêtes absentes de la sauvegarde.

Les états sont des classes `[Serializable]` compatibles `JsonUtility`, avec un `schemaVersion` pour migrer les anciennes sauvegardes :

```csharp
string json = JsonUtility.ToJson(questManager.GetState());
// ... plus tard, après questManager.Init()
questManager.LoadState(JsonUtility.FromJson<QuestsState>(json));
```

Sans cela, une quête rejouée après relance redonne ses récompenses. Si vous écrivez vos propres objectifs, `ObjectiveBase` restaure sa progression tout seul (`Restore`).

`LevelManager` et `QuestManager` sont des composants de scène : changer de scène détruit leur état, sauf si le jeu le conserve (`GetState()` avant, `LoadState()` après, ou objets persistants). Il ne peut y avoir qu'un seul de chaque à la fois.

---

## Localisation

Optionnelle, comme dans le Toolkit : avec **I2 Localization** installé (define `I2LOC_PRESENT` posé par l'asmdef), les textes construits par le code sont traduits : le texte est utilisé comme terme I2 (titres et descriptions de quêtes et d'objectifs, noms de récompenses, formats, en-têtes). Un terme inconnu, ou l'absence d'I2, laisse le texte tel quel. Les libellés statiques des prefabs se traduisent avec le composant `Localize` d'I2 sur le prefab copié dans votre projet. La langue est lue au moment où l'écran est rempli.

Si I2 est sous `Assets` sans définition d'assembly, le package ne peut pas l'appeler : le jeu fournit la traduction avec `ProgressionText.Translator = terme => LocalizationManager.GetTranslation(terme);`.

---

## Samples

Importez le sample **Quests and levels** : il contient aussi les prefabs d'UI (`Prefabs/` : `UI_QuestPanel`, `UI_QuestNotifier`, `UI_QuestTracker`, `UI_LevelUpPopup`, `LevelBarUI`, `LevelTrackUI`, `QuestUITemplate`), à copier dans votre projet comme point de départ.
- **SampleScene** : les quêtes (liste, détail, suivi, notifications) avec des boutons pour ramasser des pièces et tuer des monstres. Les récompenses vont au `LevelManager` et au portefeuille, sans UI de niveau.
- **LevelSample** : niveaux, récompenses et quêtes ensemble : +XP, bascule Auto / Manuel, réinitialisation, pastille de récompenses, piste de niveaux. Terminer `Quest1` donne 50 XP et 100 pièces. Rien n'est sauvegardé : tout repart de zéro à chaque lancement.

Les scènes suivent la hiérarchie conventionnelle : `$Rendering`, `@UI` (HUD et écrans), `EventSystem`, `///DEV` (caméra et `Managers`, un enfant par manager).
