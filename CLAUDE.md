# CLAUDE.md – ekke-deathrun-game

Átadó (handover) dokumentum Claude Code számára. A repo gyökerében van, így Claude Code minden munkamenet elején automatikusan beolvassa.

## 1. A projekt

- **Mi ez:** 2D stickman deathrun játék Unityben. Egyetemi beadandó (határidő kb. december eleje), később esetleg Steam-kiadás.
- **Játékmenet:** futók (játékos vagy bot) egy hosszú, oldalra görgető pályán futnak a cél felé; egy activator a pálya alatti folyosón járva, gombokkal csapdákat süt el. Klasszikus győzelem: ha legalább egy futó beér, a futók nyernek.
- **Beadandó = egyjátékos** (játékos + botok). Multiplayer később, de a kód már most úgy készül, hogy hozzáadható legyen (lásd 5. pont).
- **Részletes terv:** a projektterv egy Claude Docs dokumentumban van (game design, architektúra, ütemterv, bot-architektúra, multiplayer-szemlélet). Ha kérdés van a szándékról, kérdezz rá.

## 2. Együttműködési szabályok (fontos)

- A felhasználóval magyarul kommunikálj, lazán, tegezve.
- **Tanulási projekt.** A felhasználó C#/backend fejlesztő, Unityben kezdő. Kódolj blokkonként, minden blokk után rövid magyarázattal (mit csinál és miért). Ne írj át nagy részeket magyarázat nélkül. Ha egy mintát már ismer, írhatsz többet egyben.
- **Clean code, kevés komment.** Komment csak oda kerüljön, ahol a kód magától nem érthető (nem nyilvánvaló „miért”, fizikai képlet, Unity-sajátosság). A magyarázat a chatbe való, nem a forrásba. Kövesd a projekt meglévő szerkezetét és konvencióit.
- Ha kell komment, **mindig a kódsor fölé**, saját sorba. Soha ne a sor végére.
- Commit üzenetekbe és PR-leírásokba **soha ne írj `Co-Authored-By: Claude`** vagy más AI-hivatkozást.
- **Scene-, prefab- és asset-fájlokat (`.unity`, `.prefab`, `.asset`) ne szerkessz szövegként.** A Macen a Unity CLI-vel (8. pont), az Editor API-n át (`AssetDatabase`, `SerializedObject`, `EditorSceneManager`) te hozod létre és állítod be őket, Play módon kívül (a felhasználó kérése, 2026. nov. 20.). Mentés előtt ellenőrizd, hogy a scene nem dirty, utána nézd meg a `git diff`-et. CLI nélkül (más gépen) írd le lépésenként, mit kell kattintania.
- Ne generálj `.meta` fájlokat kézzel; ezeket a Unity készíti.
- Előbb működjön, utána legyen szép: a csiszolás az 5. hét feladata.

## 3. Technikai környezet

- **Unity:** Unity 6.6, Universal 2D (URP) sablon. A repóban `6000.6.0f1` szerepel; a Macen `6000.6.8f1` (Apple Silicon) van telepítve, és a projekt helyben erre frissült (patch-verzió, kompatibilis). A verzióváltást (`ProjectVersion.txt`, `Packages/manifest.json`, `packages-lock.json`) csak akkor commitold, ha minden gép átállt a `6000.6.8f1`-re. Ellenőrizd: `ProjectSettings/ProjectVersion.txt`.
- **Csomagok:** Input System, Cinemachine (3.x), 2D Tilemap Editor + Extras, 2D Animation, TextMeshPro (Unity 6-ban a `com.unity.ugui` része).
- **Gépek:**
  - Windows desktop (eddigi fő gép, Rider-rel).
  - MacBook M1, 8 GB RAM – mostantól VS Code-dal (Rider helyett, a memória miatt).
  - Dell laptop Ubuntuval (alkalomszerűen).
- **Git:** privát GitHub repo (`ekke-deathrun-game`). A munka a **`project-setup`** ágon folyik; a `main` csak az „Initial check-in” commitot tartalmazza. Unity `.gitignore`, `.idea/` kizárva.
- **Git LFS használatban van:** a `.gitattributes` a képeket (`*.png` stb.), hangokat, 3D modelleket LFS-sel tárolja. Minden gépen kell a `git lfs install`, különben a képek helyett csak 129 bájtos pointer-fájlok jönnek le (Macen: `brew install git-lfs`, `git lfs install`, `git lfs pull`).

## 4. Kódbázis állapota (2026. nov. 10.)

Minden saját kód: `Assets/_Project/`. Mappák: `Scripts/{Core,Characters,Traps,AI,UI,Camera}`, `Prefabs`, `Art` (`Stickman`, `Tiles`), `Audio`, `Animations`, `Input`, `Scenes` (`Map01`).

### Mozgás és karakter (`Scripts/Characters`)

- `IRunnerInput` – Move (float), JumpPressed (egy képkocka), SlideHeld.
- `PlayerRunnerInput` – billentyűzetről (GameControls, `Runner` action map).
- `RunnerController` – futás, ugrás, dupla ugrás, guggolás/csúszás állapotgép (`RunnerState`: Normal, Crouching, Sliding), long jump (csúszásból), falfogás `AnimationCurve`-vel, falugrás. Publikus állapot: `State`, `IsGrounded`, `IsOnWall`, `WallSide`, `Velocity`, `AirJumpsLeft`. A talajellenőrző metódus neve `CheckGrounded()`.
- `RunnerHealth` – halál (`Died` esemény), ragdoll indítás, ideiglenes újraéledés R-rel.
- `StickmanAnimator` – procedurális animáció (pózok, SmoothDamp, szaltó, landolás); a felhasználó módosította.
- `StickmanRagdoll` – halálkor a testrészek Rigidbody2D-i bekapcsolnak (HingeJoint2D-k).
- `IActivatorInput`, `PlayerActivatorInput` – activator input (`Activator` action map, E).

### Csapdák (`Scripts/Traps`)

- `Trap` – absztrakt alaposztály (Template Method): egyszer használatos vagy újratöltős, `CanActivate`, `Activate()`, `protected abstract OnActivate()`, `ResetTrap()` + `virtual OnReset()`, `button` (gomb a folyosón, `ButtonPosition`), `[ContextMenu("Test Activate")]`.
- `MovingTrap` – egy script a tüskére és a présre (irány + távolság); jelenleg coroutine-nal mozog.
- `TrapdoorTrap` – a padló collidere és renderere kikapcsol.
- `KillZone` – trigger, megöli a futót (`GetComponentInParent<RunnerHealth>`).
- `TrapActivator` – a legközelebbi, még használható csapda gombját keresi hatótávon belül.

### Botok (`Scripts/AI`)

- `BotHint` (+ `BotAction` enum) – jelzők a pályán.
- `BotRunnerInput` – jelzők + egyszerű veszély- és szakadékérzékelés. Ezt fogjuk leváltani az új bot-architektúrára.

### Egyéb

- Input Actions: `Input/GameControls` (generált C# osztály).
- Layerek: Ground (8), Runner (9), Hazard (10); a Runner–Runner ütközés ki van kapcsolva.
- Prefabok: `Runner`, `BotRunner` (prefab-változat).
- Kamera: Cinemachine 2D.

**Névtér:** minden saját script a `Deathrun` névtérben van (a generált `GameControls` kivételével); új scriptet is ide tegyél. CLI-s `script eval`-ban: `Deathrun.GameManager` stb.

**Technikai adósság:** a nov. 23-i takarítás óta nincs ismert (a `RunnerController` mozgáslogikája a `RunnerMotor`-ban, a `Capsule` placeholder és a CS0618 warning megszűnt). Nyitott: a Unity-verzió commitolása (3. pont).

## 5. Elfogadott architektúra-döntések

**Bot-architektúra:** Navigáció (Start/Finish/útvonalpontok) → Szenzorok (raycastok: talaj, terepprofil, akadályprofil, fejtér, falpár, veszély, gyanús helyek, saját állapot, cél) → késleltetett észlelés (a külvilág 0,2–0,35 s-mal késve, a saját test azonnal) → Tervező (először szabályok, később röppálya-szimuláció, Strategy interfész mögött) → Állapotgép (Run, Jump, Slide, Wait, WallHold, Stuck, Dead, Finished) → `IRunnerInput`.

Botprofil (ScriptableObject): reakcióidő, pontatlanság, mérési szórás, bátorság, türelem, pályaismeret, látótávolság-szorzó. A botok tanulnak egymástól (ahol egy bot meghalt, ott óvatosabbak). A BotHint csak ritka felülírás. Az activator bot test nélküli „rendező”, szimulált gombséta-idővel és reakcióidővel.

**Multiplayer-szemlélet:** a kliens dönt a saját mozgásáról, a szerver a csapdákról, halálról, körről és botokról. Előkészítés: időalapú csapdák (indítás ideje + képlet a coroutine helyett); `IRunnerView` interfész az animátornak; input fizikai lépésenként egy csomagban; botonként magos (seed) véletlen; a szimuláció és a megjelenítés szétválasztva.

## 6. Hol tartunk (2026. nov. 23.)

Részletes átadó: Claude Docs, „ekke-deathrun-game – hol tartunk”: https://claude.ai/artifact/1Upupu39dGj33q5CFKmt8d (a nov. 16-i állapot; Claude Code-ból nem mindig olvasható, ilyenkor ez a fájl a mérvadó).

**Kész** (mind beolvasztva a `project-setup`-ba):
1. `MovementSettings` (`a4d767f`), 2. `IRunnerView` (`f643d18`), 3. bot-szenzorok + debug-címke (`5e51fa3`),
4. időalapú csapdák + botonkénti magos véletlen (`90ea97e`), 5. `BotBrain` állapotgép + `RuleBasedPlanner` (`c89ca66`, a `BotRunnerInput` és a hintek törölve),
6. `GameManager` kör-logika + `RoundHud` (`339f5e5`), 7. szerepválasztás + `ActivatorBot` (`8dfc4db`),
8. főmenü szerepgombokkal (`9208131`), 9. spectator-kamera a játékos halála után (`155ccb6`),
10. futónkénti szín, `RunnerAppearance` (`9403e76`),
11. késleltetett észlelés + `BotProfile` (`bf6e9f3`): `PerceptionDelay` gyűrűpuffer (a külvilág késik, a `Self`/`Target` friss), mérési zaj, látótáv-szorzó, időzítési pontatlanság a tervezőben; a `GameManager` meccsenként keverve osztja ki a profilokat (`Settings/BotProfiles`: Cautious, Average, Reckless),
12. óvatosság és tanulás (`ae3eb73`): `TryBeCautious` (halálhely / ismert élesített csapda előtt a `Courage` és a `Patience` szerint megáll), `MapKnowledge` (melyik csapdáról tud), a `DeathMemory` meccsenként ürül.

Ezzel a 4. hét listája és a 6. lépés (reakcióidő + profilok) kész.

**Kész** (a 13–15. beolvasztva és pusholva nov. 20-án, a 16–18. nov. 23-án; a #1 issue lezárva):

13. dobozszenzor + szimulációs tervező (`71414db`, `feat/sim-planner`; terv: `~/.claude/plans/rustling-enchanting-spring.md`, a research után helyi előre-szimuláció, platformgráf nélkül):
    - `RunnerMotor` (Characters): a mozgásszabályok fizika nélkül; a `RunnerController` és a bot-szimuláció is ezt hívja.
    - `OccupancyMap` (0,25 m-es közös rács, a csapdák colliderei nélkül) + `BoxSensor` (látóablak és csapda-dobozok a `BotPerception`-ben, késleltetve) + `BotWorldView` (lekérdezés és söprés).
    - `RunnerSimulator` + `Maneuver`/`ManeuverLibrary` (Ground/Air/Wall manőverek) + `SimulationPlanner` (best-first keresés, kb. 120 szimulációs keret, „szabad út” gyorsút, a várakozó és óvatos szabályok a `RuleBasedPlanner.TryCaution`-ből). `BotBrain`: `useSimulation` kapcsoló, `BotState.Maneuver`.
    - Activatorként csapda nélkül szinte minden kört egy bot nyer (a kehely-mászás: dupla ugrás a falra → falugrás → falugrás + levegőugrás). A szimuláció és a valóság eltérése többnyire < 0,5 m.
14. tervezési keret + terv-újrahasznosítás (`a8c709b`, `perf/planner-budget`, GitHub issue #1): `PlanningBudget` (képkockánként kb. 2 ms teljes keresés, a kimaradó a következő képkockában; 0,1 s várakozás után képkockánként legfeljebb egy plusz keresés), a `SimulationPlanner` megjegyzi a láncot és a hátralévő lépéseket újraszimulálva követi. Mérés 24 bottal, Release-ben: a szokásos csúcs kb. 7 ms/képkocka (egy keresés), néha 16 ms; a 17. pont ezt tovább vitte.
15. az activator személyisége (`feat/activator-profile`): `ActivatorProfile` (`WalkSpeed`, `ReactionTime`, `TimingError`, `Anticipation`, `Patience`), az `ActivatorBot` a futó sebességéből becsüli az érkezést, és körönként maggal sorsol profilt; a `Trap` kapott `StrikeDelay`-t (a `MovingTrap`-nél `riseTime`) és `StrikeX`-et (a colliderek közepe, mert a prés pivotja a zóna szélén van). Teszt futóként: Rookie és Average ellen a futók nyernek (a présnél körönként 1–2 halál), a Veteran gyakran mindenkit megöl. Profilok (`0577689`): `Settings/ActivatorProfiles` (Rookie / Average / Veteran: walk 4/5/6, reakció 0,3–0,5 / 0,2–0,35 / 0,15–0,25, timing error 0,25/0,15/0,07, anticipation 0,3/0,6/0,9, patience 0/0,3/0,6), a Map01 `ActivatorBot` `Profiles` listájában; üres listánál az alapprofil (Average) játszik.
16. óvatos megállás a zóna előtt (`ade81c1`): a `Trap` `StrikeXMin`/`StrikeXMax`-ot ad a colliderekből, a `SuspiciousSpotSensor` a zóna közeli szélét jelzi a pivot helyett (a présnél a pivot a túlsó szélen, a csapóajtónál 7 m-re van), a `RuleBasedPlanner` `trapClearance` (0,5 m) ráhagyással áll meg a csapda, és `spotRadius`-szal a halálhely előtt.
17. több képkockás (anytime) keresés (`b199e42`, #1): a `PlanningBudget` időszeleteket ad (képkockánként 2 ms, plusz egy 0,5 ms-os garantált szelet annak, aki 0,1 s óta nem kapott); a `SimulationPlanner` keresése (`BeginSearch` / `ExpandSearch` / `CompleteSearch`) szimulációnként nézi a határidőt, és onnan tervez, ahová a bot a keresés várható ideje alatt a mostani inputtal eljut (`RunnerSimulator.Hold`; a várható időt botonként tanulja, legfeljebb 0,25 s); a végén a valódi helyről újraszimulálva követi a láncot. Mérés: 4 bot Debugban 2,1–2,5 ms/képkocka csúcs (előtte 14–25), 24 bot Release-ben 2,2–2,7 ms (előtte kb. 7, néha 16); a célba érés nem romlott. A keret a `PlanningBudget.FrameMilliseconds`-szal hangolható.
18. gore (`c55a4ef`, `584b511`, `dfe8e0b`, `Scripts/Gore`):
    - **Halálnem és leválás:** a `DeathCause` (Generic, Crush, Spikes, Burn, Fall) a `KillZone`-on állítható. A `GoreRules` (`Settings/GoreRules`) halálnemenként adja meg, hány kar és láb válik le, a fej esélyét, a lökést, a tüskére ragadást, a vér mennyiségét (`Blood`) és az elszenesedést (`Char`). A `StickmanGore` a halál helyéből és sorszámából számolt maggal sorsol (`RunnerHealth.DeathSeed`).
    - **Tüske:** csak akkor ragad, ha a futó a tüske fölött hal meg. A halál után 0,5 s-ig az a testrész (legfeljebb kettő) lesz Kinematic, amelyik belelóg a tüske colliderébe; a tüske visszahúzódásakor leesik.
    - **Ragdoll-javítás:** a `HingeJoint2D`-k `autoConfigureConnectedAnchor`-ja ki van kapcsolva (`StickmanRagdoll.Awake`), különben halálkor a csuklók méterekre szétugranak.
    - **Vér:** a `Blood` prefab (Map01) `ParticleSystem`-jének cseppjei 2D-ben ütköznek a Ground layerrel; a `BloodSplatter` a becsapódásnál foltot tesz le egy 300-as körpufferből, a csapdákra nem. A foltok a meccs elején (`ChooseRole`) ürülnek. A csonk és a tüskére ragadt rész egy ideig vérzik. A futók sprite-jai a 9–11. sortingOrderen vannak (a foltok az 1., a cseppek a 12. rétegen).
    - **Láva és kapcsoló:** a lávában meghaló futó 0,6 s alatt elszenesedik (`RunnerAppearance.Char`), szét nem esik. A főmenü „Gore: on/off” gombja (`GoreSettings`, PlayerPrefs) kikapcsolja a leválást, a ragadást és a vért; az égést nem.

**Kész** (nov. 23., helyben commitolva a `feat/game-feel` ágig, egymásra épülő ágakon: `chore/tech-debt` → `feat/new-traps` → `feat/activator-body` → `feat/game-feel`; még nincs beolvasztva és pusholva):

19. technikai adósság (`61f6e53`): `Deathrun` névtér, a `Capsule` placeholder és a CS0618 warning megszűnt.
20. új csapdák (`4bccfe0`, prefabok: `Prefabs/Traps`, bemutató: `Scenes/TrapTest`):
    - `MovingTrap` vízszintesen is (sínes fűrész, `harmlessAtRest`), `PendulumTrap` (lezuhanó, átlendülő inga), `SpinningBladeTrap` (gombra felpörgő kétágú penge), `ArrowTrap` + `Arrow` (3 nyíl fejmagasságban; a futóba vagy a falba áll), `CollapsingBridgeTrap` (az elemek sorban leesnek). A fűrész, inga és penge alatt 1 m hely marad: át lehet csúszni.
    - A `Trap` felülírható `DangerBounds`-ot és `Sweeps`-et ad: élesben a söprő csapda teljes útját látják a botok (`BoxSensor`, `HazardSensor`), és az activator a közepére időzít. Új halálnemek: `Slice`, `Pierce` (`Knockback`).
21. `ActivatorBot` testtel (`ea534ff`): futó szerepben a jelenet Activator karakterét irányítja (`IRunnerInput`, `RunnerController.SetInput`), így ugyanolyan gyors, mint a futók (a profil `WalkSpeed`-je a felső határ), és látható. `Learning`: csapdánként tanulja, mennyit késett vagy sietett (meccsenként ürül); `Bluff`: elfut a gombtól, aztán visszajön. Profilok: Rookie / Average / Veteran: walk 5,5/6,5/7, learning 0,2/0,5/0,8, bluff 0/0,25/0,5. Az activator minden körben a rajtra áll; a láva feljebb került, hogy ne érjen a folyosóba.
22. játékérzet (`e7de750`, `Scripts/Feel`): `CameraShake` (Cinemachine Impulse, távolsággal gyengül), `DeathFeedback` (halálnemenként rázás; hit-stop a saját halálnál és látható prés/vágás halálnál), `HitStop` (0,05-ös időskála néhány századig, 0,3 s szünettel), `DustEmitter` + `RunnerDust` (landolás, ugrás, falugrás, csúszás). A prés csapódása is ráz (`MovingTrap.impactShake`).
    - Mérés: a TrapTest-pályán a botok végigjutnak (lépcső, híd, cél); az új csapdák ölnek. Az activator most a hosszú pályán is tartja a tempót, ezért erősebb lett: a TrapTest-en ritkán nyernek a futók, a Map01-en a Rookie ellen igen. A profilok a hangolási pontok.

### Bot-diagnosztika (2026. nov. 18.) – megállapítások

Unity CLI-vel (lásd 8. pont) 4 kört naplóztunk (activatorként csapda nélkül, ill. futóként az `ActivatorBot` ellen):

1. **A cél elérhetetlen a botoknak → egy bot sem nyerhet.** A `FinishLine` fent van (x≈24, y=2–3) egy kehelyben; a játékos falugrással és dupla ugrással mászik fel a lebegő platformról (x≈20, y=-1) a bal L tetejére, onnan át a célhoz. A botok csak a cél x-ét ismerik (`GoalSensor`), és minden szenzor előre/lefelé néz (a `TerrainSensor` fejmagasságtól lefelé), így a felettük lévő párkányokat nem látják: a lebegő platform végén „szakadékot” látnak, és a FallZone-ba esnek (x 24–27). A dupla ugrást és a falugrást a tervező csak vészmegoldásként használja (gödörhöz, ill. ha véletlenül falra kerül), célzottan felfelé soha. Mellékhatás: a `DeathMemory` a cél melletti gödröt jegyzi meg.
   - → Megoldva: dobozszenzor + szimulációs tervező (13. pont).
   - **Irány (a felhasználó ötlete):** „dobozszenzor” – helyi foglaltsági rács a bot körül (szilárd / halálos / üres), x-ben és y-ban is – plusz egy röppálya-szimulációs tervező az `IBotPlanner` mögött (ugrás, dupla ugrás a csúcson, falugrás-láncok kipróbálása; az nyer, ami biztonságosan landol és közelebb visz a cél x/y-jához). Előtte rövid research: hogyan navigálnak a 2D platformer-botok (platformgráf ugrás-élekkel vs. helyi rács + mintavételezett röppályák). Útvonalpontok csak szükség esetén.
2. **Óvatos megállás a veszélyzónán belül:** a `TryBeCautious` a csapda pivotjához (a présnél x=-2,0, a zóna széle) méri a távolságot, nem a zóna közeli széléhez, és túl közel is megáll → egy bot a prés alatt állt meg és meghalt. → Javítva (16. pont, a felhasználó kérésére).
3. **Csapdák elleni halálok:** a naplók szerint a terv szerint működnek (a késleltetett kép miatt a bot még inaktívnak látta az elsütött tüskét; a Cautious a profil szerint várt). Ha egy bot átfut az élesített csapdán és meghal, az a játék része; csak akkor kell javítani, ha a szenzor vagy a profilparaméter nem a programozott módon működik. Az élesített padlócsapda átugrása az 1. pont tervezőjéből jönne.
4. **Az `ActivatorBot`-nak nincs személyisége:** csak sétasebesség, fix 2 m-es elsütési táv és reakcióidő; nem téved, nem süt előre, nem blöfföl, nem tanul → gyakorlatilag legyőzhetetlen. → Megoldva: `ActivatorProfile` (15. pont).

### Map01 és grafika (2026. nov. 26.)

- A `project-setup` ág fő pályája az átépített `Assets/_Project/Scenes/Map01.unity`. Rajttól a célig a sorrend: tüske, prés, nyílvető, csapóajtó, sínes fűrész, forgó penge, ingafűrész, omló híd. Az Activator folyosója mind a nyolc kapcsolót összeköti.
- A Runner és az Activator külön Cinemachine nézetet használ. Az `ActivatorOnly` rétegen lévő karakter, kezelőfolyosó, kapcsolók és lámpák a Runner nézetében rejtve vannak. A `GroundTilemap` az ütközések és a csempék forrása; a `RoleTerrainPresentation` a megjelenítést bontja ketté. A Runner leeséskor az alsó járda előtt kiesik.
- A `Map01`-ben ipari csempék, három parallax réteg, mozgó kéményfüst és külön 2D pályafények vannak. A tüske, a prés és a csapóajtó saját ipari grafikát kapott. A nyilak eltérő kezdősebességgel repülnek, gravitációval esnek és a terepen állnak meg. Halálkor az időlassítás alapból ki van kapcsolva, a kamerarázás megmaradt.
- Unity Play Mode-ban egy futóbot elérte a célt, mind a nyolc csapda elsült, a nézetváltás és a nyilak földet érése is működött.

**Következik:** a csapóajtó alatti narancssárga veszélyblokk és a tesztgrafikás csapdák cseréje, majd a karakterek és a HUD csiszolása. Az ipari pályán maradjon jól olvasható a járható él. A sárga figyelmeztető csíkozást és a mesterséges hatású grafikát kerüljük.

**Munkamód:** alapból gyors mód (nov. 16-tól): egyben megírod a lépést, lefordítod, és csak a Unity-teendőket meg a tesztet írod le röviden. Nagyobb lépésnél a felhasználó kérhet plan módot (pl. a botprofilok, nov. 18.).

## 7. Mac (VS Code) környezet – ellenőrizve 2026. nov. 10.

| # | Ellenőrzés | Állapot |
|---|---|---|
| 1 | `ProjectVersion.txt` ↔ telepített editor | ✅ `6000.6.8f1`, arm64 (a repóban még `6000.6.0f1`, lásd 3. pont) |
| 2 | `com.unity.ide.visualstudio` a manifestben | ✅ `2.0.26` |
| 3 | .NET SDK | ✅ `10.0.403` |
| 4 | VS Code-bővítmények | ⚠️ C# és C# Dev Kit megvan, a **Unity** bővítmény (`visualstudiotoolsforunity.vstuc`) hiányzik |
| 5 | External Script Editor = VS Code | ✅ beállítva (a Regenerate project files-t érdemes egyszer megnyomni) |
| 6 | `.gitignore`: `*.csproj`, `*.sln`, `*.slnx` kizárva, `.vscode/` nem | ✅ |
| 7 | `git status` / távoli ág | ✅ a `project-setup` naprakész; helyben csak a Unity-verziófrissítés változásai vannak |
| 8 | Fordítás | ✅ nincs hiba, csak CS0618 warning a `TrapActivator`-ban |

**8 GB RAM tippek:** egyszerre csak a Unity és a VS Code fusson.

**Domain reload ki van kapcsolva** (Enter Play Mode Options, `ProjectSettings/EditorSettings.asset`): a statikus mezők és események az előző Play-futásból megmaradnak, ezért minden statikus állapotot `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` metódusban nullázz (lásd `PlanningBudget`, `RunnerHealth.AnyDied`).

## 8. Unity CLI – az Editor vezérlése (Mac, 2026. nov. 18.)

A Unity hivatalos ajánlása (az Editoron belüli AI Assistant MCP-szerver elavult): **Unity CLI + Unity Pipeline package**. Ingyenes, nem kell hozzá Unity AI előfizetés, MCP nem kell.

- Telepítés: `brew install --cask unity-cli`, `unity auth login`, a projekt mappájában `unity pipeline install`. A Hubban és az Editorban is be kell jelentkezni, és az Editort újra kell indítani, különben a csomag nem töltődik le („You are not signed in”).
- A `com.unity.pipeline` csak a Macen, helyben van a `Packages/manifest.json`-ban és a `packages-lock.json`-ban, **nincs commitolva** (a felhasználó döntése). Másik gépen nincs, ott ez a funkció nem elérhető.
- Hasznos parancsok: `unity pipeline editors` (`serverReachable`), `unity command editor.playmode start|stop`, `unity command script eval --code '...'` (pl. `GameManager.ChooseRole`, a botok állapota), `unity command script run --file <.cs> --entry Osztály.Metódus` (ideiglenes nyomkövető a projekten kívül), `unity command capture game_view|scene_view --output-path <png>`, `unity command console get`.
- Megfigyelésre, Play módra, valamint (2026. nov. 20-tól) asset-, scene- és prefab-beállításra az Editor API-n át (lásd 2. pont); a fájlokat szövegként továbbra sem szerkesztjük.
