# Ectype test harness

An in-game test tool for the Ectype Framework. It registers, at start-up, every status template,
value, contribution, mutator, item, stats file and role that [TEST-SCRIPT.md](TEST-SCRIPT.md)
tests, and opens a window with one button per action of the script's catalogue. Every action
writes a `[Harness]` line, and a line whose outcome this client can judge ends `PASS` or
`FAIL (expected <x>)`.

**It is a test tool. Never ship it to players and never publish it.** It registers a mutator,
two items and a role that every client in a room must have, so a player without it is refused
at the join screen of any room it hosts, and its buttons forge network messages and room
properties on purpose.

## Build

The harness references the framework built from this repository, so build that first:

```
dotnet build -c Release -p:DevTools=true          # repository root: bin\Release\EctypeFramework.dll
cd tools\TestHarness
dotnet build -c Release                           # bin\Release\EctypeTestHarness.dll
```

The game folder is found as the framework's build finds it: `-p:VoidCrewDir=<path>`, then the
repository's `Local.props`, then the `VOID_CREW_DIR` environment variable, then Steam's default
library. `-p:FrameworkDll=<path>` builds against another `EctypeFramework.dll`. The harness has
its own `Directory.Build.props`, and the framework's project compiles `src\*.cs` only, so neither
build picks up the other's files.

The harness has no VoidManager reference and declares no `VoidPlugin`, so it runs in the rooms
without VoidManager that the script tests.

## Install

On every client of a test session, put `EctypeFramework.dll` (the dev tools build) and
`EctypeTestHarness.dll` in `BepInEx/plugins`, and set `[Debug] VerboseLogging = true` in
`BepInEx/config/jack.voidcrew.ectype.cfg`.

## The window

**F9** opens and closes it (`[General] ToggleKey` in
`BepInEx/config/jack.voidcrew.ectype.testharness.cfg`). While it is open the cursor shows and the
character takes no input, as with the game's own debug menu: the window asks the game's cursor
service to show the cursor and puts the local character in Opsive's `Inactive` state, and closing
it withdraws both.

One tab per catalogue letter: S (state and marks), A (identifiers), B (enemy statuses), C
(character statuses), D (interaction gate), E (session data and host room values), F (stats), G
(content), H (topology). The title line shows the framework version, the network contract, this
player's actor number, whether it is the master client, the ship count and topology provider,
and this player's ship number and team. Toggle buttons show `[ON]` or `[off]`. Tab S has the
row id field that **S2 Mark** writes into its mark line; tab B has the tag field **B9** uses.

## Logs

- `BepInEx/LogOutput.log`: everything, the harness's lines included, overwritten at each launch.
- `BepInEx/TestHarness.log`: the harness's lines alone, each with the local time and this
  player's actor number, appended across launches.

Copy both after every session. At start-up the harness writes
`[Harness] loaded <version> (framework <version>, contract <n>)`, then, once every start-up
registration has settled, `[Harness] registrations: <n> ok, <m> expected refusals, 0 unexpected`.
An unexpected count names each registration that went wrong. The expected refusals are the stats
file whose owner is `fleet` and the mutator that copies a vanilla mutator's GUID.

A button handler, a callback or a patch that throws logs `[Harness] <id> threw: <exception>` and
the game carries on.

## What it registers

Every identifier is `jack.voidcrew.ectype.testharness/<name>`, except the deliberately bad and
old-style ids that tab A registers when pressed.

- Enemy status templates for B1 to B17, with eight door-access keys (one per team, the tag
  modulo 8).
- Character status templates for C1 to C8.
- Lasting stat contributions on every player ship's `MaxHitPoints` (F5) and every character's
  `MaxHitPoints` (F6) and `MeleeReach` (F7), each reading a host room value and refreshed when it
  changes.
- A session data key whose host value counts sessions (E1), a host value read from this plugin's
  `[General] ArrivalSpread` (E2), and host room values for E3, E4 and F5 to F7.
- Two mutators (F8): Harness Surge, and one with a vanilla mutator's GUID that the framework must
  refuse.
- Two carryables cloned from the stock heatsink (G1, G2), added to every fabricator shop by a
  postfix on the fabricator's shop constructor.
- Two embedded stats files, `harness.ectype-stats.json` (owner: the harness GUID) and
  `harness-fleet-owner.ectype-stats.json` (owner `fleet`, which the framework must refuse).
- The data-only **Harness Tester** role (H2), embedded as `harness-tester.ectype-role.json`. Its
  `roleId` is `jack.voidcrew.ectype.testharness.tester`, not the plugin GUID, because a stats
  file may not use an installed role's id as its owner.
