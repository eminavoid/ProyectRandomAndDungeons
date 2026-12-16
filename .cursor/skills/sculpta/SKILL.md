---
name: sculpta
description: Sculpts organic, rig-ready creatures and characters as sculpta scripts and exports a skinned GLB into this Unity project. Use when the user asks for a monster, creature, character, animal, or soft prop mesh. Hard-surface dungeon kits (walls, doors, traps, chests) are out of scope. Do not install Rust or cargo unless the user asked.
---

# sculpta in this project

sculpta (github.com/klmz/sculpta) turns a script of bone chains, clay blends, and sculpt strokes into a watertight skinned mesh. It is for living or soft things. Dungeon architecture is not a sculpta job.

## Prerequisite

This machine has no Rust toolchain and no `sculpta` / `sculpta-mcp` binary. `.cursor/mcp.json` does not register sculpta.

If `sculpta` is missing, stop and tell the user. Do not run `rustup` or `cargo install` unless they asked in this conversation. When they do, the install is:

```powershell
cargo install --git https://github.com/klmz/sculpta sculpta-cli
cargo install --git https://github.com/klmz/sculpta sculpta-mcp
```

Then register MCP only after `sculpta-mcp` is on PATH. Until then, do not add a broken server entry.

Tools, once installed: `sculpta_spec`, `sculpta_eval`, `sculpta_export`. With a shell and no MCP, use `sculpta spec` and `sculpta eval`. Read the language reference once per chat; this skill is the workflow, not the language.

## Unity handoff

- Script: `Assets/_Project/Art/Creatures/Source/<name>.sculpta`
- Mesh: `Assets/_Project/Art/Creatures/<name>.glb`
- Import through Unity CLI (`unity-cli` and `unity-pipeline`). Do not hand-write `.meta`.
- The active pipeline is URP. HDRP is deprecated in Unity 7 and is not used here. After import, assign URP Lit. Do not create HDRP shaders.
- Script space is Z-up, ground at z = 0, facing +X, left is +Y, metres. Exported GLB is Y-up for engines. Check orientation in the Editor before calling it done.

## Loop

1. Assume style and size when the user did not specify, and say what you assumed. A humanoid is about 1.8 m tall.
2. Write the whole script every pass. Comment each section. Never send a diff as the source of truth.
3. Block out with coarse eval (`sculpta_eval` `coarse: 2`, or `sculpta eval model.sculpta --coarse 2 --render out.png`). Full resolution only after the silhouette is right.
4. Look at the render (side, front, top, iso) before editing. Every part must be watertight, one piece, and free of warnings you cannot explain.
5. Fix proportions first, then masses, then strokes. Re-eval after each round.
6. Add one or two `pose(...)` lines and render poses. Joints bend without tearing. Only then export.
7. Export GLB and import it. Report the asset path, the bone list, and the assumptions. Do not paste the script unless asked.

A script error names its line. Fix that line. Strict mode fails on open solids; read the message instead of turning strict off.

## Modelling habits

- Skeleton first. `chain([(x,y,z,r), ...], name=..., parent=...)`. The radius is flesh thickness and each segment becomes a bone. Bend knees slightly; a straight chain poses badly.
- Masses are `ellipsoid` / `blob` on top of the chains. One `blend(k, ...)` for one body of flesh. `k` is about 5–10% of body width.
- Strokes after masses: `inflate`, `deflate`, `crease`, `ridge`, `flatten`, `pinch`, `grab`, `smooth`.
- Build one side on +Y, then `| fold(y)`. Bones come out `_l` / `_r`. Anything already on -Y is ignored by the fold.
- Eyes, teeth, claws, armour: separate named parts, rigid ones with `| attach("bone")`.
- Colour every part with `mat(...)` so the review render is readable.
- Helpers start with `_`. Block out coarse; raise resolution only for the final.

## Example

```sculpta
# 1 m lizard, facing +X, built on +Y and folded.
units("m")
spine = chain([(-0.30,0,0.45,0.13), (0.00,0,0.42,0.16), (0.25,0,0.47,0.12)], name="spine", k=0.06)
neck = chain([(0.25,0,0.47,0.09), (0.45,0,0.70,0.055)], name="neck", parent="spine_2")
head = chain([(0.45,0,0.70,0.07), (0.60,0,0.68,0.045)], name="head", parent="neck_1")
body = blend(0.05, spine, neck, head) | fold(y) | mat("scales", color=(0.25,0.5,0.3), roughness=0.6)
```
