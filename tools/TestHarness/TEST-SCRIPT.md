# In-game test script: framework 0.31.1 (network contract 6)

This script tests the framework in the running game, from a single player through a Fleet PvP
match. The test harness mod in this folder drives it. The harness registers every template the
tests need at start-up. A window (F9) offers one button per action, and every action writes a
`[Harness]` line. Where one client can judge the outcome, the line ends `PASS` or `FAIL` with
what was expected. Rows that need two clients name the line to look for on each.

The setups run in order; each needs more than the one before. A row passes only when its line
appears. Any `[Error]` line that a row does not expect, or any self-test line reading `FAILED`
or `NOT RUN`, fails the setup.

## 0. Preparation

1. Build the framework's dev build (`dotnet build -c Release -p:DevTools=true` in the repository
   root) and the harness (`dotnet build -c Release` in `tools/TestHarness`). Before the first
   session, run `tools\offline-checks.ps1` and confirm `ALL CHECKS PASSED`. Add `-Plugin <path to
   VoidCrewFleet.dll>` when Fleet is installed through the mod launcher.
   On one machine, `python tools/TestHarness/deploy.py` does the build, the install and the
   verbose setting in one step.
2. On every client, put `EctypeFramework.dll` and `EctypeTestHarness.dll` in `BepInEx/plugins`,
   and set `[Debug] VerboseLogging = true` in `BepInEx/config/jack.voidcrew.ectype.cfg`.
   Every client uses the DLLs from one build. A second player needs those two files and
   VoidManager, not the repository; the config file appears after one launch with the
   framework installed.
3. Logs:
   - `BepInEx/LogOutput.log` holds everything and is overwritten at each launch.
   - `BepInEx/TestHarness.log` holds the harness lines alone, with the time and the local
     actor, and is appended across launches.
   - Copy both after every session.
   - Press **S2 Mark** before each row. The harness then writes
     `[Harness] ===== MARK <n> <row id> =====` to both logs, which splits the log by row.
4. The window title shows the framework version, the network contract, this player's actor
   number, whether this player is the master client, the ship count and provider, and this
   player's ship number and team. **S1 Dump state** writes all of that to the log, along with
   the harness's registrations and every value it reads.

Roles in the tables: **H** is the host (master client), **C** a second client, **D** a third
client, and **All** every client.

## 1. Solo, vanilla room, dev build

Framework dev build plus the harness, one player, the hub, then one mission.

| Id | Do | Pass | Covers |
| --- | --- | --- | --- |
| ~~1.1~~ | Launch; read the log | `Ectype Framework <version> (dev tools build)` and `Ectype Framework v0.31.1 loaded (contract v<n>).` | dev build is the one under test |
| ~~1.2~~ | Same | `Ectype: listening on Photon event 181 (<n> message type(s), network contract 6).` | transport, contract 6 |
| ~~1.3~~ | Same | `Ectype: dev self-test: net payload round trip passed (<n> layouts, Protocol18).` The layouts include the tagged and part status messages. | contract 6 layouts |
| ~~1.4~~ | Same | `dev self-test: identifiers passed` | identifier rule (J7) |
| ~~1.5~~ | Same | the mod stats, generic framework stats, session-stat mutators and perk scopes self-tests read `passed` | stats, mutators, Phase 5 |
| ~~1.6~~ | Same | `dev self-test: status coalescing passed`, `... status parts passed` and `... character status requests passed`. The requests self-test feeds `jack.voidcrew.ectype/dev.judge` bad limit functions on purpose: one expected `MinIntervalFor threw` error and three expected warnings (`MaxRangeFor returned NaN`, `MinIntervalFor returned -1`, `MaxMagnitudeFor returned 0`). | statuses (J2, J4) |
| ~~1.7~~ | Same | the session data self-test line ends with `host room values` and reads `passed` | J9 pure logic |
| ~~1.8~~ | Same | `dev self-test: stat contributions passed (... copied stat; after Start; ...)` plus its one expected `refused` error | J8 |
| ~~1.9~~ | Same | `dev self-test: interaction gate passed`, with no `; not run: <probes>` tail | gate classifier |
| ~~1.10~~ | Same | `dev self-test: content registry passed` | content registry |
| ~~1.11~~ | Same, from the harness | `[Harness] loaded <version> (framework 0.31.1, contract 6)` and `[Harness] registrations: <n> ok, <m> expected refusals, 0 unexpected` | harness start-up |
| ~~1.12~~ | Same | the framework's mod stats line lists the harness stats file's stats under the harness's GUID, and one `Ectype: mod stats: <declarer> rejected: <problem>.` for the harness's second stats file, whose owner is `fleet`. The problem names the plugin GUIDs it could have used. | stats-file owner rule (J7) |
| ~~1.13~~ | Press **A1 Bad ids (unreleased APIs)** | one refusal error per API (gate, session data key, host room value, stat contribution, mutator owner), then `[Harness] A1 ... PASS` | J7 refusals |
| ~~1.14~~ | Press **A2 Old-style ids (released APIs)** | one warning per id naming the expected form, every registration still in place, then `[Harness] A2 ... PASS` | J7 warnings |
| ~~1.15~~ | Open the Mutators menu before a run | **Harness Surge** is listed and selectable. Every vanilla row still works. The log has one refusal for the harness's mutator whose explicit GUID copies a vanilla mutator's (`already in the mutator container`). | mutators, refusal before any write |
| ~~1.16~~ | Select Harness Surge and start a mission; press **F1 Stats readout** | `HostileSpawnScale` reads 1.5 | mutator effect on session stats |
| ~~1.17~~ | Press **G4 Grant 200 alloys (host)**, then open the fabricator in the mission | `[Harness] G4 alloys <a> -> <a+200> sent`. **Harness Heatsink** is listed and prints. **Harness Terminal** is listed in the materials tab, prints, and the printed item works. | content registry; J3 component craftable |
| ~~1.18~~ | Press **G3 ModContent dump** | the Heatsink as listed, and the Terminal as `IsComponent` | `ModContent` |
| 1.19 | With Ship Customizer installed, open a CUSTOM storage rack's item list | Harness Heatsink is offered; Harness Terminal is not | J3: components stay out of catalogs |
| ~~1.20~~ | Press **F5 Hull factor 2x** (the harness refreshes at once); read the log | `[Harness] F5 ship <n> MaxHitPoints <before> -> <2x> (current <c>)`. The ship's hull bar reads full at the new maximum after the next spawn. | J8 on a ship, refresh |
| 1.21 | Quit to the hub, press **F5 Hull factor 2x** there, then launch the next mission | Quitting leaves the Photon room, and host room values live on the room, so the log first shows `F5 hull factor now 1x`: expected. The hub keeps its room into the mission. The new ship starts at full, larger hull: `[Harness] F5 ship <n> spawned at <max>/<max>`. The hub's own ship logs `spawned at 1/1`, which is its stock hull. | J8 applied before the game fills hit points |
| ~~1.22~~ | Press **F6 Character max HP 2x**, then die and respawn in the clone tube | the HUD health bar is full at spawn and after revival. The harness reads health 1 s and 3 s after each spawn and revival; a revival can read near zero at 1 s before the game's heal lands, so the 3 s line is the one judged: `[Harness] F6 health max <2x> current <2x>` | J8 character H1 fix |
| ~~1.23~~ | Press **F5 Hull factor 1x** | the maximum returns to base; `Current` reads none | J8 withdrawal |
| ~~1.24~~ | Look at each in turn and press **D11 Classify**: a module's power switch, the central computer's switch, a breaker, a power-line switch, the airlock pressurise lever, the airlock safety override | `[Harness] D11 <object> -> ModulePowerSwitch`, `ShipPowerSwitch`, `Breaker`, `PowerLineSwitch`, `AirlockPressurize`, `AirlockSafety`. Write down any that read `OtherPowerSwitch`. | J1 kinds on stock parts (breakers and power lines are wired in prefabs and never seen in game) |
| ~~1.25~~ | Press **D11 Classify** on a module's switch in a module built moments ago | the first answer may be `OtherPowerSwitch`; within 2 s it reads `ModulePowerSwitch` | J1 provisional answer is not cached |
| 1.26 | Press **E1**, **E2 +50** and **E3 Next choices** in the hub, then start a mission | `[Harness] E1 applied <n>`; `[Harness] E2 ArrivalSpread now <v> (LocalConfig, the host's)` (the host reads its own config); `[Harness] E3 choices count <k> slots [...]`. The values survive the mission start. | session data, host value, host room value on the host |
| ~~1.27~~ | Press **H1 Topology** | `ships 1 provider single`, this player's crew ship and aboard ship | topology, vanilla |
| 1.28 | Read the whole log | no unexpected `[Error]`, no `FAILED`, no `NOT RUN` | clean start |

## 2. Solo, VoidManager removed

Move `VoidManager.dll` from `BepInEx/plugins` to `BepInEx/disabled`. The harness has no
VoidManager dependency and stays installed. `deploy.py` moves VoidManager back for the later
setups, and the dev tools build compiles only with it in `plugins`.

| Id | Do | Pass | Covers |
| --- | --- | --- | --- |
| ~~2.1~~ | Launch; read the log | `Ectype: settings menu unavailable: VoidManager not loaded.` once at `[Info]`, and no `TypeLoadException` naming the framework | soft dependency |
| 2.2 | Repeat rows 1.2 to 1.12 | the same lines, including `discovered 1 role(s)` and the harness stats file. Without VoidManager nothing hides BepInEx's manager object and the game destroys it, so every plugin instance reads as destroyed; discovery must still find the harness. | everything without VoidManager, plugin discovery |
| ~~2.3~~ | Host a room, start and finish a mission | no `[Error]`; the run saves | full run |

## 3. Two clients, one ship, co-op

H and C, dev build and harness on both, VoidManager on both.

### 3a. Joining and identity

| Id | Do | Pass | Covers |
| --- | --- | --- | --- |
| 3.1 | C joins H's room | C enters. Neither log has `runs a framework on network contract`. Both window titles show contract 6. | join, contract property |
| 3.2 | Read both logs | the A1 and A2 lines, and the stats-file refusal, are identical on H and C | identifier rule on every client |
| 3.3 | Read both logs once the mission starts | the status-authority and character-status-authority self-tests read `passed` on both. C's notes say its own removal of the Hostile status was refused. | non-master path |

### 3b. Enemy statuses

| Id | Do | Pass | Covers |
| --- | --- | --- | --- |
| 3.4 | H: **B1 Hostile slow on nearest NPC** | both: `[Harness] B1 applied on <npc>`, then `ended` 5 s later; a marker on both | replication, marker |
| 3.5 | C: **B1** | the same, with no `refused enemy status` line on either | Hostile accepted from a client |
| ~~3.6~~ | H: **B2 Hostile slow on own ship** | `[Harness] B2 ... Stance PASS`; nothing sent | stance refusal |
| 3.7 | H: **B3 Friendly on own ship**, then **B4 Friendly on nearest NPC** | B3 applied on both; B4 `Stance PASS` | Friendly stance |
| 3.8 | H: **B5 Coalesced volley (10 in one frame)** | H: `... 10 application(s) in one 150 ms window, 1 send`; C receives one subtype 3 message; both show 10 stacks | coalescing |
| 3.9 | H: **B1**, then C: **B6 Remove on nearest NPC** | the status ends on both and does not come back within 3 s | remote removal |
| 3.10 | H: **B7 Apply then remove within the window** | the status stays gone on both | removal drops the queued batch |
| 3.11 | H: **B8 Suspend abilities on nearest NPC** (with no NPC that has abilities within 1 km, the host spawns a sniper and B8 runs 1 s later) | H: `[Harness] B8 abilities on <npc>: ...` names at least one. Both clients see the NPC's ability effects lift for 5 s. | `SuspendsAbilities` |
| 3.12 | C: **B9 Door access (MasterOnly)** | C: `[Harness] B9 ... NotMaster PASS`; H logs nothing | MasterOnly locally |
| 3.13 | H: **B9 Door access** with tag 1 | both: `[Harness] B9 applied on <ship> tag 1 created`; `B16 List live statuses` on C shows the same tag and end time | MasterOnly from the master, tag |
| 3.14 | H: **B10 Sabotage nearest power drain** (20 s) | both: `[Harness] B10 validator added on <drain>`. A running drain switches off. Nobody can switch it on (C tries: refused). After 20 s both log `validator removed`, and H logs `switched <drain> back on as its owner -> on True` for a drain that was on before. Drains that power themselves, such as the clone tube and engines, have no switch the crew can use, so this line is the only way they come back on. | part status, validator on every client |
| 3.15 | H: **B11 Sabotage two drains together**, then wait the full 20 s before 3.16 | both clients log `validator removed` for both drains in the same frame. B12 and B13 act on the second drain and restart its clock, so pressing either inside the 20 s splits the frames. | review H1: removal callbacks that list live statuses |
| 3.16 | H: **B12 Remove then re-apply within 100 ms** | the status is live on both afterwards | review M1: remover's timestamp |
| 3.17 | H: **B13 Re-apply inside the removal callback**, then remove | both clients agree the status is live, with the same end time | review M2: removal sent before callbacks |
| 3.18 | H: **B14 Tags 1, 1, 2 in one window** | C's instance callbacks see tags 1, 1, 2 in order | review L3: a batch per tag |
| 3.19 | C: **B17 Forge a MasterOnly part apply** | H: one `refused enemy status ... MasterOnly` warning per sender and status; no validator anywhere | MasterOnly on receipt |

### 3c. Character statuses

The slow template is Friendly, `MaxRange` 5 m with line of sight, `RefuseInTube`, `MinInterval`
2 s, `Burst` 1. The harness looks for a target out to 10 m, so it can send requests the
template refuses.

| Id | Do | Pass | Covers |
| --- | --- | --- | --- |
| 3.20 | H: **C1 Guard on self** | `Guard on` on H only; H takes half damage for 10 s | local status |
| 3.21 | H 3 m from C in clear sight: **C2 Request slow** | C: `applied on request from actor <H> (3 s, magnitude 1, <d> m)`; H: `answered None`; C moves slower for 3 s; H sees the presentation copy | request, answer, presentation |
| 3.22 | Same at 5.5 m | C refuses `OutOfRange`; H: `[Harness] C2 answered OutOfRange` | target judges inside the tolerance |
| 3.23 | Same at 7 m | H: `refused here: OutOfRange`; nothing reaches C | requester-side limit |
| 3.24 | Same at 3 m with a bulkhead between | `NoLineOfSight` | line of sight |
| 3.25 | H: **C3 Request twice within 2 s** | the second is `RateLimited` on H | rate |
| 3.26 | H: **C4 Request 10 times, 2.1 s apart** | all ten land on C | jitter token |
| 3.27 | C dies while slowed | both: the status and the copy end; after respawn C is not slowed | death ends statuses |
| 3.28 | H seated at a console: **C5 Request (refuses seated)** | `SenderSeated`; standing up, the request lands | seated check |
| 3.29 | H: **C6 Punch** at 2.4 m, then at 2.7 m | 2.4 m: C logs `[Harness] C6 OnRequestApplied requester <H> magnitude <m>`. 2.7 m: refused `OutOfRange`. | J2 baseline |
| 3.30 | H: **F7 Reach 1.2x** (contributes `MeleeReach` to every character), then **C6 Punch** at 2.9 m | accepted on C | J2 limits from the requester's replica |
| 3.31 | H: **F7 off**, then **C7 Reach buff as a character status on self**, then **C6** at 2.9 m | H's own check passes, and C refuses `OutOfRange` | documented gap: status buffs never reach the target's replica |
| 3.32 | C: **C8 MasterOnly status** | C: `C8 ... -> Stance PASS`; nothing sent. H dead (let a hostile kill H), then H: **C8**: C accepts, and H logs `answered None PASS`. | review L4: judged by actor before character checks |

### 3d. Interaction gate

Each gate button is a toggle. Turn it off before the next row.

| Id | Do | Pass | Covers |
| --- | --- | --- | --- |
| 3.33 | Both: **D1 Host-only helm** on | both log the gate `registered`. Once the game has loaded: `Ectype: RPC context: 2 of 2 Photon hooks patched after the game loaded.` | registration, hooks |
| 3.34 | C looks at the helm from under 2.3 m | no prompt; a warning; C cannot sit | client-side refusal |
| 3.35 | H takes the helm | H sits; no gate line | host unaffected |
| 3.36 | **D1** off, **D2 Refuse helm for host** on; H looks, C sits | H is refused; C sits | the other direction |
| 3.37 | **D3 Refuse pick-up for non-host** on; C clicks a loose item | warning on C. The item stays with its owner on both clients. 0.5 s later the dev check says the carry lock was cleared, and C can carry an allowed item afterwards. | pick-up refusal, carry lock |
| 3.38 | **D4 Refuse socket release for non-host** on; C takes the helm | no `SocketRelease` refusal for the seat's hand-off; payloads stay put | seat hand-off not judged |
| 3.39 | **D5 Refuse ShipPowerSwitch** on; C uses the central computer's switch, then a module's switch | central computer: no prompt. Module switch: works. H, verbose: a forged-request line names `ShipPowerSwitch` if C's request reaches it. | J1 split |
| 3.40 | **D6 Refuse ModulePowerSwitch** on; C uses a module's switch | refused | J1 split |
| 3.41 | **D7 Refuse any power switch** on; C uses each power switch from 1.24 | all refused, including any that read `OtherPowerSwitch` | `IsPowerSwitch` |
| 3.42 | **D8 Refuse AirlockSafety** on; C uses the safety override, then the pressurise lever | override refused, lever works. **D9** reverses it. | airlock split |
| 3.43 | **D10 Refuse Minigame** on; C looks at a hull breach repair | no prompt | minigame classification |
| 3.44 | **D12 RpcContext probe** on, on H; C toggles a module's power | H: `[Harness] D12 PowerDrain request: source Rpc, sender actor <C>, view <id>, absent False` | `RpcContext` (J1) |

### 3e. Session data, host values and host room values

| Id | Do | Pass | Covers |
| --- | --- | --- | --- |
| 3.45 | In the hub, H: **E2 +50** | within 1 s C: `[Harness] E2 ArrivalSpread now <v> (Room, the host's)` | hub host value |
| 3.46 | H: **E3 Next choices** | C: `[Harness] E3 changed count <k> slots [...]` with the host's values | host room value |
| 3.47 | H: **E4 Two values, one frame** (one set in `Update`, one in `OnGUI`) | H, verbose: one `wrote 2 value(s) in one room update` line. C: the handler for each value (a, then b) logs `both in PASS`; neither logs `one in`. | review M1: flush at the end of the frame |
| 3.48 | C: **E5 Forge once** | C, verbose: `ignored a write`; H: `the host puts its own back`; `Value` stays the host's on both | writer rule |
| 3.49 | C: **E6 Forge flood** on for 5 s | H puts each key back about twice a second, not once a frame; nothing changes on either readout | review L3: put-back throttle |
| 3.50 | H launches a mission | both: `Ectype: session data: ... mission session <id>` with the same id; E1, E2 and E3 values equal on both | mission start |
| 3.51 | H changes `ArrivalSpread` (E2) mid-mission | the session value does not change until the next session; the host room value E3 does change at once | frozen session data; host room values stay live |
| 3.52 | C leaves and rejoins mid-mission | C reads the same E1, E2 and E3 values on joining | joining |
| 3.53 | H leaves the room (C becomes master) | C: `hosts the room now`. E3 keeps the value H last set. C can press **E3 Next choices**. | host migration (J9) |
| 3.54 | With D in the room: H sets E3, D joins, H and C leave | D becomes master and still shows the value H set | a promoted joiner carries the room's values on |
| 3.55 | C: **E7 Make me master** while H is still in the room | every client: `the master client moved from actor <H>` warning | review M2 warning |

### 3f. Stats

| Id | Do | Pass | Covers |
| --- | --- | --- | --- |
| 3.56 | Both: **F1 Stats readout** in a mission | identical lines on H and C | declared stats on every client |
| 3.57 | H: **F2 Session contribution on**, then launch the next mission | H: `opened for session <id> as host (...SupplyDropInterval=<v>...)`; C: `with the host's values`, with the same text | host contribution |
| 3.58 | H: **F3 Contribute now** | H: once `changed after the session started`; C's readout does not move | no live path |
| 3.59 | C: **F4 Contribute on a client** | C: once `a contribution on a client was refused` | host-only |
| 3.60 | H: **F5 Hull factor 4x**, then launch a mission | both clients show the same maximum and current hull at spawn | J8 on every client |

### 3g. Content

| Id | Do | Pass | Covers |
| --- | --- | --- | --- |
| 3.61 | Both read the log | the Heatsink and the Terminal registration lines are identical on both | same registration |
| 3.62 | H: **G4 Grant 200 alloys**, then prints the Heatsink; C carries it to a rack, inserts it and removes it; H recycles it | works on both; recycling gives 10 alloys | network-spawned item |
| 3.63 | C prints the Terminal | it prints for the right alloy cost, with C pressing print | J3 component printed by a client |
| 3.64 | C walks away from the fabricator and back | the Terminal entry stays selectable | J3: the entry is not greyed |
| 3.65 | Keep both aboard and end the mission | the tally screen opens; no exception | end-of-run tally |

## 4. Two clients, mixed VoidManager and no VoidManager

The framework and the harness only (the harness declares no `VoidPlugin`).

| Id | Do | Pass | Covers |
| --- | --- | --- | --- |
| 4.1 | Host with VoidManager, joiner without | the joiner stays; no `Kicked player` chat line | no kick |
| 4.2 | Host without VoidManager, joiner with | the joiner enters, and logs once that the host runs no VoidManager | VoidManager-side skip |
| 4.3 | In each room, repeat 3.4, 3.21, 3.45 and 3.46 | the same lines | features in a mixed room |

## 5. Void Crew Fleet, two or three ships, co-op

Deferred: run setups 1 to 4 and 7 first.

Fleet enabled on every client. Players split across the ships. Every client picks the
**Harness Tester** role, which is embedded in the harness. Its perks are a `characterAboard`
hull bonus, a `characterFleet` hull bonus with `split`, a `seatFleet` bonus, and perks gated
`when` on `onOwnShip`, `onAllyShip` and `onEnemyShip`.

| Id | Do | Pass | Covers |
| --- | --- | --- | --- |
| 5.1 | Launch | once per launch: `Ectype: topology: Void Crew Fleet <version> bound, API v1.` with no `; missing` tail | Fleet binding |
| 5.2 | Start a mission; **H1 Topology** on every client | the same ship numbers, crew ships and teams for every player on every client | topology |
| 5.3 | **F5 Hull factor 2x** before the mission | every ship, the extra Fleet ships included, starts at full doubled hull on every client | J8 on Fleet's extra ships |
| 5.4 | A Harness Tester holder hovers at the edge of an ally ship's inertia bubble | every client's verbose `characterAboard - actor <n> → ...` line flips together, and the `conditions - actor <n> now ... (aboard ship <k>)` lines match | Phase 5 H1: the holder's own client decides |
| 5.5 | The holder boards an ally ship | `characterAboard` lands on that ship on every client and `onAllyShip` holds. On an enemy ship (PvP), no ship. | `characterAboard` across ships |
| 5.6 | Join the room several times while a crewmate holds a `when: onOwnShip` perk | the joiner logs `conditions - actor <n> now ...` and the perk is on | Phase 5 H2 |
| 5.7 | The holder's own ship dies while they stand on it | `onOwnShip` stays and `ownShipAlive` clears. On a dying ally ship, none of the four position conditions holds. | Phase 5 M1 |
| 5.8 | Jump with all ships | per client, one `ship arrived from the void` line per ship and one `fleet arrived from the void (<k> ship(s), ...)` | arrivals |
| 5.9 | Destroy one ship | every client: `ship <k> started dying` once, then the ship count drops | ship loss |
| 5.10 | **D1 Host-only helm** in a multi-ship room | refusals as in 3.34 to 3.36, on every ship | gate with several ships |
| 5.11 | Disable Fleet's `[General] Enabled` and restart | `Ectype: topology: 1 ship(s), provider=single.` | Fleet installed but off |

## 6. Void Crew Fleet PvP

Deferred with setup 5.

Two teams, BLUE and RED, one or two ships each, plus a spectator client for 6.9.

| Id | Do | Pass | Covers |
| --- | --- | --- | --- |
| 6.1 | BLUE: **B1** on a RED ship (the harness picks the nearest enemy player ship when no NPC is near) | applied everywhere | Hostile across teams |
| 6.2 | BLUE: **B2** on its own ship | `Stance PASS` locally; nothing sent | Hostile own side |
| 6.3 | BLUE: **B3** on its own ship, **B4** on a RED ship | own ship applied; RED ship refused `Stance` | Friendly |
| 6.4 | H: **B9 Door access** on a RED ship with BLUE's team typed in the B9 tag field; a second B9 from H with RED's team typed (a separate key per team) | both windows live on every client with their own tags; **B16** lists both | the hack window, one key per team |
| 6.5 | H: **B10 Sabotage** a RED panel; a RED player tries it | refused for everyone, released after 20 s | sabotage across teams |
| 6.6 | **B15 TargetForce status** on a RED ship | RED players see the marker; BLUE players log `hidden by visibility TargetForce` | visibility |
| 6.7 | BLUE requests **C6 Punch** on a RED player | RED: `C6 OnRequestApplied`; BLUE: `answered None` | Hostile character status across teams |
| 6.8 | BLUE requests **C6** on a BLUE teammate | refused: `stance Hostile and the requester is on the target's side` | Hostile within a team |
| 6.9 | Spectator: **B1** | local `UnknownSide` | spectator sender |
| 6.10 | Harness Tester holders on a RED ship that starts dying while BLUE's lives | RED holders: `→ no ship (...)` on every client; BLUE holders stay on BLUE | last ship standing |
| 6.11 | A BLUE boarder stands in RED's ship | the boarder's `characterShip` stays on BLUE on every client | boarder never resolves to the enemy |
| 6.12 | A refused Fleet boarding while **D3** is on | Fleet's warning alone; no framework gate line for that refusal | gate alongside Fleet |

## 7. Contract mismatch

Builds: this one (0.31.1, contract 6) and 0.30.0 (contract 5).

| Id | Do | Pass | Covers |
| --- | --- | --- | --- |
| 7.1 | A 0.30.0 joiner joins a 0.31.1 host | the game's asset screen refuses the join and names `Ectype Framework 0.31.1 (network contract 6)` | refused at join |
| 7.2 | The reverse | refused, and the screen names the host's 0.30.0 | the other direction |
| 7.3 | A joiner without the framework joins a framework host | refused; the screen lists the contract marker | marker in the required set |

## Not exercised here

- Whether `WaitForEndOfFrame` keeps firing while the game is minimised (J9 falls back to `Update`).
- A modified client that makes itself master and then writes. 3.55 shows the warning; MasterOnly
  and host room values protect against non-masters only.
- Part indices on a PhotonView that gains runtime-installed children between clients.
- Late-join replay of running statuses: not built, by design.

## Harness button catalogue

Each button writes `[Harness] <id> <what it did> -> <result>` to both logs. When the outcome can
be judged on this client, the line adds `PASS` or `FAIL (expected <x>)`. Targets are found at
press time: "nearest NPC" is the nearest hostile NPC ship or turret within 1 km, "nearest player
ship" is the nearest player ship other than this player's own (falling back to its own in
co-op), "nearest crewmate" is the nearest other player character within 10 m, and "what I look
at" is a raycast from the camera to the first interactable within 3 m. "This player's team" is
the faction under a team match and 1 otherwise.

When a button that needs an NPC finds none, the host spawns one 200 m ahead of the camera through
the game's own debug spawner, logs `no target; spawned <npc>, running in 1 s`, and runs the button
1 s later on whatever is nearest then. B1, B4, B5, B6, B7, B8 and B14 all spawn a Hollow sniper,
which carries a suspendable lock-on cycle. Swarm drones are never spawned: a drone reads its parent
swarm when it is instantiated and throws without one. A client cannot spawn and logs
`only the host can spawn one`. Spawned NPCs are hostile and attack the ship; **S3** removes them.
Any other button with no target logs `no target` and does nothing: crewmates and power drains
cannot be spawned.

Tab S is a side panel, visible beside every tab.

| Id | Button | What it does |
| --- | --- | --- |
| S1 | Dump state | the window title's facts, every harness registration and its state, every readout below |
| S2 | Mark | writes a numbered mark line, with the row id typed in tab S's field, if any |
| S3 | Clear harness instantiated objects | host only: kills every NPC the harness spawned that is still alive, the way the game's `destroy_enemy` console command does. The panel shows how many are alive. |
| A1 | Bad ids (unreleased APIs) | registers, with non-conforming ids, an interaction gate, a session data key, a host room value, a stat contribution and a mutator owner; PASS when all five are refused |
| A2 | Old-style ids (released APIs) | registers an enemy status, a timed stat contribution, a HUD button and a loot drop with pre-J7 ids; PASS when each is registered (with its warning) |
| B1 | Hostile slow on nearest NPC | applies the Hostile slow (5 s, marker); falls back to the nearest enemy player ship |
| B2 | Hostile slow on own ship | expects `Stance` |
| B3 / B4 | Friendly status on own ship / on nearest NPC | B4 expects `Stance` |
| B5 | Coalesced volley | ten `TryApply` calls in one frame of a `CoalesceMs = 150`, `MaxStacks = 10` template |
| B6 | Remove on nearest NPC | `TryRemove` of every harness status on it |
| B7 | Apply then remove within the window | coalesced apply, removal 50 ms later |
| B8 | Suspend abilities on nearest NPC | a `SuspendsAbilities` status for 5 s on the nearest hostile NPC within 1 km that has an ability, after a line listing those abilities |
| B9 | Door access (MasterOnly) | MasterOnly status on the nearest player ship for 30 s, tag = the team typed in tab B's B9 field, else this player's team (1 in co-op). One key per team: eight keys, chosen by the tag modulo 8. Expects `NotMaster` on a client. |
| B10 | Sabotage nearest power drain | MasterOnly part status on the nearest `PowerDrain` for 20 s. Its instance callbacks add and remove a `ChangeValidators` refusal on `IsOn` on every client, and switch the drain off on its owner when the status is created. When it is removed, the owner switches a drain that was on before back on. |
| B11 | Sabotage two drains together | B10 on the two nearest drains in one frame. The removal callback calls `GetActive` and logs `B11 GetActive inside the removal callback: <n> sabotage status(es) live`. |
| B12 | Remove then re-apply | on the B10 status: remove, then re-apply 80 ms later |
| B13 | Re-apply inside the removal callback | arms a one-shot re-apply in `OnInstanceRemoved`, then removes |
| B14 | Tags 1, 1, 2 in one window | coalesced tagged applications |
| B15 | TargetForce status | a status with `Visibility = TargetForce` on the nearest player ship |
| B16 | List live statuses | `GetActive` over every harness key: target or part, tag, stacks, remaining seconds |
| B17 | Forge a MasterOnly part apply | sends a part-apply message for the B10 key from this client in the framework's wire layout, bypassing the local check. It sends to the other clients only, so pressed on the master or alone it tests nothing. |
| C1 | Guard on self | 10 s, halves incoming damage |
| C2 | Request slow | the Friendly slow on the nearest crewmate; logs the handle's result |
| C3 | Request twice within 2 s | C2 twice, 0.5 s apart |
| C4 | Request 10 times | C2 every 2.1 s, ten times |
| C5 | Request (refuses seated) | a twin template with `RefuseSeated = true` |
| C6 | Punch | Hostile request status. `MaxRange` 2.6 m, `MinInterval` 0.45 s, `Burst` 2. `MaxRangeFor` and `MinIntervalFor` scale by the requester's `MeleeReach` and `MeleeCooldown`. `OnRequestApplied` logs the requester and magnitude. |
| C7 | Reach buff as a character status | a status on self adding `MeleeReach` x1.2 |
| C8 | MasterOnly status | a MasterOnly character status requested on every other player's character, or on this player's own when alone. On a client that is not the master: expects `Stance`, nothing sent. On the master: expects the answer `None`, dead or alive. |
| D1-D10 | Gate toggles | host-only helm; refuse helm for the host; refuse `CarryablePickup` for non-hosts; refuse `SocketRelease` for non-hosts; refuse `ShipPowerSwitch`; refuse `ModulePowerSwitch`; refuse any power switch (`IsPowerSwitch`); refuse `AirlockSafety`; refuse `AirlockPressurize`; refuse `Minigame` |
| D11 | Classify | `InteractionGate.Classify` on what I look at: object name, kind |
| D12 | RpcContext probe | `RpcContext.Enable()` and a postfix on the power drain's request RPC that logs `Source`, `SenderActor`, `ViewId`, `FromAbsentPlayer` |
| E1 | Session data counter | key whose host value is a counter raised at each session; logs `apply` |
| E2 | ArrivalSpread +50 / -50 | host edits the harness's own config entry, carried by `SessionData.HostValue` |
| E3 | Next choices | host sets a `HostRoomValue` of a small class (count, list of ints); every client logs `Changed` |
| E4 | Two values, one frame | on the frame after the press, the host sets one value in `Update` and the other in `OnGUI` of that same frame. A client's handler logs both values with `PASS` when both are in. The host's handler runs inside its own `Set` and logs without a verdict. Leaving the room resets both values, and each handler logs `reset on leaving the room` without a verdict. |
| E5 | Forge once | this client writes the E3 room property directly |
| E6 | Forge flood | E5 every frame while on |
| E7 | Make me master | `SetMasterClient` to this player |
| F1 | Stats readout | the harness's declared stats on this character, this ship and the session, the generic factors, `HostileSpawnScale` |
| F2 | Session contribution | toggles a host contribution to `SupplyDropInterval` in `SessionStats.Opening` |
| F3 | Contribute now | `SessionStats.Contribute` mid-session (host) |
| F4 | Contribute on a client | the same call on a client |
| F5 | Hull factor 1x / 2x / 4x | host sets a `HostRoomValue<float>`. A lasting contribution on every player ship's `MaxHitPoints` reads it and is refreshed when it changes. Logs every ship's maximum and current hull, and each ship's hull at spawn. |
| F6 | Character max HP 1x / 2x | the same, on every character's `MaxHitPoints`; logs this player's health attribute maximum and current value |
| F7 | Reach 1.2x | the same, on every character's `MeleeReach` |
| F8 | (start-up) Mutators | registers Harness Surge (`HostileSpawnScale` x1.5) at start-up, and, as soon as the game's mutator table has loaded, a second mutator whose explicit GUID copies the first vanilla mutator's (expected refused). The vanilla GUID is read from the game's table, which does not exist at `Awake`. |
| G1 | (start-up) Harness Heatsink | a published carryable cloned from the stock heatsink, listed, added to the fabricator by the same postfix as G2. Publishing does not put an item in any fabricator shop, so a listed item needs the entry too. |
| G2 | (start-up) Harness Terminal | a published carryable cloned from the stock heatsink with `IsComponent = true`, `ItemCategory = Resources_Support` and resource crafting, added to the fabricator through a `FabricatorData` constructor postfix |
| G3 | ModContent dump | every `ModContent` entry |
| G4 | Grant 200 alloys (host) | adds 200 alloys through the game's supplies manager, whose owner (the master client) sends the new total to every client; on any other client it logs that the host must press it |
| H1 | Topology | for every player: crew ship number, aboard ship, team, team match, living ships, provider |
| H2 | (start-up) Harness Tester role | the embedded data-only role described in setup 5 |
