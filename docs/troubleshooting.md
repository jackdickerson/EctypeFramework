# Troubleshooting

Every entry is keyed by text the framework writes to `BepInEx/LogOutput.log` (the log is
overwritten on each launch, so copy it before relaunching) or shows on the F5 settings page
under Ectype Framework. `<...>` marks a value that varies. Each entry gives what the line
means, what causes it and what to do.

Lines tagged `[Warning]` and `[Error]` always appear. Lines that report a per-character or
per-open event appear only with `[Debug] VerboseLogging = true` in
`BepInEx/config/jack.voidcrew.ectype.cfg`. Turn it on before reproducing a problem.

## The F5 status page

| Line | Value | Meaning |
| --- | --- | --- |
| `Pipeline:` | `waiting for plugins to load` | BepInEx is still loading plugins. Registration waits so that roles, stats files and content from every plugin are seen; the driver's first frame ends the wait. |
| | `waiting for asset containers` | The game's perk, tree, stat, tag and unlock tables are not loaded yet. Registration retries every 2 seconds. Stays here only if the game never reaches the point that loads them. |
| | `inert: patching did not complete` | Harmony patching failed. See the `FATAL` entry under Load. |
| | `no role manifests found` | No installed mod carries a manifest. See "No role appears". |
| | `<n>/<m> roles registered` | `n` of `m` discovered roles finished registering. `(<k> failed)` is appended when `k` gave up. |
| `Stats:` | `<n> vanilla aliases, framework-owned <status>, <k> mod-declared[, <e> error(s)]` | The stat names a manifest can use. `not registered` means the stat table has not loaded; `<n> registered` is the normal state. `<k> mod-declared` counts stats from mods' stats files (`not discovered` before the stat table loads); each error has its own `mod stats` line in the log. |
| `Session stats:` | `no session`, `session <id>, host`, `session <id>, client`, or `inert: session data unavailable`, then `; <r> mutator(s) registered, <p> pending, <f> refused` | The run-wide stat collection. `inert` means the session data hooks are missing, and every session stat reads its declared default. The second part counts session-stat mutators; `pending` waits for the asset tables and the stats files, and each refusal has its own `mutators` line in the log. |
| `Network :` | `event 181, contract <n>, marker <guid>` | The framework's Photon event code, the network contract this build speaks, and the contract marker asset once registered (`marker not registered yet` before the asset tables load). |
| `Suppress:` | `not resolved yet`, `nothing to suppress`, `no trees suppressed`, `<n> tree(s) suppressed: <names>`, or `<k> suppressed role(s)` | Which stock gene trees role mods have removed through `suppress`, and how many framework roles other role mods have removed through `suppressRoles`; both parts appear joined by `+` when both apply. `(<n> ignored)` counts manifest entries that named nothing usable; each has its own warning. |
| `Content :` | `<n> published (<r> registered, <p> pending, <f> failed)` | Items mods published through `RuntimeContent.Publish`, by state. `pending` waits for the asset containers; each `failed` has its own `content` line in the log. |
| One line per role | `registered (stage limit 9); tree def published as EPerkTree <n>` | The role is registered and its tree is published. |
| | `waiting for asset containers` | Same as the pipeline line, for this role. |
| | `attempt <n> failed at [<stage>]: <message>` | Registration threw. See "Registration attempt failed". |

The role line also shows the tree number and the assembly that supplied the manifest.

## Load

### `Ectype Framework v<version> loaded (contract v<n>).`

The framework started and applied every patch. `n` is the manifest contract version this build
accepts. No role is registered yet; look for `Ectype: discovered` next.

### `Ectype: settings menu unavailable: VoidManager not loaded.`

VoidManager is not installed, or BepInEx did not load it. The framework runs in full; only the
F5 page is missing, since F5 is VoidManager's menu. Install VoidManager to get the page back.

With VoidManager installed, these lines say a hook into it missed after a VoidManager update:
`VoidManager.MPModChecks.MPModCheckManager.ModChecksClientside not found` and
`VoidManager join-check guard failed` (joining a host without VoidManager fails inside
VoidManager's own check), `VoidManager.PluginHandler.DiscoverPlugins not found` and
`adding the F5 page to VoidManager failed` (the F5 page is missing). The game's asset check
still compares the network contract in every case.

VoidManager lists the framework among its non-VoidManager mods, as `Unmanaged`: the framework
declares no VoidManager type, so VoidManager never refuses a join on its account.

### `Ectype: the host runs no VoidManager (modded room with no mod list); VoidManager's join check is skipped and the game's asset check decides.`

Logged once, on a client with VoidManager joining a host without it. VoidManager's own check
needs the host's mod list and would fail without one; the framework passes it for such a room.

### `Ectype: disabled via config ([General] Enabled = false).`

The framework did nothing: no patches, no registration, no driver. Set `[General] Enabled` to
`true` in `jack.voidcrew.ectype.cfg` and restart. Mods that depend on the framework still load
and still declare their multiplayer type, but nothing they registered with the framework runs.
A disabled framework registers no contract marker, so the game refuses a join between this
player and anyone running the framework enabled, in either direction.

### `Ectype: FATAL - patching failed, framework is inert this session and no roles register: <exception>`

A Harmony patch could not be applied. Harmony does not undo patches applied before the failure,
so the framework treats a partial set as unusable: it starts no driver and every registration
entry point refuses to run. The F5 pipeline line reads `inert: patching did not complete`.

The usual cause is a game update that renamed or reshaped a patched method. The exception names
it. Install a framework build made for the installed game version. If one does not exist, report
the exception text.

### `Ectype: enemy ability gates failed: <exception>` and `Ectype: loot table patch failed: <exception>`

The enemy-ability suspension patches or the loot-table patch could not be resolved. Each system
is patched on its own, so a renamed game member disables only that system. Role registration
and the other utilities are unaffected. Cause and fix are the same as for `FATAL`.

### A dependent calls the framework and gets a `NullReferenceException`

The framework assigns its logger in its own `Awake`. A dependent that calls a framework API
(`RoleRegistry.RegisterAbilityFactory`, for one) before that `Awake` has run fails inside the
call. Declare `[BepInDependency("jack.voidcrew.ectype")]` on the dependent's plugin class.
BepInEx then runs the framework's `Awake` first. Without the attribute, load order is not
defined.

## Manifest validation

A manifest is an embedded resource whose name ends in `ectype-role.json`. The framework scans
every loaded plugin assembly once, at the first registration pass, and logs
`Ectype: discovered <n> role(s): <summary>.` when the scan ends.

### `Ectype: manifest '<resource>' in <assembly> rejected: <problem>`

The manifest parsed as JSON and failed a check. The role is skipped and nothing else is
affected. `<problem>` is one of:

| Problem | Cause and fix |
| --- | --- |
| `empty document` | The resource is empty or `null`. |
| `needs Ectype Framework <x> or newer (this is <y>)` | `minFrameworkVersion` is newer than the installed framework. Update the framework, or lower the field if the role uses nothing newer. |
| `minFrameworkVersion '<x>' is not a version (expected "major.minor.patch")` | Write the field as three dot-separated numbers. |
| `contractVersion <n> (this framework speaks 2)` | The manifest declares a contract this framework does not read. Set `contractVersion` to the value the framework prints in its load line. |
| `no roleId`, `no roleName` | A required field is missing or empty. |
| `no hero perk` | `hero` is missing. Every role needs a row-0 hero perk. |
| `null perk entry` | The `perks` array holds a `null`. |
| `a perk has no key` | Every perk needs a `key`. |
| `duplicate perk key '<k>'` | Keys are compared without regard to case and must be unique within a role. The hero's key counts (it defaults to `hero`). |
| `perk '<k>' has no name` | Every perk needs a `name`. |
| `perk '<k>' has row <n> (row 0 is the hero banner)` | Perk rows start at 1. |
| `perk '<k>' on row <n> is a wide cell and must declare wide: true` | The perk sits on a full-width cell (row 2, 5 or 7) without `"wide": true`. Add the flag. |
| `perk '<k>' on row <n> has wide: true, but only rows 2, 5 and 7 are wide cells` | `"wide": true` on a normal cell. Remove the flag, or move the perk to a wide row. |
| `perk '<k>' unlocks entry '<x>' is not a GUID (32 hex chars, dashes allowed)`, `hero unlocks entry ...`, `suppress entry ...` | A GUID list entry is not 32 hexadecimal characters. Dashes are accepted. |
| `hero perk has unrecognised target '<x>' (this framework knows character, seat, seatShip, characterShip, characterAboard, characterFleet, seatFleet)` | The hero's `target` is misspelled or newer than this framework. A bad target on any other perk skips only that perk. |
| `hero perk has unrecognised distribution '<x>' (this framework knows each, split)` | `distribution` is misspelled. |
| `hero perk has distribution split on target '<t>', which lands on one collection (split needs characterFleet or seatFleet)` | Only a target that can name several ships can divide an amount among them. Remove `distribution` or change the target. |
| `hero perk has distribution split with a scalar effect on '<stat>' at level <n> (split divides flat and percent effects only)` | A product over ships is not a sum, so a `scalar` amount cannot be divided. Use `percent`, or `each`. |
| `hero perk has distribution split with an int effect on '<stat>' at level <n> (an integer amount cannot be divided)` | Use a float effect, or `each`. |
| `hero perk has distribution split with an effect of unknown type '<x>' on '<stat>' at level <n>` | The effect's `type` names no modifier type, so the split cannot be checked. Fix the `type`. |
| `hero perk has unrecognised condition '<x>' (this framework knows onOwnShip, onAllyShip, onEnemyShip, inOpenSpace, teamMatch, ownShipAlive, spectating; prefix one with ! to require it false)` | A `when` entry is misspelled or newer than this framework. |
| `hero perk has condition '<x>', which reads other ships' state; this framework evaluates only conditions the holder's own client decides (onOwnShip, onAllyShip, onEnemyShip, inOpenSpace, teamMatch, ownShipAlive, spectating)` | A condition on another ship's hull, distance, loss or count needs a decision broadcast by whoever observes that ship, which the framework does not make. Apply a timed status when the event happens instead. |
| `hero perk has a condition written as an object (<json>); a condition is a name (onOwnShip, onAllyShip, onEnemyShip, inOpenSpace, teamMatch, ownShipAlive, spectating)` | `when` takes names, not objects with values. |
| `hero perk has a condition that is not a name (<json>)` | A `when` entry is a number, a boolean or a list. |
| `hero perk has condition '<x>' both required and forbidden` | `when` lists both `<x>` and `!<x>`, which never holds. |
| `hero perk has conditions on target '<t>' (conditions need a target the framework applies: character, characterShip, characterAboard, characterFleet, seatFleet)` | `seat` and `seatShip` are applied by the game itself on sit and stand, so the framework cannot switch them. |
| `abilityWhen has <problem>` | The role's `abilityWhen` has one of the condition problems above. |
| `a custom stat has no name` | Every `customStats` entry needs a `name`. |

### `Ectype: manifest '<resource>' in <assembly> failed to parse: <message>`

The resource is not valid JSON for the manifest model. The message comes from the JSON reader
and usually names the line or the field whose value has the wrong type (a string where a number
belongs, for instance). Fix the file. Check for a byte-order mark or a trailing comma.

### `Ectype: role '<name>' perk '<key>' skipped: <problem>.`

A non-hero perk failed one of the target, distribution or condition checks. Only that perk is
dropped. `<problem>` is one of the hero problems above without the leading `hero perk has`, for
example `unrecognised target '<x>' (this framework knows character, seat, seatShip, characterShip, characterAboard, characterFleet, seatFleet)`. Names are compared without
regard to case.

### No role appears and the log says `Ectype: discovered 0 role(s).`

The framework found no manifest. The discovery rule is that an embedded resource name ends with
`ectype-role.json`, compared without regard to case. Check that the file is marked as an
embedded resource in the project and that its resource name (the assembly's root namespace and
folder path, joined with dots, unless the project sets a logical name) ends with that suffix.
A manifest named `ectype-class.json` was written for contract 1 and is not discovered: rename
the resource, its fields and its `contractVersion` as [manifest.md](manifest.md) gives them.
Check also that the plugin loaded: a plugin that failed to load never has its assembly scanned.
The framework scans assemblies of loaded BepInEx plugins only.

### `Ectype: duplicate roleId '<id>' in <assembly> (already provided by <assembly>) - the duplicate is skipped.`

Two installed mods declare the same `roleId`. The first one the scan met wins. Rename the
`roleId` in one of them. The id seeds every GUID of the role, so renaming it after release
orphans saved selections; pick a unique id before releasing.

### `Ectype: discovery requested after registration closed (first terminal build) - refused.`

The first gene-tree terminal was built before discovery ran. The ordinal each role receives
depends on the full set of roles, so a role that appeared later would get a different
ordinal on different clients. Discovery is refused instead. Restart the game. If it recurs on
every launch, the framework's registration is not reaching the point where it runs; check the
log for an earlier `FATAL` or `Pipeline` line.

### `Ectype: role discovery deferred: BepInEx is still loading plugins, and a plugin loaded after this call would be missed. The registration driver runs it once loading has finished.`

The same line names `stats-file discovery`. Something asked for discovery while BepInEx was
still loading plugins, typically a plugin calling `FrameworkStats.EnsureRegistered()` or
spawning a character from its `Awake`. Until loading has finished, the plugin list holds only the
plugins loaded so far, so discovery waits instead of counting roles and stats files short.
Nothing to fix: the driver runs discovery on its first pass, and `discovered <n> role(s)` then
counts every installed role. Logged once per kind of discovery.

The dev tools build checks this at load, logging
`Ectype: dev self-test: discovery deferral passed (plugin loading not finished at load; role and stats-file discovery left to the driver).`
or `Ectype: dev self-test: discovery deferral FAILED: <failures>`. Its own call logs the
`role discovery deferred` line above, which is expected there.

### Role colour warnings

| Line | Meaning |
| --- | --- |
| `Ectype: role '<name>' declares no color - its tree will render untinted (white).` | `color` is missing. |
| `Ectype: role '<name>' color '<c>' is not parseable (expected "#RRGGBB") - the tree will render untinted (white).` | Use a six-digit hex string with a leading `#`. |
| `Ectype: role '<name>' color <c> is too close to white (R+G+B = <n> >= 700) - it will be hard to tell from an untinted tree.` | The red, green and blue values sum to 700 or more of 765. Pick a darker colour. |
| `Ectype: roles '<a>' (<c>) and '<b>' (<c>) have nearly identical accent colors (distance <n> < 90) - the trees will be hard to tell apart.` | The red, green and blue differences between two installed roles sum to less than 90 of 765. Change one. The stock roles use red, blue, green and purple. |

### Suppression warnings

All are logged when the framework resolves what a role mod suppresses. None fails a role.

| Line | Cause |
| --- | --- |
| `Ectype: suppress entry <guid> (from '<roleId>') names a framework-registered role asset - name its roleId in suppressRoles instead. Entry ignored.` | `suppress` takes stock tree GUIDs. Move the role to `suppressRoles`. |
| `Ectype: suppress entry <guid> (from '<roleId>') is a tree whose def or asset did not resolve - entry ignored.` | The GUID names a tree whose data did not load. Check the GUID. |
| `Ectype: suppress entry <guid> (from '<roleId>') names a single perk; only whole trees can be suppressed. Entry ignored.` | A perk GUID is not a tree GUID. |
| `Ectype: suppress entry <guid> (from '<roleId>') resolves to nothing in this game version - entry ignored, nothing suppressed.` | The GUID does not exist in the installed game. |
| `Ectype: role '<id>' lists itself in suppressRoles - entry ignored.` | Remove the entry. |
| `Ectype: role '<id>' suppresses role '<other>', which is not installed - entry ignored.` | Harmless when the other role is optional. |
| `Ectype: suppressRoles cycle through '<id>' - treated as active.` | Role A lists B and B lists A. The cycle is broken in `roleId` order. |

## Registration

Registration runs in stages for each role: `guids`, `custom stats`, `perk assets`, `runtime
assets`, `perk defs`, `tree asset`, `tree def`. It retries every 2 seconds until every stage
passes, because the game's tables load some time after the plugin's `Awake`.

### `Ectype: role '<name>' registered. Tree <guid> as EPerkTree <n>, <m> perk(s). <status>`

Success. `n` is the tree's ordinal, assigned by sorting `roleId` values, so every client with
the same set of role mods gets the same ordinal.

### `Ectype VERIFY '<name>': ok. <n> perk(s) resolve; tree asset built; tree def published.`

The follow-up check after registration. Two failure forms exist:

- `Ectype VERIFY '<name>': perk '<key>' does not resolve by GUID.` The perk's asset did not
  enter the game's registry. Look for an earlier `registration` warning for the role.
- `Ectype VERIFY '<name>': perk '<key>' def.Asset is null - ref not IsRuntime, or the asset was collected.` The registered asset was released. Report it with the log.

`tree def not published` in the success line means the tree def stage was skipped: either
`[General] RegisterStage` is below 6, `[General] PublishTreeDefs` is `false`, or the tree
controller patch is missing (next entry). Reset those keys to their defaults, which are `9` and
`true`.

### `Ectype: '<name>' registration attempt <n> failed at [<stage>]: <message>`

A stage threw. The framework logs the first failure and every tenth after it, and tries again
after 2 seconds. After 200 attempts it gives up with
`Ectype: giving up on '<name>'. Last error: <exception>` and the role is absent for the
session. The message to read is the one after the colon. Common ones:

| Message | Cause and fix |
| --- | --- |
| `StatTable not loaded yet`, `CsTagTable not loaded yet` | A table the game had not loaded when the attempt ran. Transient; later attempts succeed. Reported only if it persists. |
| `custom stat id collision: <a> and <b> derive the same id <n>` | Two custom stats derive one id. Rename one stat. |
| `custom stat <owner> derived id <n> already present in StatTable` | A custom stat's id collides with an existing stat. Rename the stat. |
| `could not set PerkTreeDef.perkTree` | The game's `PerkTreeDef` no longer has the expected field. A game update. |

### `Ectype: '<name>' perk '<key>' level <n> effect skipped: <message>`

One effect in one level could not be built. The perk still registers, without that effect.
The message says why:

| Message | Fix |
| --- | --- |
| `unknown stat '<s>' (not a StatType name, not a framework-owned stat, not a custom stat of this role, not an int id)` | The stat name is misspelled or does not exist. Names are compared without regard to case. The list is in `docs/stat-names.md`. A stat declared by another mod cannot be named. |
| `unknown modifier type '<t>' (percent, scalar, flat, flat2, or a ModifierType name)` | Fix `type`. |
| `effect names no stat` | The effect has no `stat` field. |

### `Ectype: unknown effect kind '<k>' on stat '<s>' - using float.`

`kind` accepts `float` and `int`. Anything else builds a float modifier.

### `Ectype: <context>: tag '<name>' did not resolve (<message>) - dropped from this effect's filter.`

`requiredTags`, `disablingTags` or another tag list names a tag the game does not have. The
effect registers with a narrower filter than written, so it may apply in places you excluded.
Fix the tag name.

### `Ectype: unknown tag criteria '<c>' - using 'and'.`

`requiredTagCriteria` accepts `and` and `or`.

### `Ectype: '<name>' perk '<key>' level <n> has EMPTY StatMods - it costs a point and does nothing.`

A level has no effects. Either add effects, or set `"emptyOk": true` on the perk when the
payload is code (an ability perk) or an unlock. The warning is logged on every launch until one
of the two is done.

### `Ectype: perk '<key>' names iconDonor <guid>, which resolves to no perk icon - falling back to the placeholder.`

`iconDonor` is not the GUID of a registered perk container with an icon. The framework's
placeholder shows instead. Check the GUID against the game's perk list.

### `Ectype: embedded icon '<key>.png' not found in <assembly> - falling back.`

The manifest names an icon key with no matching embedded PNG. The icon resolves in this order:
the embedded PNG, the perk's `iconDonor`, the framework's placeholder. A resource matches when
its name ends with `<key>.png`, compared without regard to case, and the first match wins. Check
that the PNG is an embedded resource, and that no other resource's name ends with the same text.

### `Ectype: could not decode icon '<key>'.` and `Ectype: icon load '<key>' failed: <message>`

The resource exists but is not a readable PNG. Re-export it.

### `Ectype: '<name>' perk '<key>' unlocks item <guid>, which already has an UnlockItemDef from vanilla or another mod. Skipped: this perk grants no fabricator unlock this session.`

A perk's `unlocks` entry names an item that already has an unlock definition. The framework
cannot repoint an existing definition, so that perk grants nothing for this item. The perk
itself registers. Remove the entry or use an item with no unlock of its own.

### `Ectype: '<name>' perk '<key>' unlocks item <guid>, which another role's perk ('<name>' perk '<key>') already claimed this session. Skipped: this perk grants no fabricator unlock for it.`

Two installed roles list the same item in their `unlocks`. The first to register holds the
unlock definition, and the second perk registers normally but grants nothing for that item.
Remove the entry from one role, or give each role its own item.

### `Ectype: carryable '<name>' (<guid>) is registered with no crafting data; it breaks the end-of-run alloy tally, ...`

A mod registered a carryable at runtime without a crafting definition under the same GUID. The
game's recycled-alloy count reads the crafting rules of every carryable on the player ship with
no null check, so it throws on this one. It runs on the host at session start and at the end of
every run, while rewards are computed, in a one-ship vanilla-rules room too. The line names the
asset; the mod that registers it needs to register crafting data for it. When the carryable
came from a `RuntimeContent.Publish` that failed part-way, the line ends by naming the
publisher, says whether it was published as a component, and gives the failure. A component
needs crafting data like any carryable. The framework checks
each runtime asset once, after its own roles have settled, and logs nothing in an install with
no such carryable.

`Ectype: crafting-data audit failed and is off for this session: <exception>` means the check
itself threw; a carryable without crafting data registered from then on is not reported.

### `Ectype: perk '<name>' (target <t>) has an effect on <stat> that matches no stat in <where> collection tree - it stays registered and changes nothing there.`

A perk's effect names a stat that the perk's `target` does not hold. A stat's category never
limits a target, so the effect registers and does nothing. The framework checks after the perk
reapply, and counts a miss only when a reapply at least 10 seconds later still misses, because
modules and abilities join the stat tree after spawn. Change the `target`, or change the stat.

### `Ectype: the PerkTreeController ctor prefix is not applied - tree defs are not published this session. Roles register but no tree renders.`

The patch that injects role trees into the terminal did not apply. The framework withholds
every tree def rather than let the terminal throw. Cause is the same as for `FATAL`.

### `Ectype: dropped perk GUID <guid> before ReApplyPerks (suppressed)` or `(unresolvable - would have thrown and wiped this player's perks)`

A player's saved or replicated perk list holds a GUID that no longer resolves. This happens
when a role mod is uninstalled, when a role's `roleId` or a perk's `key` changed, or when
another player has a role this client lacks. The game's perk reapply would have thrown and
left the player with no perks, so the framework removes the entry first. The save keeps the
entry; reinstalling the mod restores the perk. `(suppressed)` is the same drop for a perk of a
suppressed role.

### `Ectype: perk GUID <guid> held at level <n> but has <m> level(s) - applying level <m> (would have thrown and wiped this player's perks).` and `Ectype: saved perk <name> (<guid>) held at level <n> but has <m> - lowered to <m>, <n-m> point(s) return as unspent.`

A perk has fewer levels than a save or a peer holds, because a mod update removed levels. The
framework applies the top level instead of throwing. The second line is the owner's profile
being corrected: the extra points return as unspent.

### `Ectype: scrubbed saved perk <guid> from a loadout (its tree is suppressed; the point returns as unspent).`

A saved loadout held a perk from a stock tree that a role mod now suppresses. The point is
refunded.

### Things that look like they should work

- **Renaming a `roleId` or a perk `key` after release.** Both seed GUIDs. A rename orphans
  every saved selection exactly as deleting the perk would. Pin an explicit `guid` on a perk to
  survive a key rename.
- **A perk row above 7, or a `col` above 2 on a three-cell row.** Validation only rejects
  `row` below 1. The game throws `ArgumentOutOfRangeException` when the terminal builds, and the
  terminal breaks. Rows 2, 5 and 7 are single cells and need `"wide": true`.
- **A level list written as increments.** Each level's list is the full effect at that level.
  A ladder of +10%, +20%, +30% is written 0.10, 0.20, 0.30.
- **An effect on a vanilla role-ability stat.** `ClassAbilityDuration` and
  `ClassAbilityCooldown` reach every role ability on the character. Register the ability's own
  timing under role-declared stats with `RoleStats.RegisterAbilityTiming` and name those.
- **Naming both ids of a pair on one level.** The hand-attractor stats and their vanilla mirror
  ids compound on one float when a single source names both. Name one.
- **A custom stat with no code reading it.** It registers and shows in tooltips and changes
  nothing.

## Presentation

### `Ectype: tree VE injection for '<name>' failed: <exception>` and `Ectype: tree element for '<name>' missing - its PerkTreeDef was filtered out of this build so the terminal survives without it.`

The framework could not build that role's tree element in a terminal. It removes the role's
tree definition from that terminal's build so the terminal opens without it. Other roles are
unaffected. The exception names the cause; if the next two entries appear before it, they are
the cause.

### `Ectype: no 'Scavenger' PerkTreeVE in this document - cannot place tree '<t>'.`, `Ectype: could not resolve the owning UIDocument (or its visualTreeAsset) for this root - cannot instantiate a pristine tree.`, `Ectype: no 'Scavenger' PerkTreeVE in a fresh instantiation of <asset>.`

The framework builds each role tree from the game's authored Scavenger tree element. The
terminal document no longer has one, or its asset could not be resolved. A game update changed
the terminal layout.

### `Ectype: palette install failed: <exception>`

The per-role colour stylesheets could not be attached to a terminal. Trees render untinted.

### `Ectype geometry [<document>]: document is attached, shown and in a sized panel, but its tree row still has no width after 20s - layout failed.`

The tree row of a terminal never received a width, so nothing shows. The line
carries a dump of the row's layout, and it appears only with `[Debug] VerboseLogging = true`,
the only setting that runs the watcher. Another mod's stylesheet or a game update is the usual cause. Set
`[Presentation] EnableScroll = false`, or add a substring of the document's name to
`[Presentation] ScrollExcludeDocuments` (the dump prints each document's names) to keep the
authored layout, and report the dump.

### `Ectype: vanilla role dump written to <path> (<n> trees).` and `Ectype: vanilla dump attempt <n> failed: <message>`

Both come from a dev tools build with `[Dev] WriteVanillaDump = true`
([CONTRIBUTING.md](../CONTRIBUTING.md#dev-tools-build)). The first confirms
`BepInEx/EctypeDump/vanilla-roles.json` was written. The second is a failed attempt, retried
on the next registration pass and logged on the first and the twentieth failure, after which
the dump stops trying for that launch. If `vanilla-roles.json` does not exist, the build is a
release build or the switch is off: set it in `BepInEx/config/jack.voidcrew.ectype.cfg`,
restart the game and reach the main menu.

### `Ectype: tree scroller install failed in [<document>]: <exception>` and `Ectype: no PerkTreeVE in this document - nothing to wrap.`

With more than four trees the row becomes a horizontal scroller. The wrap failed in that
document. The extra trees overflow off the layout. Use `ScrollExcludeDocuments` as above while
reporting it.

### More than four trees and the extra trees are off screen

`[Presentation] EnableScroll` is `false`, or the document is listed in
`ScrollExcludeDocuments`.

### `Ectype: HUD document has no ClassAbilityContainer/Scavenger element - HUD slot skipped (game update?).`

The HUD layout no longer has the element the role-ability slot is built from. Roles work
without a HUD slot. The same line with `HUD bar buttons are skipped this session` applies to
the ability bar.

### `Ectype: HUD ability-slot wiring failed (reported once; modded roles run without a HUD slot): <exception>`

The slot for a framework role's ability could not be built. The ability still works through
its key.

### `Ectype: HUD ability element has no '<name>' child - that layer keeps the donor's glyph (game update renamed it?).`

A layer of the slot element is missing. The role's icon does not show on that layer.

### `Ectype: HUD slot '<name>' for '<roleId>': glyph MISSING (donor or placeholder shows), siblings [...]`

Logged once per role under `VerboseLogging`. `glyph MISSING` means the hero perk's `icon` key
matched no embedded PNG. The slot shows the donor's art or the placeholder.

### `Ectype: HUD role icon install failed: <exception>` and `Ectype: lobby role icon install failed: <exception>`

The role's icon could not be drawn in the crew HUD or the lobby list. The role works.

### `Ectype: no loaded sprite named '<name>' - that pip layer is left blank.`

A stock sprite the scroller's page indicator borrows is not loaded. The indicator draws
without that layer.

### Role wording

| Line | Cause |
| --- | --- |
| `Ectype: role wording installed.` | Normal. A `(chained after <type>)` suffix means the game or another mod had its own table postprocessor; it still runs first. |
| `Ectype: role wording: no entry '<key>' in <table> (<locale>) - the game shows its own text there (game update renamed the key?).` | A listed string-table key no longer exists. That one place keeps saying "Class". |
| `Ectype: role wording: cannot list loaded string tables (Unity Localization update?) - tables already loaded keep the game's text until the language changes.` | Tables the game loaded before the framework were not rewritten. Changing language and back, or a restart, reloads them through the hook. |
| `Ectype: role wording (<what>) failed, reported once: <exception>` | One step of the rewrite threw. The game's own text shows where that step would have changed it; nothing else is affected. |

"Class" still shows after turning `[Presentation] RoleWording` on mid-session: the screen was
built before the switch. Reopen it, or restart. Non-English languages are never changed.

### HUD ability bar

| Line | Cause |
| --- | --- |
| `Ectype: HUD bar refused a button with no id.` | `HudButtonSpec.Id` is empty. |
| `Ectype: HUD bar refused '<id>': that id is already registered.` | Two buttons share an id. Use `"<plugin GUID>/<name>"`. |
| `Ectype: HUD bar refused '<id>': the bar holds 4 buttons and they are taken by <ids>.` | The bar holds at most four buttons across every mod. `Register` returns `null`. |
| `Ectype: HUD bar button '<id>' threw and is hidden for the rest of this session: <exception>` | One of the spec's callbacks (`Key`, `Fill`, `Visible`) threw. That button is hidden; the rest of the bar runs. |
| `Ectype: HUD bar glyph '<name>' is not readable, so its corners are not trimmed to the frame; content there may show outside it.` | The glyph texture was created without read access. Make it readable, or keep the glyph clear of the corners. |

## Abilities

An ability is a `ClassAbility` subclass returned by a factory registered with
`RoleRegistry.RegisterAbilityFactory(roleId, factory)` at the plugin's `Awake`. The framework
builds one per character spawn, installs it into the character's Opsive locomotion, and points
it at the role's hero, row-5 and row-7 banner perks.

### `Ectype: ability factory registered for '<roleId>'.`

The factory call arrived. If the line is absent, the call never ran: check plugin load order
and the `[BepInDependency]` attribute. A factory registered for a `roleId` with no manifest
does nothing.

### `Ectype: ability factory for '<roleId>' threw - the role stays data-only this session: <exception>`

The factory threw on a character spawn. The role has no ability this session and its perks
still apply. Fix the exception.

### `Ectype: ability factory for '<roleId>' returned <null or a type>, not an EctypeRoleAbility - the role stays data-only this session.`

The factory must return a new `EctypeRoleAbility` subclass instance. The framework rebuilds a
character's ability array as the abilities that are not role abilities, in their order,
followed by each role's `EctypeRoleAbility`; an ability of any other type would be kept in the
first part and appended again by every rebuild, so it is refused.

### `Ectype: ability field wiring failed for '<roleId>' (member rename? see warnings above) - ability not installed.`

One of the identity fields on the ability (`AbilityPerk`, `CapstonePerk`,
`SuperiorAbilityPerk`, `abilityUsable`, `tags`) could not be set. The warning above the error
reads `field '<name>' not found on <Type> (game update?)` and names the missing field. A game
update renamed it.

### `Ectype: installing '<roleId>' ability into the locomotion failed: <exception>`, `Ectype: ability install sweep failed: <exception>`

Installing the ability into the character failed. That character has no ability from the role
until it respawns. Other characters are unaffected, and so are the other roles: every role's
ability is installed on its own, and when the shared array rebuild throws, the new abilities
are added back one at a time so only the role whose ability throws is skipped. With
`VerboseLogging` on, that retry logs `Ectype: one rebuild for <n> role ability(ies) threw;
retrying one role at a time: <message>`. `Ectype: rebuilding the ability array after a failed
install failed: <exception>` means the final rebuild without the failed ability threw too; the
character's ability array may still hold it until the next spawn.

### `Ectype: could not read m_CharacterLocomotion off a ClassAbility - game/Opsive update? Modded abilities will not install.`

The field the framework reads the locomotion from is gone. No framework ability installs.

### `Ectype: <AbilityType>.OnApplyEffect threw (reported once): <exception>` and `... OnRemoveEffect threw ...`

An override on an `EctypeRoleAbility` subclass threw. The base class catches the exception so
Opsive's update loop keeps running, and logs it once per ability type. Fix the override.

### `Ectype: <AbilityType> channel <how it ended>, cooldown <n> s.`

Logged with `[Debug] VerboseLogging` on, by the owning client, once per channel end. `ran its
full <n> s` is a channel that ran out. `cancelled after <used> of <n> s (<cause>)` is an end
from the ability's cancel policy, and `stopped after ...` an end from outside it: a deselect,
a despawn. `scaled to the share used` marks a partial cooldown.

### `Ectype: <AbilityType> cancel policy: <step> threw (reported once): <exception>`

One step of the cancel policy failed: a trigger's check, a subscription, the deferred stop or
the early-end cooldown. A trigger that threw records nothing, so the channel runs on until
another trigger or its own end stops it. A failed cooldown rewrite leaves the full cooldown.
A `CollisionSpeed` callback that throws lands here, named as the collision check.

### `Ectype: <AbilityType>.RequestCancel ignored: its CancelPolicy does not list CancelTriggers.Requested (reported once).`

The ability called `RequestCancel` with no policy, or with a policy whose `On` lacks
`Requested`. Add `CancelTriggers.Requested` to `On`.

### `Ectype: <AbilityType>.OwnerCanUse threw (reported once; usability left as it was): <exception>`

The ability's usability override threw. `AbilityUsable` keeps its last value until a later
call returns. Fix the override.

### `Ectype: could not repoint <VanillaAbilityType> onto '<roleId>' (field rename? see warnings above) - that role has no active ability.`

A role suppresses a stock tree and takes over the stock ability that tree owned. The repoint
failed because a field was renamed. The role has no ability.

### `Ectype: ClassAbility.VerifyIfIsSelectedAbility not found - game update? Adopted abilities will not select until the next loadout change.`

An adopted stock ability selects only after the next loadout change.

### `Ectype: deciding the capstone payload for <AbilityType> failed - the vanilla payload stays, and it may stack with the role's authored effects: <exception>`

A role that adopted a stock ability and authored its own capstone effects may receive both.

### Things that look like they should work

- **The ability key does nothing for the first seconds after selecting the perk.** Selecting
  the hero perk, and every respawn, starts the full cooldown, as for any role ability.
- **Role code writes `AbilityUsable`.** The framework decides it again on the owning client's
  next idle tick, so the two writes alternate and each raises the HUD's usable-changed event.
  Override `OwnerCanUse()` instead.
- **A subclass overrides `Update`, `InactiveUpdate`, `AbilityStarted`, `AbilityStopped`,
  `ActivationKeyPressed` or `OnDestroy` without calling its base.** The cancel policy and the
  usability check run from those methods. Without the base call, cancels are never stopped,
  the triggers are never unsubscribed, or usability is never decided.
- **The ability key does not cancel a channel.** `On` lacks `CancelTriggers.AbilityKey`.
  Without it a press while the channel runs goes to the game's own start, which refuses.
- **An ability added at runtime works in solo and breaks other players.** Opsive replicates
  ability start and stop by position in the character's ability array. A client whose array
  differs resolves the number against the wrong ability or past the end of the array, and the
  exception lands inside the engine's own tick on every other client, once per start and once
  per stop. Register the ability with `RuntimeAbilities.Register(ability, key)` after it is in
  the array, with a literal key `"<plugin GUID>/<name>"`. The framework then replicates it by key
  on its own channel. A framework role ability is registered automatically as
  `ectype:<roleId>`.
- **A `RuntimeAbilities` key computed from runtime state.** The key must be the same on every
  client for the same ability. A key built from an index, an instance id or anything that
  differs between clients never matches.

## Multiplayer

### A joiner is refused at join

Which screen says what the problem is:

| What the joiner sees | Check that refused | Cause |
| --- | --- | --- |
| `Disconnected: Incompatable mod list` (VoidManager's spelling) | VoidManager, on the joiner's client | The two mod lists differ in a mod declared `All`: a different version, or a mod only one side has. |
| `Host is missing the required mod` | VoidManager | The joiner has an `All` mod the host lacks. |
| `Client is missing the required mod` | VoidManager | The host has an `All` mod the joiner lacks. |
| A screen that lists individual assets | The game's asset check | One side registered required content (a role's tree or perks, for example) that the other did not. |
| The same screen naming `Ectype Framework <version> (network contract <n>)` | The game's asset check | The two frameworks speak different network contracts. The name is the host's framework. |
| Removed from the room after arriving, with no message from the framework | VoidManager, on the host | Same version, different DLL bytes. Only the host compares hashes. |
| Removed at once, chat says `Kicked player <name> for not having mods.` | VoidManager, on the host | The joiner has no VoidManager and the host runs a mod declared `All` to VoidManager (a role mod that declares one, for example; a role mod that follows the examples declares none) or has turned VoidManager's progression switch off. VoidManager's policy: install VoidManager, or host without it. |

Fix every case the same way: install the host's exact versions. The Void Crew Mod Launcher
does this for a joiner when the host enabled the mods in it; without the launcher, match each
version by hand. Raise the version of any mod whose bytes changed.

### Everyone has the same version and one player is still refused

The two DLLs differ. A dependent records the framework assembly version it was compiled
against, so a locally rebuilt dependent differs from a downloaded one at the same version
number. Publish the build to Thunderstore under a new version and have everyone install that
version.

### A player lacks a role mod and the room runs

It does not. The asset check refuses the join in both directions. See `multiplayer.md`.

### A role is suppressed and players still need it

Things that look like they should work and do not:

- **A suppressed role still has to be installed by everyone.** Suppression through another
  role's `suppressRoles` hides a role and leaves its assets registered, so the asset check
  still compares them.
- **Suppression does not delete saves.** A suppressed role's perks stay in each loadout and
  read as absent. Removing the role mod that suppresses it brings the build back.
- **There is no in-game switch.** Which roles are suppressed follows from the installed role
  mods' manifests alone. To change it, change the installed mod set.

### Mutator guards

The framework removes mutators the local client cannot resolve, so a client missing a mutator's
mod does not throw when the host activates it.

| Line | Meaning |
| --- | --- |
| `Ectype: mutator <guid> is active this session but not registered on this client (its mod is not installed here) - skipped.` | The host started a run with a mutator this client lacks. The run starts without it on this client. Install the mutator's mod to take part in it. |
| `Ectype: mutator <guid> is listed (saved or selected session) but not registered on this client - hidden from the mutator list until its mod is enabled.` | A saved run or a selected session names a mutator whose mod is missing or disabled. The saved list is left as it was; enabling the mod brings the entry back. |
| `Ectype: mutator-safety filter failed, starting mutators unfiltered this session: <exception>` and `Ectype: mutator-list UI filter failed, list unfiltered: <exception>` | The guard threw. The game's own unguarded code runs and a missing mutator throws a `NullReferenceException`. |

### Ability replication

| Line | Cause |
| --- | --- |
| `Ectype: ignored ability-sync for view <id> from a player who does not own it.` | A message tried to drive a character it did not own. Logged once per sender and view. Another client is running something that sends ability messages for characters it does not own. |
| `Ectype: CustomPunCharacter.<name> not found - <consequence> (game update?)` | A game method the replication patches is gone. The consequence names what stops working (late joiners not learning running abilities, for one). |
| `Ectype: dropped ability-sync start '<key>' for view <id>: the character had no look source after 5 s.` | A start arrived for a character on this client that never became able to run an ability, so it was not started here. The owner's next start replicates normally. |
| `Ectype: ability-sync send failed: <exception>`, `Ectype: handling ability-sync message failed: <exception>`, `Ectype: late-join ability-sync failed: <exception>`, `Ectype: resolving ability-sync recipients failed: <exception>` | A step of the keyed channel threw. A registered ability never falls back to the index RPC, so a failed send is a dropped state update. |

A registered ability reaches only peers whose player property `Ectype` carries this build's
network contract. A peer without it sees no message it cannot act on and ignores keys it has
no ability for.

### The framework's network channel

Ability replication, enemy-status replication, character-status requests and condition answers
ride one Photon event, code 181. Every message starts with a subtype byte: 1 is an ability start or stop, 2 an
enemy status apply or remove on a space object or a part, 3 a batch of coalesced enemy status applications
(`enemy-status-applyN`), 4 a request for a status on the recipient's own character
(`character-status-request`), 5 a character's own client announcing a status on that character
for presentation, or its early end (`character-status-applied`), 6 the target's verdict on a
request, sent to the requester (`character-status-result`), 7 a player's own client publishing
that player's condition answer (`condition-mask`).

| Line | Cause |
| --- | --- |
| `Ectype: listening on Photon event 181 (<n> message type(s), network contract <c>).` | The receive path is subscribed. Logged once, on the first frame. Without it no framework message is received on this client. |
| `Ectype: net send <name> (subtype <s>) to actor(s) <list>.` | VerboseLogging only. One per message sent, naming its recipients. |
| `Ectype: net recv <name> (subtype <s>) from actor <a>.` | VerboseLogging only. One per message received, naming the sender's actor number. |
| `Ectype: published player property 'Ectype' = <c> for the next join.` or `... to the room.` | VerboseLogging only. The local player now carries the property other clients filter recipients by. |
| `Ectype: ignored net subtype <s> from actor <a>: this build has no handler for it (a different network contract?).` | Logged once per subtype. The sender runs a framework on another network contract. The contract marker normally refuses such a peer at join. |
| `Ectype: ignored a malformed net event from actor <a> (no subtype byte).` | Logged once. Something else raised event 181 with another payload: another mod using the same code. |
| `Ectype: network contract <c> marker registered (<guid>, effect <effect>).` | The contract marker asset is in the game's registry. |
| `Ectype: player '<name>' (actor <a>) runs a framework on network contract <n>, this one speaks <c>: no ability or status messages are exchanged with them.` | Logged once per player. The join check did not refuse them, which happens in a build made with `-p:NoProgressionFlag=true` (its marker is outside the compared set) or with the framework disabled on one side. Install the same framework on both sides. |
| `Ectype: ignored net <name> (subtype <s>) from actor <a>: its fields match no declared layout` | Logged once per sender and subtype. A message with the wrong field types; the sender runs another layout under the same contract number, which is a framework bug. |
| `Ectype: net <name> (subtype <s>) not sent: its arguments match no declared layout` | An error in the framework itself; reported once per subtype. |
| `Ectype: net <name> (subtype <s>) send to actor(s) <list> refused by Photon (not connected?); reported once per subtype and player in each room.` | Photon would not queue the event, usually while the connection drops or the room is being left. The verbose `net send` line ends in `FAILED` for each such send. |

To check replication between two clients, turn on VerboseLogging on both, activate a
registered ability on one and apply an enemy status on it. The sender logs one `net send` line
per message and the other client one `net recv` line naming the same subtype and the sender's
actor number. A `net send` with no matching `net recv` means the receiver is not subscribed;
no `net send` at all means the receiver is not in the recipient list, because its `Ectype`
property is missing or carries another contract.

### Rooms with more than one ship

Each check below is a log line a tester can look for. The verbose ones need `[Debug]
VerboseLogging` on, on every client compared.

| Line | What it shows | Check |
| --- | --- | --- |
| `Ectype: topology: <n> ship(s), provider=<single\|fleet>[, <k> dying][, numbers from <VCF_Ships\|view-id rank>].` | The settled count of living ships, about two seconds after each mission start and each ship loss. `provider=fleet` means Void Crew Fleet's API is bound and the Fleet plugin is enabled; the `numbers from` tail then says whether ship numbers come from Fleet's published list or from spawn order. | A vanilla mission logs `1 ship(s), provider=single.` A three-ship Fleet mission logs `3 ship(s), provider=fleet, numbers from VCF_Ships.` on every client. |
| `Ectype: topology: Void Crew Fleet <version> bound, API v<n>[; missing <members>, answered from game data instead].` | Fleet was found at start-up. The tail names API members this Fleet lacks; those answers come from game data. | Logged once per launch with Fleet installed. |
| `Ectype: topology: Void Crew Fleet <version> has API v<n>; this framework reads v1, so answers come from game data alone.` | Fleet's API version is one whose members this framework was not written against, so it is not bound. | Update the framework to one that reads that version. |
| `Ectype: topology: Void Crew Fleet <version> is loaded but has no VoidCrewFleet.FleetApi; answers come from game data alone.` and `Ectype: topology: binding Void Crew Fleet's API failed; answers come from game data alone: <message>` | Fleet is installed but its API could not be found or bound. | Crew ships then come from the aboard rule, so a player standing on another ship resolves to it. |
| `Ectype: topology: Fleet's VCF_Ships room property failed its shape check (<why>); ship numbers come from view-id rank instead.` | Fleet's published ship list was not an array of one to six view ids, or named one id twice, so ship numbers come from spawn order. | Numbers can then differ on a client that joined after a ship was lost. |
| `Ectype: <target> - actor <n> → ship <k> (<source>).`, `... → ships <k>, <k> (<source>).` or `... → no ship (<source>).` (verbose) | Where one holder's contribution for a ship target sits, logged when it changes. For `characterShip`, which rule decided: `single`, `only living ship`, `fleet crew`, `aboard, same faction`; or why it is pending: `single, other side's ship`, `only living ship, other side's ship`, `single, no ship`, `no living ship`, `fleet: not playing`, `fleet ship <n> not alive`, `pending`. For `characterAboard`, read from the holder's own condition answer: `aboard`; or why it names none: `no answer from the holder yet`, `not on own ship` (one ship in the room), `open space`, `ship <n> not alive`, `aboard another side's ship`. For `characterFleet`: `holder's side`, `no living ship on the holder's side`. For `seatFleet`: `seat's side`, `not seated`, `no living ship on the seat's side`. | With holders on two ships and Void Crew Fleet installed, every client, the host included, logs the same ships for each actor; `characterAboard` agrees once the holder's answer has arrived. A PvP boarder never resolves `characterShip` or `characterAboard` to the enemy's ship, and when one team's ship is the last one left, the other team's players log `other side's ship`. |
| `Ectype: perk route - actor <n> contributes <m> modifier(s) to <k> ship(s)[ and the character][, <d> detached module tree(s)][, waiting for a ship][, <h> perk(s) held off by conditions (<conditions>)].` (verbose) | One holder's routed totals, logged when they change. `waiting for a ship`: the holder's targets name no ship yet. `held off by conditions` names the holder's condition answer this client applied (`unknown` until it arrives). | A `characterFleet` holder in a co-op room of three ships logs `to 3 ship(s)` on every client. |
| `Ectype: conditions - actor <n> now <conditions>[ (aboard ship <k>)] (this client).` and `Ectype: conditions - actor <n> now <conditions>[ (aboard ship <k>)].` (verbose) | The first: this client adopted a new condition answer for its own player and sends it. The second: another player's answer arrived. `<conditions>` lists the conditions that hold, or `none`; `aboard ship <k>` is the ship the character stands in, of any side, dying or not. Logged only while an installed role declares a condition or a `characterAboard` perk. | The same actor's line on the two clients names the same conditions and ship. |
| `Ectype: ignored a condition answer (mask <m>, aboard ship <k>) from actor <a>: it carries values this network contract does not define (reported once per sender).` | A peer sent a condition answer this build cannot read, which on one network contract is a framework bug. That player's conditional and `characterAboard` perks stay as they were. | |
| `Ectype: IncomingProjectileSpeed: shot <id> → ship <k>, factor <f>.` (verbose; with one ship, only when the factor is not 1) | The ship a hostile shot was bound to as it registered, and the factor it carries. | Two ships with different factors: a shot aimed at each carries its own ship's factor, and the same `<id>` logs the same `<k>` on both clients. |
| `Ectype: IncomingProjectileSpeed on ship <k> now <f>.` (verbose) | One ship's factor changed; its shots in flight take the new value. | Only that ship's shots change speed. |
| `Ectype: status marker lock gate bound to ship <k>.` (verbose) | The ship whose target locks gate lock-only status markers on this client. | In co-op, walking from one ship into another logs the new ship. |
| `Ectype: fleet arrived from the void (<n> ship(s), <kind>, server <ms>, <k> subscribers).` (the process's first at `[Info]`, later ones verbose) | `ShipArrivals.FleetArrived` fired. | With `VerboseLogging` on, a three-ship jump logs three `ship arrived from the void` lines and one of these on each client. |
| `Ectype: topology: ship <k> started dying.` (verbose) | The death-start broadcast reached this client. At the next pass every holder on that ship resolves again by the crew-ship rules: with Fleet active they go pending; without it, to a single living ship on their side, or to the same-faction ship they stand on. | Logged once per lost ship on every client. |
| `Ectype: Topology.Changed subscriber <Type>.<method> threw: <exception>` | A subscriber to `Topology.Changed` threw. Each runs in its own `try` block, so the others still ran. | |
| `Ectype: topology ship registration failed: <exception>`, `Ectype: topology ship removal failed: <exception>`, `Ectype: topology ship death handling failed: <exception>` | A ship lifecycle patch threw. The registry can then miss a ship or keep a destroyed one until its next prune. | |
| `Ectype: perk route rebuild for a ship change failed: <exception>` | Moving one holder's contribution to its newly resolved ships threw. That holder is retried at the next pass. | |
| `Ectype: perk route reapply failed: <exception>`, `Ectype: perk route reset failed: <exception>`, `Ectype: perk route re-parent handling failed: <exception>`, `Ectype: perk route player-removal handling failed: <exception>` | Applying or removing a holder's routed contribution threw at a perk reapply, a perk reset, a module tree gaining a parent, or a player leaving. The next rebuild of that holder starts from scratch. | |
| `Ectype: <target> perk '<name>' held at level <n> has no such level - skipped.` | A routed perk is held at a level its asset does not have, past the level clamp that normally prevents it. | |
| `Ectype: SittingInChair.<method> not found (game update?); seatFleet perks follow seat changes at the next pass instead.` and `Ectype: perk route seat hooks failed: <exception>` | The seat hooks did not install. `seatFleet` still follows sitting and standing, up to a quarter of a second late. | |
| `Ectype: dev self-test: perk scopes passed (4 ship sets over 8 actors in a two-side room and the one-ship collapse, split math, validation, 7 condition masks, 128 mask round trips, RoleContext).` (dev tools build only) | Every ship target, distribution, condition and `RoleContext` answer came out as documented for a synthetic room with two sides, `characterAboard` resolved from each holder's own answer, and every condition answer, with its aboard ship number, survives the network round trip. A `FAILED` line names each wrong answer. | Logged once per launch, at load. |
| `Ectype: dev self-test: timed stat copy passed - DeepCopy returned; <n> objects walked, no StatCollection, no Unity object other than a ScriptableObject; copy of applied value 0.25 then 0, copy of template 0.25 then 0 (expected 0.25 then 0).` (dev tools build only) | A stat modifier carrying a live timed-stat value survives the game's deep copy without dragging in the target collection, and both kinds of copy follow the curve and go neutral at the end. A `FAILED` line names what the copy reached or which amount was wrong. | Logged once per launch, a few seconds after a character exists. The test names a ship-only stat on a character, so it also logs one `has no effect there` warning. |
| `Ectype: timed stat copy check on apply failed (reported once): <exception>` | The check that finds copies of a timed-stat modifier as a collection applies them threw. Copies of applied values may then keep the amount they had when copied. | |
| `Ectype: timed stat '<label>': refreshing a copy threw; the copy is no longer refreshed: <message>` (verbose) | A copy of a timed-stat modifier could not be recalculated, usually because its collection went away. | |

## Utility APIs

These lines come from the APIs a non-role mod calls.

### Identifiers

Every identifier a mod hands the framework is its plugin GUID (an owner) or
`"<plugin GUID>/<name>"` (an id); [identifiers.md](identifiers.md) has the rule, the check and the
full list of `<problem>` texts.

| Line | Cause and fix |
| --- | --- |
| `Ectype: <API> '<id>' does not follow the identifier rule: <problem>. It still works.` | A character status, enemy status, timed stat, HUD bar button or runtime ability key, or a loot owner, that is not in the form. `<API>` is `character status`, `enemy status`, `timed stat`, `HUD bar button`, `runtime ability` or `loot owner`. Logged once per id. Rename it to `"<plugin GUID>/<name>"`, or set the owner to the plugin GUID. |
| `Ectype: interaction gate '<id>' refused: <problem>.` | `InteractionGate.Register` returned false. Use `"<plugin GUID>/<name>"`. |
| `... no plugin GUID before a '/'; expected "<plugin GUID>/<name>"` | The id joins the GUID and the name with something other than `/`, often `PLUGIN_GUID + ".name"`. |
| `... is not the GUID of a loaded BepInEx plugin ...` | The owner or prefix is a short name, a display name, the GUID in other capitals, or the GUID of a plugin that loads after the caller. Use the `[BepInPlugin]` GUID exactly. |
| `... is reserved for the framework ...` | `ectype` and `framework` belong to the framework. |
| `Ectype: dev self-test: identifiers passed (own GUID present during Awake; conforming, missing prefix, unknown GUID, reserved owner, role exception).` or `Ectype: dev self-test: identifiers FAILED: <failures>` | Dev tools build only, at load: the framework's own GUID is in the plugin table during its own `Awake`, and the check accepts and refuses each documented case. |

### Enemy and character statuses

| Line | Cause and fix |
| --- | --- |
| `Ectype: status '<key>' is not registered on this client. Register the template at Awake.` | `Apply` was called with a key nobody registered here. Call `EnemyStatuses.Register` at `Awake` on every client from a literal key. Logged once per key. |
| `Ectype: peer applied unknown enemy status '<key>'; ignoring (mod not installed here?).` | Another player applied a status this client has no template for. The status does not exist on this client. Install the mod, or accept that the peer's simulation differs. |
| `Ectype: status '<key>' on a null/viewless target ignored.` | The target is null or has no `PhotonView`. |
| `Ectype: Apply('<key>') with duration <s>s ignored.` | The duration is zero, negative or not finite. |
| `Ectype: Apply('<key>') skipped; <target> is invulnerable.` | `SkipsInvulnerableTargets` is set and the target's `Invulnerability` stat is above zero. |
| `Ectype: status '<key>' matched no registered stat on <Type>; it has no effect there.` | None of the status's stat entries names a stat the target registers. The game ignores an unmatched stat without logging. Use `OnApplied` and `OnRemoved` for anything without a registered stat. |
| `Ectype: status-<marker or vfx> cap (<n>) reached; a further status takes the slot of the farthest one only when clearly nearer, else it runs without <a marker or a visual> until one frees up ([EnemyStatuses] <key>).` | `[EnemyStatuses] MarkerCap` or `VfxCap` is full. Logged once. From then on a status nearer the viewed ship than the farthest decorated one, by 10% of that distance or 25 m whichever is larger, takes its slot; any other runs undecorated until a slot frees. |
| `Ectype: status '<key>' vfx donor '<name>' not found among loaded prefabs; no visual attached.` | `VfxDonorName` matches no loaded prefab. Names come from a prefab dump of the running game. |
| `Ectype: framework is inert this session; enemy statuses are disabled.` and the character-status form | The framework's patches did not apply. See `FATAL`. |
| `Ectype: status '<key>' re-registered; replacing the previous template.` | Two registrations of one key. The later one wins. |
| `Ectype: status '<key>' presentation failed`, `tick failed`, `stat removal failed` (each with `(suppressing further reports)` where shown) | A callback or presentation step threw. Logged once per status. |
| `Ectype: handling enemy-status message failed: <exception>` | A received status message threw before it was applied. That application is lost on this client. |
| `Ectype: status '<key>' deals damage over time with Stance Any, so it also damages a target on the applier's own side; set Stance = StatusStance.Hostile.` | Logged at `Register`. A damage-over-time status with no stance hurts friendly targets it is applied to. Set `Stance = StatusStance.Hostile`. |
| `Ectype: refused enemy status '<key>' apply from actor <a> on <target>: stance <Hostile or Friendly> and the sender is on the target's side.` or `... is on another side from the target.` | Another client sent an application its stance forbids: a `Hostile` status from a client on the target's side, or a `Friendly` one from another side. When the sender is the master and the attacker an NPC, the NPC's side was judged. The status is not applied here. The sending client runs the same check first, so this means its view of the sides differed (a team change in the last moment) or it runs a modified framework. At most one line per sender, operation and status per 30 s; a later line ends `<n> more like it from this sender since the last report.` |
| `Ectype: refused enemy status '<key>' apply from actor <a> on <target>: stance <Hostile or Friendly> and the sender's side is unknown (no character and no crew ship).` | The sender has no character and no crew ship on this client (a spectator, or a player between death and respawn with no ship), so a status with a stance cannot judge it. Throttled as above. |
| `Ectype: refused enemy status '<key>' remove from actor <a> on <target>: stance <Hostile or Friendly> and the sender is <on the target's side, on another side from the target, or of unknown side>; only a sender the stance lets apply it, or the master, may remove it.` | A client that is not the master tried to remove a status its stance would not let it apply: for a `Hostile` status, a player on the target's side. The status keeps running. Logged only while the status is active here; throttled as above. |
| `Ectype: refused enemy status '<key>' <apply or remove> from actor <a> on <target or "view <id> part <index>">: stance MasterOnly and actor <a> is not the master client. Further refusals of this status from this actor are not logged.` | A client that is not the room's master client sent an application or removal of a `MasterOnly` status. Nothing changes here. Either that client runs a modified framework or mod, or it lost the master role while its message travelled. Logged once per sender and status for the session. |
| `Ectype: Apply('<key>') on <target> refused: stance MasterOnly and actor <a> is not the master client.` (and `Remove`) | This client called `Apply` or `Remove` for a `MasterOnly` status without being the master. Logged once per operation and status; `TryApply` and `TryRemove` return `NotMaster` instead and log only with VerboseLogging. Call it from the host's code path. |
| `Ectype: status '<key>' on an invalid part (view <id> part <index>) ignored.` | `Apply` or `Remove` for a part whose view id is 0 or whose index is negative: `StatusPart.Of` found no PhotonView above the component, or the component is not under it. The call returns `InvalidTarget`. |
| `Ectype: status '<key>' on view <id> part <index>: no such view on this client.` (VerboseLogging) | The part's PhotonView does not exist here (not spawned yet, or destroyed). The call returns `InvalidTarget`. |
| `Ectype: status '<key>' applied to a part sets stat entries, damage over time, OnTick or SuspendsAbilities, which apply to space objects only; on a part it runs its timer and callbacks.` | Logged once per status. A part has no stats or hit points; do the status's work in `OnInstanceApplied` and `OnInstanceRemoved`. |
| `Ectype: status '<key>' on view <id> part <index> refused: the view already holds 64 part statuses, the most one view may hold (logged once per view).` | A new part status on a view that already holds 64 live part statuses, applied here or received. It is refused `Failed`; re-applying a live one still works. A mod that needs more under one view names parts under views of their own. |
| `Ectype: status '<key>' on view <id> part <index> from actor <a> refused: the view has <n> components, so the index names no part.` | A new part status whose index is at or past the number of components under the view, of any type. It is refused `InvalidTarget`. Applied here, it is logged once per status; received, it is throttled per sender and status. A `StatusPart` built by hand with a wrong index, or a modified client. |
| `Ectype: ending part statuses failed (reported once): <exception>` | Ending expired part statuses threw. Space-object statuses and markers still ran this frame. |
| `Ectype: status '<key>' on view <id> part <index>: an application from actor <a> started before this client's session or before its removal here; ignored.` (VerboseLogging) | An application raised in the previous session, or sent before its sender learned of a removal this client already made. Expected; nothing to do. |
| `Ectype: Apply('<key>') on <target> refused: <reason>. Logged once per status; TryApply returns the reason.` and the `Remove('<key>')` form ending `TryRemove returns the reason.` | This client's own `Apply` or `Remove` failed the same check, with the reasons above, and nothing was sent. Logged once per operation and key, because those methods return nothing. Through `TryApply` or `TryRemove` the same line, without the last sentence, is logged only with `VerboseLogging`. |
| `Ectype: status '<key>' applied for <ms> ms with CoalesceMs <c>; it can end before its batch arrives, and the peers then never see it.` | Logged once per key. The duration is no longer than the coalescing window plus 500 ms, so the local status can end before its batch reaches a peer, and a peer that never had the status ignores a batch that arrives after its end. Keep `CoalesceMs` well below the shortest duration the status is applied for. |
| `Ectype: status '<key>' on <target>: tick skipped, applier actor <a> is no longer hostile to it.` (verbose) | On the target's owner: a `Hostile` damage-over-time status whose creating applier (or NPC attacker) is now on the target's side. Its ticks are skipped, not deferred, until the sides differ again. Logged once per spell of skipping. |
| `Ectype: status <key> on <target> hidden by visibility <rule> (viewer side <v>, applier sides <list>, target side <t>).` (verbose) | The status's `Visibility` rule hides its marker and visual from this client. The status itself runs. `<list>` is every side an accepted application came from; a side of `-1` is unknown, which hides every rule but `All`. Logged once each time the status becomes hidden. |
| `Ectype: status '<key>' on <target>: <n> application(s) in one <w> ms window, 1 send.` or `..., 0 sends (no peers).` (verbose) | A `CoalesceMs` batch was flushed. `<n>` applications made on this client travelled as one message, or none was needed because no peer runs the framework. A batch goes out even when this client's copy has ended, for a peer whose copy another client extended. |
| `Ectype: status '<key>' on <target>: a batch of <n> application(s) from actor <a> arrived after the status ended; ignored.` (verbose) | A coalesced batch reached this client after the timer it carries had run out, and this client has no copy of the status. Creating one would start a status already over. A copy still running here takes the stacks instead. |
| `Ectype: status '<key>' on <target>: an application from actor <a> started before its removal here; ignored.` (verbose) | The sender applied the status before it learned of a removal this client had already processed, and the message arrived afterwards: Photon orders messages per sender, not across senders. Each client remembers a removal from the remover's server time for `CoalesceMs` plus 2 s and ignores applications started before it, so the removed status is not re-created. |
| `Ectype: status '<key>' on <target>: an application from actor <a> started before this client's current session; ignored.` (verbose) | The application was raised in the previous session and dispatched only after the new scene loaded, because the game pauses the message queue across a session change. Its view id may now name an object of the new scene, so it is dropped. |
| `Ectype: sending coalesced status applications failed (reported once): <exception>` | Flushing the coalescing outbox threw. The batches taken this frame are lost; the status pump still ran. |
| `Ectype: status marker for '<key>' on <target> evicted at <d> m from the view ship, for '<key>' on <target> at <d> m (MarkerCap <n>).` and `Ectype: status visual for ... (VfxCap <n>).` (verbose) | The cap was full, so the marker or visual farthest from the ship this client views gave its slot to a status nearer by 10% of that distance or 25 m, whichever is larger. The evicted status keeps running and takes a slot again when one frees. |
| `Ectype: character status '<key>' registered (<n> stat mods, max stacks <m>[, accepts requests][, presented]).` | `Register` accepted the template. `accepts requests` and `presented` appear when it sets `AcceptsRequests` and `Presented`. |
| `Ectype: character status '<key>' sets Replicated, which changes nothing: a status runs on the client that owns the character. AcceptsRequests lets other clients request it, and Presented shows it to them.` | Logged once per key, on `Apply`. `Replicated` declares a wish and does nothing. Set `AcceptsRequests` for other players to request the status and `Presented` for them to see it. |
| `Ectype: character status '<key>' applied to <name>, a character this client does not own. It runs on this client's copy only and changes nothing for that player; use CharacterStatuses.Request to ask that player's client.` or `...; set AcceptsRequests on the template and use CharacterStatuses.Request to ask that player's client.` | Logged once per key. `Apply` was called on another player's character. That player's damage and movement run on their own client, which never sees this copy. Call `CharacterStatuses.Request` instead; the template must set `AcceptsRequests = true`. |
| `Ectype: character status '<key>' not registered: <field> is <value>; it must be <rule>.` | `Register` refused the template: `Burst` below 1; `MinInterval` or `MaxRange` negative or not finite; `MaxSeconds` not above 0; `MinSeconds` outside 0 to `MaxSeconds`; `MaxMagnitude` not above 0. Every later call with the key logs `is not registered`. |
| `Ectype: character status '<key>' sets request checks (Stance, MaxRange, RequiresLineOfSight, RefuseSeated, RefuseInTube or MinInterval) but not AcceptsRequests, so it accepts no requests for them to judge.` | Logged at `Register`. The checks judge requests only, and a template without `AcceptsRequests = true` refuses every request. Set `AcceptsRequests` or drop the fields. |
| `Ectype: character status '<key>' sets MaxRangeFor, MinIntervalFor, MaxMagnitudeFor or OnRequestApplied but not AcceptsRequests, so no request ever reaches them.` | Logged at `Register`. The limit functions and the callback serve requests only. Set `AcceptsRequests` or drop the fields. |
| `Ectype: character status '<key>' sets Visibility or CreateVfx but is not Presented, so no presentation copy is sent.` | Logged at `Register`. Set `Presented = true` for other players to see the status. |
| `Ectype: Request('<key>') on <name> refused: <reason>.` (verbose) | This client's own `Request` failed a check from its own view, and nothing was sent; the handle is done with the refusal. `<reason>` is one of the reasons below, or `the target's client does not run this framework on network contract <c>`. |
| `Ectype: Request('<key>') with duration <s>s ignored.` | `Request` on this client's own character with a duration that is not a positive finite number. The handle is done with `InvalidDuration`. |
| `Ectype: Request('<key>') failed: <exception>` | `Request` threw. The handle is done with `Failed`. |
| `Ectype: <n> character status requests are waiting for an answer; further requests are refused RateLimited until some are answered or time out (reported once).` | This client sent 256 requests that have not been answered. Each completes on its answer or after 10 s. |
| `Ectype: character status '<key>' requested on <name> (actor <a>, request <id>, <s> s, magnitude <m>).` (verbose) | A request left this client for the target's client, with the duration and magnitude after the template's caps. |
| `Ectype: character status '<key>' request <id> to actor <a> answered <refusal>.` (verbose) | The target's verdict arrived; `None` means applied. |
| `Ectype: character status '<key>' request <id> to actor <a> got no answer in 10 s.` (verbose) | No verdict arrived, and the handle is done with `NoAnswer`: the outcome is unknown. The target left, its client dropped the request at its cap across keys or failed while handling it, or the answer was lost or is late, in which case the status was applied. |
| `Ectype: <n> character status request(s) still waiting at the session change completed with NoAnswer.` (verbose) | Requests sent in the previous session named its characters; their handles end with `NoAnswer` and a late answer is ignored. A request another client raised in the previous session reaches this one before that client's new character does, since Photon keeps one sender's events in order, and is refused because that client has no character here yet. |
| `Ectype: character status '<key>' request <id> to actor <a> given up: 40 newer requests to that player are waiting.` (verbose) | This client keeps at most 40 requests to one player waiting; the oldest is done with `NoAnswer`. |
| `Ectype: character status answer for request <id> from actor <a> ignored: no such request is waiting (timed out?).` (verbose) | An answer arrived after its request timed out, or for a request this client never sent. |
| `Ectype: ignored a character status answer from actor <a>: request <id> went to actor <t>.` | An answer came from a player the request was not sent to. The request keeps waiting for its own target. Throttled as below. |
| `Ectype: refused character status '<key>' request from actor <a> on <name>: <reason>.` | The target's client refused a request and answered the requester. The status is not applied. At most one line per sender, operation and status per 30 s; a later line ends `<n> more like it from this sender since the last report.` `<reason>` is one of: `the template does not set AcceptsRequests, so it accepts no requests`; `duration <s> s is not a finite number of at least MinSeconds <min> s`; `magnitude <m> is not a finite number above 0`; `the target character is dead`; `the requester has no character on this client`; `the requester's character is dead`; `the requester is seated`; `the requester is in a clone tube` or `the target is in a clone tube`; `stance <Hostile or Friendly> and the requester is on the target's side` or `... is on another side from the target`; `stance MasterOnly and the requester is not the master client`; `the requester is <d> m from the target, beyond <limit> m`; `something blocks the line between the requester and the target`; `more than <b> request(s) at once, or more often than one per <i> s`. The requester runs the same checks first, so a refusal here means the two clients saw the characters differently (network delay, a respawn in the last moment) or the requester runs a modified framework. A range refusal near the limit is network delay; the requester's own check allows 15% or 1 m more, so these reach the target to be judged. |
| `Ectype: refused character status '<key>' request from actor <a>: it names actor <t>, not this client.` or `...: this client has no character of its own.` | A request arrived for another player's character, or before this client's character spawned. Throttled per sender, whatever the key. |
| `Ectype: refused character status requests from actor <a>: more than a burst of 21, then 20 a second, across all keys; they are dropped unanswered.` | One player sent requests past the cap across keys. The excess is neither applied nor answered; its handles end with `NoAnswer`. The requesting client keeps the same cap with one token less and refuses `RateLimited` itself, so a client that runs this framework unmodified never reaches it. Throttled per sender. |
| `Ectype: refused character status announcements from actor <a>: more than a burst of 20, then 20 a second; they are dropped.` | One player announced statuses on its character faster than any status changes; a modified client. The excess shows no copy. Throttled per sender. |
| `Ectype: refused a character status request from actor <a>: its key is longer than 128 characters.` and `Ectype: refused a character status announcement from actor <a>: its key is longer than 128 characters.` | A message with an oversized key: a modified or broken client. Throttled per sender. |
| `Ectype: peer requested unknown character status '<key>'; ignoring (mod not installed here?).` and `Ectype: peer announced unknown character status '<key>'; ignoring (mod not installed here?).` | Another player sent a request or an announcement for a key this client has no template for. A request is answered `NotRegistered`. Throttled per sender, whatever the key. Install the mod on every client that should take or see the status. |
| `Ectype: character status '<key>' applied on request from actor <a> (<s> s, magnitude <m>, <d> m).` (verbose) | The target's client accepted a request and applied the status. `<m>` is the magnitude after the cut, the value `OnRequestApplied` receives. |
| `Ectype: character status '<key>' <field>For returned <v> for <name>; it must be <rule>, so the request is judged against <field> <c> (logged once per status and field).` | `<field>` is `MaxRange`, `MinInterval` or `MaxMagnitude`. The template's limit function returned NaN, an infinity, a negative range or interval, or a magnitude limit of 0 or below, for the requester `<name>`; that request and every later one with an unusable result is judged against the constant. Logged on whichever client judged: the requester's own or the target's. A function reading a stat the replica does not hold, or dividing by one that reads 0 there, is the usual cause. Fix the function, and keep the constant at the unupgraded value: a constant `MaxRange` of 0 checks no range. |
| `Ectype: character status '<key>' <field>For threw for <name>; the request is judged against <field> <c> (logged once per status and field): <exception>` | The limit function threw; handled as above. |
| `Ectype: refused character status '<key>' announcement from actor <a>: it names actor <t>'s character, and only a character's own client announces its statuses.` | A client announced a status on a character it does not own. No copy is shown. Throttled per sender, whatever the key. |
| `Ectype: refused character status '<key>' announcement from actor <a>: the template is not Presented on this client.` | The announcing client's template sets `Presented` and this one does not: the two run different versions of the mod. Throttled as above. |
| `Ectype: presenting character status '<key>' on <name> for <s> s.` (verbose) | A presentation copy started on this client. |
| `Ectype: character status '<key>' announcement from actor <a> ignored: that player has no character here.` and `... arrived after its end; ignored.` (verbose) | An announcement this client could not show: the character is not spawned here yet, or the status had already ended. |
| `Ectype: <name> died: ended <n> character status(es) and <m> presentation copy(ies).` (verbose) | A character's life state left alive, and this client ended what it ran on it. On the owning client the ended statuses also tell the peers' copies. |
| `Ectype: Player.State setter not found - character statuses are not ended on death (game update?).` and `Ectype: ending character statuses on death failed (reported once): <exception>` | The death hook is missing or threw. Statuses then run through death and respawn until they expire. |
| `Ectype: character status death hook failed: <exception>` | Installing the death hook threw at load. Statuses then run through death and respawn until they expire. |
| `Ectype: Apply('<key>') on <name> refused: the character is dead, and a status put on it now would outlive the respawn (logged once per status).` | `Apply` on a dead character. Nothing is applied while a character is dead; `Request` on this client's own dead character is done with `TargetDead`. |
| `Ectype: Remove('<key>') on <name> refused: that player's client owns the character's statuses, and only it can end one. Logged once per status; TryRemove returns the reason.` | `Remove` on another player's character. No removal travels on the network; only that player's client can end the status. Through `TryRemove` the line, without the last sentence, is logged only with `VerboseLogging`. |
| `Ectype: the game has no 'StaticPlatform', 'MovingPlatform' or 'SpaceObjects' layer; every character status that requires line of sight is refused until the framework is updated for this game version.` | A game update renamed the layers line of sight is cast against. Every request for a template with `RequiresLineOfSight` is refused `NoLineOfSight`. |
| `Ectype: character status '<key>' CreateVfx failed (suppressing further reports): <exception>`, `Ectype: character status '<key>' end announcement failed (reported once): <exception>` and `Ectype: character status '<key>' request callback threw: <exception>` | The template's visual factory threw on a presentation copy (the copy runs without a visual), announcing an early end threw (peers' copies run to the end they were told), or an `OnCompleted` callback threw. |
| `Ectype: handling character-status request failed: <exception>`, `Ectype: handling character-status announcement failed: <exception>` and `Ectype: handling character-status answer failed: <exception>` | A received character-status message threw before it was applied, shown or matched. |
| `Ectype: dev self-test: status coalescing passed - ten applications in one 150 ms window made one send carrying 10 applications; two lives of a status made two batches; a removal dropped only its own key; a new Tag started a new batch; the cap margin held; a copy created 10.8 s late paid no ticks; a removal covered applications started before it; the removal table held.` or `Ectype: dev self-test: status coalescing FAILED - <failures>.` (dev tools build only) | Logged at load. A `FAILED` line names what differed. |
| `Ectype: dev self-test: status parts passed - MasterOnly accepted the master and refused every other client on every side; untagged, tagged and part messages matched their op's layouts and crossed layouts were refused; a removal was remembered from the remover's time; a part status stacked to 2, moved its end only later, took the latest Tag, expired on the server clock and was removed with its Tag; three statuses ending together each ran their callback; the per-view cap and the index bound held.` or `Ectype: dev self-test: status parts FAILED - <failures>.` (dev tools build only) | Logged at load. A `FAILED` line names what differed. |
| `Ectype: dev self-test: status authority passed - a Hostile status from actor <a> on its own ship was refused twice with one log line, ApplyN 10 then 3 left 13 stacks, an Any status was removed by actor 9999 and a batch started before that removal was ignored, a removal stamped 1.5 s ago let a later application land, a re-application from OnInstanceRemoved stayed live and queued after a removal made here and one received, a received removal dropped the queued batch, a MasterOnly status from actor 9999 was refused with one log line, a part status carried Tag 11 through both callbacks; <notes>.` or `Ectype: dev self-test: status authority FAILED - <failures>.` (dev tools build only) | Logged once per launch, a few seconds after a character and its crew ship exist. `<notes>` say which actor's removal of a `Hostile` status was refused (this client's own when it is not the master, else actor 9999), whether the master's removal took, whether the case of the master applying with an NPC attacker ran (it needs this client to be the master and a hostile NPC in the sector), and whether a master application naming a vanished attacker landed (master only). The test drives the receive path with synthetic senders, so it also logs one `refused enemy status 'jack.voidcrew.ectype/dev.selftest-hostile' apply` warning, one `refused enemy status 'jack.voidcrew.ectype/dev.selftest-hostile' remove` warning and one `refused enemy status 'jack.voidcrew.ectype/dev.selftest-master' apply` warning, and registers six templates under `jack.voidcrew.ectype/dev.selftest-`. `<notes>` also say whether the master's tagged `MasterOnly` apply landed with Tag 5 (master) or a local `MasterOnly` `TryApply` was refused `NotMaster` (other clients). A `FAILED` line names each check that failed. |
| `Ectype: dev self-test: character status requests passed - the request, answer, announcement and end messages round-trip, every refusal reason fired on its own input, MasterOnly was judged by the actor before the requester's character and on a request to one's own character, requester limits replaced the constants and fell back on bad values, the rate buckets held with jitter and the per-requester cap, a completed handle ran its callback, each audience rule chose its viewers, and six bad templates were refused.` or `Ectype: dev self-test: character status requests FAILED - <failures>.` (dev tools build only) | Logged at load. A `FAILED` line names each case whose answer differed. The limit cases log one `MaxRangeFor returned NaN`, one `MaxMagnitudeFor returned 0`, one `MinIntervalFor returned -1` warning and one `MinIntervalFor threw` error, for `jack.voidcrew.ectype/dev.judge`; they are expected. |
| `Ectype: dev self-test: character status authority passed - actor 9999 was refused SenderMissing, a key without AcceptsRequests NotAccepted, another actor's request InvalidTarget, a request from actor <a> landed at the magnitude MaxMagnitudeFor allowed and ran OnRequestApplied, a third was RateLimited, a shorter request kept the end, a re-apply from OnRemoved started clean, the death hook is on the life-state setter and ended a status and a copy, a forged announcement was refused Authority, and a presentation copy changed no stat and ran no callback; <notes>.` or `Ectype: dev self-test: character status authority FAILED - <failures>.` (dev tools build only) | Logged once per launch, a few seconds after this client's character exists. `<notes>` say how far the accepted request moved `MotorAcceleration` (if it did not move, the stat checks are inconclusive) and whether `TryRemove` on another player's character ran (it needs a second player). The test drives the receive path with synthetic senders, so it also logs four `refused character status` request warnings and one `announcement` warning, and registers five templates under `jack.voidcrew.ectype/dev.selftest-char-`, which accept requests only from 0.01 m. A `FAILED` line names each check that failed. |

Enemy statuses replicate; late joiners do not receive statuses already running. A character
status lives on its character's own client; a late joiner receives no presentation copy of one
already running.

### Loot tables

| Line | Cause and fix |
| --- | --- |
| `Ectype: loot: a registration needs an item GUID and an anchor; ignored (<description>).` | `LootDrop.Item` or `IsAnchor` is missing. |
| `Ectype: loot: <owner> tried to register <guid>, which <owner> already registered; the first registration stands.` | Two registrations of one item GUID. |
| `Ectype: loot: anchor tag '<name>' did not resolve (<message>); it matches nothing.` | `AnyCarryableTagged` names a tag the game lacks. |
| `Ectype: loot: LootTable.ApplyLimiters not found (game update?); registered items will not drop.` | The patched method is gone. Registration succeeds and nothing drops. |
| `Ectype: loot: ApplyLimiters ran on '<name>', which is not a per-roll copy; nothing added, so no shipped table is ever written.` | The framework refuses to write a shipped table. Informational. |
| `Ectype: loot: <item> left out of <table>, which offers no <rarity> entry. Logged once per table.` | `RequireRarityInTable` is set and the table has no entry at the item's rarity. |
| `Ectype: loot: gate for <item> is now closed (roll on <table>).` | The `Gate` function returned false. Logged when the answer changes. A gate that throws is treated as closed (`gate for <item> threw; treated as closed`). |
| `Ectype: loot: anchor warm-up failed and is off for this session; rolls resolve their items as they meet them: <exception>` | The preload failed. Rolls still work and the first roll that meets an unloaded item stalls on its load. |

An item drops only into a table that holds an authored entry its anchor accepts. A registered
item that never drops usually has an anchor no table matches.

`Ectype: loot: <owner> <guid> (<rarity>) is published as a component, which never drops on its own; ignored.`
refuses a loot registration for a component, and
`Ectype: loot: <owner> <guid> (<rarity>) left out of rolls: <it is published as a component | its content entry is not available in this room>. Logged once.`
means the item's published entry kept it out of a roll.

### Content registry

Each line starts `Ectype: content: `. `<item>` is `<kind> <guid> from <owner>`. A refusal is logged once per owner, kind and GUID; publishing again returns the refused handle.

| Line | Cause and fix |
| --- | --- |
| `<item> '<name>' registered (<containers>; listed).` | Registered and listed. `component, not listed` for a component. |
| `refused <item>: carryable <guid> has no crafting data (ContentAssets.Crafting). The game's end-of-run alloy tally reads ...` | Set `ContentAssets.Crafting`. The `component carryable` form adds that a component is kept out of item lists, not out of the tally. |
| `refused <item>: weapon module <guid> has no crafting data (ContentAssets.Crafting). ...` | Set `ContentAssets.Crafting` to the weapon's inscription and recycle rules. |
| `refused <item>: GUID <guid> is already in the <container>, put there by something other than this publication. Publish registers every container itself; remove the mod's own registration.` | The mod, or another mod, registered the GUID in a container, or listed a def under it in the kind's authored list, before publishing. Delete that registration, or pick an unused GUID. |
| `refused <item>: GUID <guid> is already listed by another def in the container's authored list. Publish lists the item itself; remove the mod's own listing.` | Another def under the same GUID was listed while the publication was registering. Remove the mod's own append. |
| `refused <item>: <weapon module or module> <guid> is marked IsComponent, which only a carryable can be. ...` | Only a carryable can be a component. Clear `IsComponent`. |
| `refused <item>: component <guid> is already registered for loot, and a component never drops on its own. Remove its LootTables registration.` | Drop the `LootTables.Register` call for the component. |
| `refused <item>: GUID <guid> is already published by <owner> as <kind>.` | Two publications of one GUID with a different owner or kind. The first stands. |
| `refused <item>: a <kind>'s asset must be ...` and `ContentAssets.Asset is null.` | The asset is not what the kind takes: a `CompositeWeaponData`, a prefab with a `CellModule`, or a prefab with a `CarryableObject`. |
| `refused <item>: no owner; expected the registering plugin's BepInEx GUID.`, `refused <item>: owner '<o>' is not the GUID of a loaded BepInEx plugin; expected the registering plugin's BepInEx GUID.` and the other owner problems in [identifiers.md](identifiers.md), `the entry has no DisplayName.`, `the GUID is null.`, `no ModContentEntry.`, `no ContentAssets.`, `unknown content kind <n>.` | A required argument is missing. |
| `refused <item>: the framework is disabled ([General] Enabled = false).` and `the framework is inert this session (patching did not complete).` | Nothing is published in this session. See `FATAL` for the second. |
| `refused <item>: the game's carryable registration threw part-way, so a retry would collide with what it registered: <message>` | The game's own carryable registration failed. Report it with the log. |
| `refused <item>: Publish threw: <exception>` | Publish itself failed. Report it with the log. |
| `<item> attempt <n> failed at [<stage>]: <message>` | One attempt failed and is retried every 2 s. Logged on attempt 1 and every tenth. |
| `giving up on <item>. Last error: <exception>` | 200 attempts failed. The item is not registered this session. |
| `publication pass failed: <exception>` and `ModContent.Changed subscriber <type>.<method> threw: <exception>` | The driver pass, or a catalog's `Changed` handler, threw. Other publications and handlers still ran. |

The dev tools build also logs, at load, `Ectype: dev self-test: content registry passed (ordered insert over 4 publish orders, crafting-data and component refusals, TryGet/All/Changed).` or `Ectype: dev self-test: content registry FAILED: <failures>`, the second naming each check that differed.

### Timed stat contributions, ship surge, arrivals

| Line | Cause |
| --- | --- |
| `Ectype: timed stat '<key>' not started: it needs a key, a target, an amount function and a finite positive duration.` | An argument is missing or the duration is not positive and finite. |
| `Ectype: timed stat '<key>' names stat <name>, which <holder>'s collection tree does not register; it has no effect there.` | The stat is not in the target collection's tree. |
| `Ectype: ship speed surge not started (ship <name>, magnitude <m>, <d> s): it needs a ship, a magnitude above -1 other than 0, and a positive duration.` | An argument is out of range. A surge also refuses to start outside normal flight. |
| `Ectype: reading <State>.enterTimestamp failed; arrivals are stamped with this machine's clock: <message>` | The replicated exit timestamp could not be read. Arrival times on different machines can differ. |
| `Ectype: ShipArrivals.<event> subscriber <Type>.<method> threw: <exception>` | A subscriber threw. Each subscriber runs in its own `try` block, so the others still ran. |

### Lasting stat contributions

See [reference/stat-contributions.md](reference/stat-contributions.md).

| Line | Cause | Expect |
| --- | --- | --- |
| `Ectype: stat contribution '<id>' applied to <target>: <stat> <kind> <amount> (now <value>).` (the process's first at `[Info]` with ` Further applications log under [Debug] VerboseLogging.`, later ones verbose) | A contribution was applied to a target as it spawned, on `Register`, or on a `Refresh` where there was none. | Every client logs the same line for the same target. With Fleet's extra ships, one line per ship. |
| `Ectype: stat contribution '<id>' withdrawn from <target>.` (verbose) | `Amount` answered null on a refresh, the contribution was unregistered, or its target's session ended or the target was destroyed. |  |
| `Ectype: stat contribution '<id>' registered: <target> <stat> <kind>.` (verbose) | `Register` accepted it. |  |
| `Ectype: stat contribution '<id>' unregistered.` (verbose) | `Unregister` withdrew it everywhere. |  |
| `Ectype: stat contributions on <target> dropped (<reason>).` (verbose) | A target with contributions was destroyed (`target destroyed`: its stats are not touched) or belongs to a session that ended (`session ended`: every contribution is withdrawn). |  |
| `Ectype: stat contribution not registered: the contribution is null.` | `Register` got null. |  |
| `Ectype: stat contribution '<id>' refused: <problem>.` | The id is not `"<plugin GUID>/<name>"` with the GUID of a loaded plugin. `<problem>` is one of the identifier problems in [identifiers.md](identifiers.md). |  |
| `Ectype: stat contribution '<id>' not registered: that id is already registered; unregister it first.` | The id is live. A contribution is registered once; change what `Amount` reads and call `Refresh` instead. |  |
| `Ectype: stat contribution '<id>' not registered: it needs a stat and an Amount function.` | `Stat` is empty or `Amount` is null. |  |
| `Ectype: stat contribution '<id>' not registered: unknown target <n>.` and `... unknown kind <n>.` | An enum value outside `StatTarget` or `SessionStatModifierKind`. |  |
| `Ectype: stat contribution '<id>' refreshed but not registered.` | `Refresh` named an id that is not registered. Reported once per id. |  |
| `Ectype: stat contribution '<id>' names a stat that does not resolve; it contributes nothing: <message>` | `Stat` is not a vanilla `StatType` name, a framework stat, a declared `"<owner>/Name"` or an int id. Reported once. |  |
| `Ectype: stat contribution '<id>' names <stat>, which <type>'s own stat collection does not register as a float stat; it has no effect there.` | The stat lives on a child collection (a module), or the target type does not register it. Reported once per contribution and target type. |  |
| `Ectype: stat contribution '<id>' Amount threw on <target>; it contributes nothing there (reported once): <exception>` | The mod's `Amount` threw. That target gets no contribution; a later `Refresh` asks again. |  |
| `Ectype: stat contribution '<id>' Amount is not a finite number on <target>; it contributes nothing there (reported once).` | `Amount` answered NaN or infinity. |  |
| `Ectype: stat contribution '<id>' is a factor and Amount answered <f>; a factor is above 0, so it contributes nothing there (reported once).` | A factor of 0 or less. Answer null for no contribution. |  |
| `Ectype: stat contribution '<id>': updating a copy threw; the copy is no longer followed: <message>` (verbose) | A copy of the modifier could not be updated, usually because the stat it was added to went away. |  |
| `Ectype: stat contribution copy check on recalculation failed (reported once): <exception>` | The check that finds copies of a lasting modifier as their stat recalculates threw. Copies may then keep their amount after the contribution is withdrawn. |  |
| `Ectype: registering stat contribution '<id>' failed: <exception>`, `Ectype: refreshing stat contribution '<id>' failed: <exception>`, `Ectype: unregistering stat contribution '<id>' failed: <exception>`, `Ectype: applying stat contribution '<id>' to <target> failed: <exception>`, `Ectype: withdrawing stat contribution '<id>' from <target> failed: <exception>` | An unexpected failure in that step. The other targets and contributions carry on. |  |
| `Ectype: stat contributions on <target> could not notify the character's components after its Start: <exception>` | A handler on a contributed stat's change event threw when the framework raised it one frame after the character's `Start`. The character's health or oxygen may keep the prefab maximum. |  |
| `Ectype: stat contributions on a spawning ship failed: <exception>` and `Ectype: stat contributions on a spawning character failed: <exception>` | The spawn hook threw. That target has none of its contributions; a `Refresh` does not reach it, because it was never recorded. |  |
| `Ectype: dev self-test: stat contributions passed (validation; once per target; kinds; null withdraws; Refresh; copies inert after Unregister; copied stat; after Start; Unregister everywhere).` (dev tools build only) | Registration refusals, the once-per-target rule, the kinds, withdrawal by null, in-place refresh, a deep copy following the original and reading 0 after `Unregister`, a deep-copied stat keeping its cached value until marked dirty, the after-Start change event raised once a frame after `Start`, and withdrawal from every target came out as documented. The self-test also logs one `stat contribution 'com.example.notloaded/x' refused` error, its refusal case. A `FAILED` line names each wrong value. | Logged once per launch, at load, with one `applied to dev target` line. |

### Interaction gate

| Line | Meaning |
| --- | --- |
| `Ectype: interaction gate '<id>' registered (<n> gate[s]).` and `Ectype: interaction gate '<id>' unregistered (<n> left).` | A gate was added or removed. |
| `Ectype: interaction gate '<id>' is already registered; unregister it first. This registration is ignored.` | `Register` with a taken id returned false. Two mods chose the same id, or one registered twice. |
| `Ectype: interaction gate: Register needs an id and a gate; ignored.` | An empty id or a null gate. |
| `Ectype: interaction gate '<id>' threw and counts as allowing (logged once per gate): <exception>` | The gate threw. It is still asked on every interaction; later throws are silent and allow. |
| `Ectype: interaction gate '<id>' refused <Kind> <object> by player <n> (Owner)[: <reason>] (further refusals of this kind to this player are logged in verbose mode only).` | The part owner's game dropped a request, or the owner of an object refused a change of its owner and handed the object back. Logged once per gate, player and kind. With no matching client-side line on that player's game, the player's game did not run the gate: install the gating mod on every client. |
| `Ectype: interaction gate '<id>' refused <Kind> <object> by player <n> (<Client or Owner>)[: <reason>].` (verbose) | A client-side refusal, logged when it differs from the last one logged (so looking at a refused part logs it once), and each repeated owner-side one. |
| `Ectype: interaction gate: <n> of <m> hooks patched; the Photon hooks wait for the game to load.` | At load. Fewer than all means a line below names each missing hook. |
| `Ectype: interaction gate: <n> of <m> Photon hooks patched after the game loaded.` | Once per launch, once a gate is registered and Photon's client is idle (in the lobby, a few seconds after the intro): the ownership event hook. Before it, ownership changes are not judged. With no gate ever registered the line never appears. The senders of power, panel, synced-switch and socket requests come from the `Ectype: RPC context:` line below. |
| `Ectype: RPC context: <n> of 2 Photon hooks patched after the game loaded.` | Once per launch, once a mod called `RpcContext.Enable()`, a gate was registered or a mod read `RpcContext`, and Photon's client is idle (in the lobby, a few seconds after the intro). Before it, `RpcContext` reports no sender, and owner-side power, panel, synced-switch and socket checks let everything through. With nothing asking, the line never appears. |
| `Ectype: RPC context: <Type>.<method> not found (Photon update?); <what is left unknown>.` and `Ectype: RPC context: <Type>.<method> could not be patched; <what is left unknown>: <message>` | One of the two hooks is missing: `ExecuteRpc` (RPC senders) or `OnEvent` (event senders). The other works. |
| `Ectype: RPC context: read before RpcContext.Enable() was called; the hooks go on once the game has loaded, and a message dispatched before then has no sender.` | A mod read `RpcContext` without enabling it. Its checks see no sender until the hooks are in. Call `RpcContext.Enable()` from the plugin's `Awake`. |
| `Ectype: RPC context: <hook> hook failed (logged once); that message has no sender: <exception>` | Recording a message threw. The message is dispatched as usual; a check reading its sender sees none. |
| `Ectype: interaction gate: <Type>.<method> not found (game update?); <what is left unchecked>.`, the same with `(Photon update?)`, and `Ectype: interaction gate: <Type>.<method> could not be patched; <what is left unchecked>: <message>` | One chokepoint is missing; the others work. |
| `Ectype: interaction gate: <Type>.<member> not found (game update?).` and `Ectype: interaction gate: <Type>.<method> not usable (game update?); <consequence>.` | A classifier registration seam is missing. Those controls classify by their type and parents alone, so some show a prompt and are refused only on use. |
| `Ectype: interaction gate: <hook> hook failed (logged once): <exception>` | A hook threw and let the interaction through. |
| `Ectype: interaction gate: the quick-warning channel failed (logged once); warnings are not shown: <message>` | Refusals still refuse; the player sees no text. |
| `Ectype: interaction gate: the ownership failure listener could not be added; a grab that loses a race stays locked as in the game: <message>` | Refusals still work; only the race settle is missing. |
| `Ectype: interaction gate patches failed: <exception>` | Installing the gate threw; no chokepoint is checked this session. |
| `Ectype: interaction gate classifier patches failed: <exception>` | Installing the classifier's hooks threw. The chokepoints are still patched, and use still refuses, but a door's or an airlock's clickers can reach gates as `Other`, and a refused seat, terminal or repair still shows its prompt. |
| `Ectype: dev self-test: interaction gate passed (throttle, evaluation order, classifier)[; not run: <probes>].` or `... FAILED: <failures>` (dev tools build only) | At load: the warning throttle on a test clock, registration order, null and silent answers, unregistering, and the classifier on game components added to an inactive object, including a switch outside any module reading `OtherPowerSwitch` twice without being cached, `RpcContext`'s absent-sender test and its finalizer restore, each power component, value-holding switch and module power switch reading its split kind, the coarse helpers covering exactly the split kinds, and an item, a socket and a switch reaching gates as one component with one kind from every entry. `not run` names a probe whose component could not be added. |
| `Ectype: dev check: a refused pick-up left the carry interaction unlocked.` or `Ectype: dev check: FAILED - the carry interaction is still locked 0.5 s after a refused pick-up (or a new pick-up started within that time).` (dev tools build only) | Half a second after the local player's pick-up was refused. A `FAILED` line with no second click means the player cannot carry until that item's owner next changes. |
| `Ectype: dev check: the refused pick-up check could not run: <message>` (dev tools build only) | The carry ability or its lock field was not found. |

### Session data and host-synced settings

`<id>` is the first 8 characters of a session id.

| Line | Cause and fix |
| --- | --- |
| `Ectype: session data: patched.` | The hooks are in. Logged once at start-up. |
| `Ectype: session data patches failed: <exception>` | Installing the session-data hooks threw at load. When it threw before the session hooks were in, each `Register` logs the `not registered` line below and no host value reaches this client. |
| `Ectype: session data: GameSession.AsJObject / FromJObject or GameSessionManager.PrepareNextSession not found (game update?); session data and host values follow each client's own config.` | A game update renamed a hook. |
| `Ectype: session data: PhotonService.OnEvent(EventData) not found (game update?); the session data's sender is not checked.` | The envelope's stamp is still checked against the master on receipt. |
| `Ectype: session data: GameSession.GetPreservedState not found (game update?); a saved run's sidecar is written at mission start instead, under the id the session started with.` | The sidecar holds the values the mission started with. A run saved by a host who took over mid-run loses its values on resume, because its save carries another id. |
| `Ectype: session data: Register('<key>') refused: <problem>.` | The key is empty, longer than 128 characters, holds a control character or is already registered; no producer was given; or `T` does not survive JSON. |
| `Ectype: session data: '<key>' not registered: the session-data patches are not applied this session, so no host value reaches this client.` | The framework is inert or a hook is missing. `HostValue` then follows the local config. |
| `Ectype: session data: sending <n> key(s) with <hub\|mission> session <id> (<bytes> bytes[, <k> restored from the saved run]).` | Host: the values that go out with this session. |
| `Ectype: session data: received <n> key(s) from the host (actor <a>[, from the room cache]) with <hub\|mission> session <id>.` | Client: a session carrying values arrived. A late joiner's comes from the room cache. |
| `Ectype: session data: applied <n> key(s) locally.` | Verbose. The values became current at this machine's session start. |
| `Ectype: session data: key '<key>' is <n> bytes, over its <cap>-byte cap; left out of this session.` | Host: the value is too big. Shrink it or raise `MaxBytes`. |
| `Ectype: session data: key '<key>' (<n> bytes, the largest) would bring the envelope to <total> bytes, over the 16384-byte cap; left out of this session.` | Host: the keys together are too big; the largest goes first. |
| `Ectype: session data: producing key '<key>' threw; left out of this session: <exception>` | Host: the producer threw. |
| `Ectype: session data: applying key '<key>' threw: <exception>` | Any machine: the `apply` callback threw. Other keys still applied. |
| `Ectype: SessionData.Changed subscriber <Type>.<method> threw: <exception>` | A `Changed` subscriber threw. The others still ran. |
| `Ectype: session data: key '<key>' from the host does not read as <Type> within <cap> bytes; this client keeps no value for it.` | The host sent a value of another shape, usually another version of the mod. Logged once per key. |
| `Ectype: session data: ignored the host's envelope: <problem>.` | The envelope is over 16384 bytes, not an object, or in a format this framework does not read. |
| `Ectype: session data: ignored the session data <live from actor <s>\|from the room cache>: <why> (master is actor <m>).` | The envelope's sender or stamp is not the host (see "Who may send it"). The game still loads that session; the framework keeps no values from it. |
| `Ectype: session data: reading the envelope from the session JSON failed: <exception>` | Reading threw. The session gets no values. |
| `Ectype: session data: adding the envelope to the session JSON failed: <exception>` | Host: writing the envelope threw. Clients get no values for this session. |
| `Ectype: session data: activating the session's values failed: <exception>` | Capturing or applying at the session start threw. |
| `Ectype: session data: a session-start handler threw: <exception>` | A framework feature's own reaction to the new session threw. The session's values are still current; the other handlers still ran. |
| `Ectype: session data: this run is saved under session <id>, not <id> (the host changed); its sidecar follows the saved id.` | Logged once per saved id, on a host who took over mid-run. |
| `Ectype: session data: the saved run's value for key '<key>' does not read as <Type>; a fresh value is sent.` | Host, on resume: the sidecar holds a value of another shape, usually from another version of the mod. |
| `Ectype: session data: saved-run sidecar for session <id> unreadable; values are produced fresh: <message>` | The sidecar exists and could not be read. |
| `Ectype: session data: saved-run sidecar write failed (<path>): <message>` | The config folder is not writable. A resumed run then gets fresh values. |
| `Ectype: session data: refreshing the saved-run sidecar failed: <exception>` | Writing the sidecar at a save threw. |
| `Ectype: session data: pruning saved-run sidecars failed: <message>` | Old sidecars stay until the next write. |
| `Ectype: session data: saved-run sidecar written for session <id>.` and `Ectype: session data: pruned <n> old saved-run sidecar(s).` | Verbose. |
| `Ectype: host value '<key>' refused: <problem>; it follows the local config only.` | `T` is not a bool, number, enum or string. |
| `Ectype: host value '<key>' is already bound to another config entry; this one follows the local config only.` | Two `HostValue` calls named one key for different entries. Give one an explicit key. |
| `Ectype: host value '<key>' could not be serialised; not published in the hub: <message>` | Host: the config value did not convert to JSON. |
| `Ectype: host value '<key>' is over the 4096-byte cap; not published in the hub.` | Host: the value is too big for the room property. Clients read it from the next session's data. |
| `Ectype: host value '<key>' (<n> bytes, the largest) left out of the hub room property: it would bring it to <total> bytes, over the 16384-byte cap.` | Host: the values together are too big. |
| `Ectype: host value '<key>': the host's room value does not read as <Type>: <message>` | The host runs another version of the mod. |
| `Ectype: host value '<key>' Changed subscriber <Type>.<method> threw: <exception>` | A `HostValue.Changed` subscriber threw. The others still ran. |
| `Ectype: host values: ignored a room-property write from actor <a>, who is not the master client (<m>).` | Client: another player wrote the host's room property. Logged once per writer. |
| `Ectype: host values: actor <a> wrote the room property; republishing the host's values.` | Host: the same event, seen from the host. |
| `Ectype: host values: update failed (reported once): <exception>` and `Ectype: host value writer check failed (reported once): <exception>` | The hub channel threw. Host values then follow the last accepted values or the local config. |
| `Ectype: host values published to the room[ (the room held another value)].` | Verbose. The host wrote its values. |
| `Ectype: host values: room property not used (<reason>).` | Verbose. The property was absent, stamped by another actor, over the cap, not JSON or not an object. |
| `Ectype: host room value '<key>' refused: <problem>; it keeps its default on this client.` | The key is empty, too long, holds a control character, does not follow the [identifier rule](identifiers.md) or is already registered; `T` does not survive JSON; or the default is over the cap. |
| `Ectype: host room value '<key>' not registered: the framework is inert this session; it keeps its default.` | Patching failed at load, or the framework is disabled. |
| `Ectype: host room value '<key>' not written: <problem>.` | Host: the value is over its cap, could not be serialised, or does not read back as `T`. `Set` returned false. Logged once per key and problem. |
| `Ectype: host room value '<key>' not written: it would bring the host room values to <n> bytes, over the 16384-byte cap.` | Host: the values together are too big. `Set` returned false. |
| `Ectype: host room value '<key>': the room's value does not read as <Type> within <cap> bytes (<problem>); this client keeps the value it had.` | The host runs another version of the mod, or a value in the room is not JSON text. Logged once per key per room. |
| `Ectype: host room value '<key>' Changed subscriber <Type>.<method> threw: <exception>` | A `Changed` subscriber threw. The others still ran. |
| `Ectype: host room values: ignored a write of <keys> from actor <a>, who is not the master client (<m>).` | Client: another player wrote a host room value. Logged once per writer per room. |
| `Ectype: host room values: actor <a> wrote <keys>; the host puts its own back.` | Host: the same write, seen from the host. |
| `Ectype: host room values: this player hosts the room now and keeps the <n> value(s) it held; <k> differed in the room and are put back (<keys>).` | New host: the room held values the previous host had not put back. |
| `Ectype: host room values: this player hosts the room now and keeps the <n> value(s) it held.` | Verbose. New host, or the player who created the room. |
| `Ectype: host room values: this player hosts the room now and leaves <n> value(s) it could not read as the room holds them (<keys>).` | New host: the room's values come from a version of the mod it does not run, or are not JSON text. It writes them when it sets them. |
| `Ectype: host room values: the master client moved from actor <a> to actor <b> while <a> is still in the room; clients now take host room values written by <b>.` | A player asked Photon for the master role. The game does not; a mod or a modified client did. |
| `Ectype: host room values: the room update of <keys> was not sent (<reason>); the host sends it again at the next frame.` | Host: `SetCustomProperties` returned false or threw, usually while the connection drops. Logged once per room. |
| `Ectype: host room values: wrote <n> value(s) in one room update (<keys>).` | Verbose. The host's batch for this frame. |
| `Ectype: host room values: the room callbacks could not be added; joins and host changes are noticed at the next frame: <message>` | Photon refused the callback target. Values still follow the room a frame later. |
| `Ectype: host room values: update failed (reported once): <exception>` and `Ectype: host room values: reading a room update failed (reported once): <exception>` | The channel threw. Values keep what they held. |
| `Ectype: dev self-test: session data passed (round trip through GameSession.AsJObject/FromJObject, 5 keys, <n> bytes; size caps; writer rule; sidecar write/read/prune; host-value stamp; type checks; exact text; host room values).` or `Ectype: dev self-test: session data FAILED: <failures>` (dev tools build only) | The envelope survives the game's own session serialisation, the caps refuse by key name, the writer rule decides as documented, sidecars write, replace, read and prune, the type checks refuse what JSON cannot carry, and the host room values refuse, batch, resend, throttle put-backs, record provenance, adopt and release the host role as documented. A `FAILED` line names each difference. Logged once, on the first frame. |

A client that keeps its own config for a `HostValue` (`IsFromHost` false) in the hub has no
valid room property from the current master; in a mission, the session it is in carries no
value for the key, usually because the host does not run the mod.
[reference/session-data.md](reference/session-data.md) has the precedence and the writer rules.

A `HostRoomValue` whose `HasValue` stays false on a client was never set by the current room's
host, or the host runs a version of the mod that does not register the key. One whose `Set`
returns false is on a client or outside a room (`CanSet` false), or was refused at registration.
[reference/host-room-values.md](reference/host-room-values.md) has the writer rule and the caps.

### Mod-declared stats and session stats

| Line | Cause and fix |
| --- | --- |
| `Ectype: mod stats: <n> declared in <m> file(s): <owner/name>=<id> (<collection>), ...` | The stats files were read and these stats registered. A reader computing the id by formula gets the same numbers. |
| `Ectype: mod stats: none declared (<m> file(s) read).` | Stats files were found and none of their stats registered. The errors above say why. With `VerboseLogging` the line also appears with 0 files. |
| `Ectype: mod stats: <declarer> rejected: <problem>.` | The whole file was refused and every other file still registers: not JSON, not an object, no `owner`, an owner that is not a plugin GUID (`owner '<o>' is not a BepInEx plugin GUID (letters, digits, '.', '_' and '-' only); expected the registering plugin's BepInEx GUID`), a reserved owner (`ectype`, `framework`), an owner that is not one of the file's own plugins (`owner '<o>' is not the GUID of a plugin <its assembly declares\|in its folder>; expected '<guid>'`, or `expected one of '<guid>', ...` when the assembly or folder holds several: set the owner to the GUID it names), an owner that is a role's id (`owner '<o>' is the role id of '<role>' (<assembly>); a role's stats come from its manifest's customStats`: move the stats into that manifest's `customStats`, or pick another owner), a `default` no float can hold (`stat #<i> ('<name>'): "default" <n> is not a number a float can hold`), no `stats` array or more than 256 entries, larger than 65536 bytes, or unreadable. `<declarer>` is `<assembly> resource <name>` or the file's path under `plugins/`. |
| `Ectype: mod stats: <declarer> stat #<i> ('<name>') skipped: <problem>.` | One stat was refused and the rest of the file stands: a bad name, a `kind` other than `field` or `factor`, a field with no `default`, a non-number `default`, a factor whose `default` is not exactly 1, a `collection` other than `session`, `ship` or `character`, a `displayType` other than `value` or `percentage`, a non-string `display`, `tooltip`, `iconFrom` or `displayType`, or a non-boolean `lowerIsBetter`. |
| `Ectype: mod stats: <declarer> declares '<owner/name>' (id <id>), already declared as '<owner/name>' (id <id>) by <declarer>; the later declaration is skipped.` | Two declarations of one id, or of one name in different capitals. An embedded declaration wins over a loose one, then the smaller assembly name, then the resource or file name, so every machine keeps the same one. A mod that ships its file both ways declares every stat twice: ship one copy. |
| `Ectype: mod stats: '<owner/name>' from <declarer> skipped: the session collection holds at most 128 stats.` | More session stats are declared than the session data can carry. Declare fewer. |
| `Ectype: mod stats: <declarer>: unknown key '<key>' ignored.` and `Ectype: mod stats: <declarer> stat #<i> ('<name>'): unknown key '<key>' ignored.` | A key the framework does not read, often a misspelling. |
| `Ectype: mod stats: registering '<owner/name>' from <declarer> failed, skipped: <message>.` | The game's stat table refused the id: a framework stat already holds it. |
| `Ectype: mod stats: role discovery failed: <exception>` | Role manifests could not be read before the stats files, so an owner that is a role's id is not caught. The role pass logs its own errors. |
| `Ectype: '<role>' perk '<key>' level <n> effect skipped: '<stat>' is a session stat, which no perk target reaches; session stats take contributions only through SessionStats.Contribute on the host` | A manifest effect names `HostileSpawnScale` or a stats file's `session` stat. Contribute from `SessionStats.Opening` on the host instead. |
| `Ectype: mod stats: '<owner/name>' iconFrom '<name>' gave no icon: <message>.` | `iconFrom` names no vanilla or framework stat. The tooltip shows no icon. |
| `Ectype: mod stats: <character\|ship\|session> surface installed on <type> (<owner/name>=<base>, ...).` | The first collection of that kind received its stats. Logged once per kind. |
| `Ectype: mod stats: registering <character\|ship\|session> stats onto <type> failed - readers get the declared defaults: <exception>` | Registering into one collection threw. That object's readers fall back to their constants. |
| `Ectype: mod stats: '<name>' names no stat (expected "owner/Name" or a framework stat name); it reads 0.` | `ModStats.Get` or `TryGet` was given a name that is neither. Logged once per name. |
| `Ectype: mod stats: discovery failed: <exception>` | Reading the stats files threw. No mod-declared stat is registered this launch; the framework's own are. |
| `Ectype: session stats: opened for session <id> as host (<name>=<value>, ...).` | Host: the session's collection, with the values published to every client. |
| `Ectype: session stats: opened for session <id> with the host's values (<name>=<value>, ...).` | Client: the host's values arrived and the collection holds them exactly. Compare with the host's line. |
| `Ectype: session stats: opened for session <id> at the declared defaults (<name>=<value>, ...).` | The session carried no session stats. One of the two lines below says why. |
| `Ectype: session stats: session <id> carried no session stats; every session stat reads its declared default.` | Client: the host's session data had no `framework/sessionStats` key. |
| `Ectype: session stats: session <id> was sent without its session stats; clients read the declared defaults.` | Host: the values were produced and the session data left them out; an error from session data above names the cause. The host keeps its own values. |
| `Ectype: session stats: <name> changed after the session started; clients keep the session-start value until the next session.` | Host: a contribution outside `SessionStats.Opening`. Contribute from `Opening` for the value to reach clients. Logged once per stat per session. |
| `Ectype: session stats: a contribution on a client was refused; only the host contributes, and clients receive the host's values.` | `SessionStats.Contribute` ran on a client. Gate the call on the master client. Logged once. |
| `Ectype: session stats: a contribution with no session open was refused; contribute from SessionStats.Opening.` | `Contribute` ran outside a session. Logged once. |
| `Ectype: session stats: stat <name> is not a session stat; the contribution was refused.` | The id is not registered in the session collection: a character or ship stat, or a stat whose stats file was refused. |
| `Ectype: SessionStats.Opening subscriber <type>.<method> threw: <exception>` | A mod's `Opening` handler threw. Its contributions up to the throw stand; the other subscribers ran. |
| `Ectype: session stats: inert this session (session data unavailable); every session stat reads its declared default.` | The session data hooks are not applied; see the session data lines above. |
| `Ectype: session stats install failed: <exception>` | The session collection could not be set up. Every session stat reads its declared default. |
| `Ectype: session stats: removing a modifier at session end threw: <message>` | A modifier's own cleanup threw as its session ended. The collection is dropped anyway. |
| `Ectype: session stats: closed for session <id>.` (verbose) | The session ended or the client left the room. |
| `Ectype: dev self-test: mod stats passed (id formula; data file parse, duplicate, charset and number checks; duplicate order; session collection contribute, publish, rebuild and dispose; Opening).` and `Ectype: dev self-test: generic framework stats passed (5 at their documented ids; session stats refused in manifests).`, or `Ectype: dev self-test: mod stats FAILED: <failures>` and `Ectype: dev self-test: generic framework stats FAILED: <failures>` (dev tools build only) | The id of `fleet/HackSeconds` is 714605015; a good file reads back; duplicates, bad names, trailing newlines, role owners, wrong value types and a default no float holds are refused without throwing; duplicates resolve by name, embedded first, then assembly name; a client collection rebuilt from the host's values reads exactly the same numbers; inside `Opening` the collection is the new one; the five generic factors sit at their documented ids, and a manifest effect on `HostileSpawnScale` is refused. A `FAILED` line names each difference. |

[reference/mod-stats.md](reference/mod-stats.md) has the file format, the id formula and the
session collection's lifecycle.

### Session-stat mutators

| Line | Cause and fix |
| --- | --- |
| `Ectype: mutators: '<owner>/<key>' refused: <reason>.` | A mutator was refused, from `SessionStatMutators.Register` or a role manifest's `mutators` block (owner is the `roleId`). The reason is one of: `no spec`; an owner that fails the [identifier rule](identifiers.md) (`no owner`, `owner '<o>' is not the GUID of a loaded BepInEx plugin`, `owner '<o>' is not a BepInEx plugin GUID ...`, `owner '<o>' is reserved for the framework`, each ending `; expected the registering plugin's BepInEx GUID`; a manifest's own `roleId` passes); `the key '<key>' must be letters, digits, '_', '.' and '-', starting with a letter or digit, at most 64 characters`; `the guid '<g>' is not 32 hex digits (dashes allowed)`; `no display name`; `the iconDonor '<g>' is not 32 hex digits (dashes allowed)`; `no effects`; `<n> effects, more than the 16 a mutator carries`; `effect #<i>: null`, `no stat`, `unknown kind <n>`, `the amount is not a finite number` or `a factor is above 0 (1 changes nothing; <amount> was given)`; in a manifest also `null mutator entry`, `effect #<i>: unknown kind '<kind>' (flat, percent or factor)` and `effect #<i>: no amount`; `GUID <guid> is already registered by '<owner>/<key>'`; `the framework is disabled ([General] Enabled = false)`; `the framework is inert this session (patching did not complete)`; `Register threw: <exception>`. Once the stats files are read: `stat '<stat>' is not declared (name a stats file's stat as "owner/Name")` and `stat '<stat>' is a <character\|ship\|perk-target> stat; a mutator contributes to session stats only`. A mutator in a manifest is refused alone; the role still registers. Registering the same owner and key again returns the same refusal without another line. |
| `Ectype: mutators: '<owner>/<key>' refused: GUID <guid> is already in the runtime-asset register, put there by something other than this registration.`, `Ectype: mutators: '<owner>/<key>' refused: GUID <guid> is already in the mutator container, put there by something other than this registration.` and `Ectype: mutators: '<owner>/<key>' refused: GUID <guid> is already in the unlock container, put there by something other than this registration.` | The GUID belongs to something else: a vanilla mutator or unlock, another mod's mutator, or any asset another mod registered at runtime, often through an explicit `guid` copied from it. Nothing was written, and the other holder keeps its entry. Give the mutator another key, or remove the explicit `guid`. |
| `Ectype: mutators: '<owner>/<key>' refused: attempt 200 failed at [<stage>]: <message>.` | Registration failed 200 times and was given up. The stage and message of the last attempt say where. The mutator's own entries are taken out of the game's tables, so the menu does not list it and hosted rooms do not require it. |
| `Ectype: mutators: '<name>' could not be taken out of <tables> after it was refused (game update?); its entry stays there.` | A refused mutator's entries could not be removed from the named tables (`the runtime-asset register`, `the mutator container`, `the unlock container`), because a game update renamed a private lookup the removal reaches by name. The menu may still list the mutator. Report it with the log. |
| `Ectype: mutators: role '<roleId>' failed to register; its <n> mutator(s) are not registered.` and `Ectype: mutators: role '<roleId>' is suppressed by another role; its <n> mutator(s) are not registered.` | A role manifest's `mutators` register only once the role has registered and is not suppressed. Fix the role's registration error above, or remove it from the other role's `suppressRoles`. |
| `Ectype: mutators: '<name>' registration attempt <n> failed at [<stage>]: <message> (retrying; repeats of this message are not logged).` | One attempt threw, for example `verification failed: <problem>`. It is retried on the next registration pass. |
| `Ectype: mutators: '<name>' registered (<guid>, effect Required): <stat> <amount>, ...` | The mutator is in the Mutators menu. Amounts read `+2` (flat), `+25%` (percent) or `x1.5` (factor). A build made with `-p:NoProgressionFlag=true` prints `effect None`. |
| `Ectype: mutators: '<name>' names iconDonor <guid>, which resolves to no mutator icon; the placeholder is used.` and `Ectype: mutators: '<name>' iconDonor lookup failed (<message>).` | The donor GUID is not a registered mutator, or has no icon. The card shows the framework placeholder. |
| `Ectype: mutators: '<name>' no longer verifies (<problem>); re-registering.` | The game rebuilt a container and dropped the registration. The framework registers it again at once; repeated lines mean something keeps rebuilding it. |
| `Ectype: mutators: <name>, ... contributed <n> modifier(s) to the session stats.` | Host, at session start: these mutators are about to be activated and their effects are in the values published to every client. Compare with the `session stats: opened` line that follows. |
| `Ectype: mutators: '<name>' was activated after the session stats were published; its effects reach the host only, until the next session.` | Host: the game activated a session-stat mutator the session start did not predict, such as one a mod added with `AddMutator` mid-session. Clients keep the published values. |
| `Ectype: mutators: '<name>' contributed to the published session stats, but the game did not activate it; every client reads its effects this session anyway.` | Host: the prediction and the game's activation disagree. Another mod changed the starting list or the quest between the session start and the activation, or a mutator ahead of it threw while activating. Report it with the log. |
| `Ectype: mutators: the session's quest asset did not resolve (<message>); a quest's forced mutators are not read this session.` | Host: the session's quest reference threw. A forced session-stat mutator contributes late, on the host only. |
| `Ectype: mutators: '<name>' is still missing from this client's shared mutator unlocks after <n> attempts (<why>); it may show locked in the Mutators menu.` | The framework could not add the mutator to this player's shared unlocks. An attempt is a write whose index had not read back 5 seconds later; `<why>` is `the property write was not sent` or `the write threw: <message>` when the write itself failed, and absent when writes went out and did not stick. The row is greyed out on this machine unless another player in the room publishes it. A game restart usually fixes it. |
| `Ectype: mutators: '<name>' sits at index <i> of the mutator list, past the 255 the game's shared unlocks can name; it shows locked in the Mutators menu.` | More than 256 mutators are registered. The game's shared unlocks hold a byte per mutator. |
| `Ectype: mutators: GameSessionManager.PrepareNextSession not found (game update?); a dropped mutator registration is repaired by the 10-second check only.`, `Ectype: mutators: GameSession.InitStartingMutators not found (game update?); the activated mutators are not checked against the published session stats.` and `Ectype: mutators: UnlockContainer.IsUnlocked(GUIDUnion) not found (game update?); framework mutators read as locked in the Mutators menu.` | A game method the hooks need is missing. The rest of the feature runs. |
| `Ectype: mutator patches failed: <exception>`, `Ectype: mutators: registration pass failed: <exception>`, `Ectype: mutators: re-verifying at session start threw: <message>`, `Ectype: mutators: contributing on activation threw: <exception>` and `Ectype: mutators: checking the activated mutators threw: <message>` | A framework step threw. Report it with the log. |
| `Ectype: dev self-test: session-stat mutators passed (GUID vector; spec validation; kinds; manifest form; activation prediction; contribution inside the opening, before capture).` and `Ectype: dev self-test: session-stat mutator stats passed (a session stat resolves; a character stat and an undeclared stat are refused).`, or `Ectype: dev self-test: session-stat mutators FAILED: <failures>` and `Ectype: dev self-test: session-stat mutator stats FAILED: <failures>` (dev tools build only) | `fleet/pilgrimage` derives `2bfef27d74e984361edac3fedcd19523`; bad specs are refused with their reasons; flat, percent and factor map to the game's modifier types; a manifest entry parses; the predicted set follows the game's rules for the hub, a mission and a quest whitelist; a synthetic active mutator's effects are in the values the opening publishes; a session stat resolves and a character stat does not. A `FAILED` line names each difference. |

### Field-backed stats

| Line | Meaning |
| --- | --- |
| `Ectype: wiring <label> as a stat failed - the field keeps its authored number: <exception>` | The stat could not be attached. Perks that name it do nothing. |
| `Ectype: ChannelGrapplingHook.<name> not found (game update?) - that grapple stat is registered nowhere and perks written against it do nothing.` | A field the framework wraps no longer exists. |
| `Ectype: BuildProcess.StateTimer is not reachable - SystemModuleConstructionSpeed is inert: <exception>` | The module install-speed stat has no effect. |
| `Ectype: applying SystemModuleConstructionSpeed failed (suppressing further reports): <exception>` | Advancing a build process threw. Reported once per session, since it runs every frame for every process. That process keeps the game's own speed. |
