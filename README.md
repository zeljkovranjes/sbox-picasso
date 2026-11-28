Picasso
=======

[<img alt="github" src="https://img.shields.io/badge/github-zeljkovranjes/sbox--picasso-8da0cb?style=for-the-badge&labelColor=555555&logo=github" height="20">](https://github.com/zeljkovranjes/sbox-picasso)
[<img alt="wiki" src="https://img.shields.io/badge/wiki-docs-66c2a5?style=for-the-badge&labelColor=555555" height="20">](https://github.com/zeljkovranjes/sbox-picasso/wiki)

This addon provides the Picasso menu, a place to paint, dress, shape and script
your character and your weapons in s&box's [Sandbox].

[Sandbox]: https://sbox.game/facepunch/sandbox

<br>

## Install

Requires Sandbox (`facepunch.sandbox`).

1. Start Sandbox with Picasso enabled.
2. Press **P** (or, in Sandbox's **C** menu, **Picasso → Open Picasso**). Your character stands still in front of the camera.
3. Pick a section from the column on the left, or press **1** to **7**.

From source: open `picasso.sbproj` in the s&box editor and press Play.

<br>

## Features

- **Menu**: P opens it; the key can be changed or unbound in Menu settings or in Sandbox's C menu (Picasso → Rebind key…), which also opens the menu; a lit studio with a mood per section (light, haze, glass panels), Blender-style camera, Ctrl+K command palette, right-click menus on your body, clothes and weapon, dark and light themes, optional quiet sound
- **Customize**: heads, skins and body groups stepped with arrows; 8 finishes and any color per part; the face shaped by dragging it
- **Dresser**: up to 8 hats, glasses and clothes, fitted to your skin, moved with a gizmo, colored part by part, with skins of their own
- **Paint**: brush, airbrush, spray, marker, glow, fill and eraser, right on your character
- **Stickers**: CS:GO-style stickers on your body, clothes and weapons in 8 materials (paper, glossy, holo, glitter, glitter holo, foil, gold foil, lenticular); 40 stock, your own made from shapes and text, reactions to shots and keys, shared in the Workshop
- **Effects**: 5 starters and 61 presets in 18 categories, each a script; "Plays" makes one show on a jump, a hit or a key without code
- **Weapons**: up to 32 skins per weapon; per-part paint, finishes of your own, 10 patterns, 8 moving colors and up to 4 effects a skin
- **View model**: your first-person weapon and arms with their own field of view, offset, tilt, size, bob, sway and lag, for every weapon or one; arms colour and finish kept per arms model; hand effects on the arms; 4 presets, named skins, in appearance code; previewed on the studio stage in place of your character, or through your eyes in the studio (F); yours alone
- **Loadouts**: up to 50 complete setups (look, clothes, paint, stickers, effects, weapon skins, view model, emote favourites) switched in one click, by number, from Ctrl+K or with a quick-switch wheel in play; one Undo; synced by Steam Cloud
- **Appearance code**: your whole look as C#-style code, shown on you as you type
- **Code editor**: completion, hover docs, find and replace, go to definition, format, color swatches and a live reference
- **Outfits**: your whole look kept in one, up to 40 per character
- **Workshop**: outfits, effects, weapon effects, skins and finishes shared on the server, with search filters, votes, reports, try-on and fork; no links of any kind in names, descriptions, reviews, replies or anything shared, and nothing shared ever loads from the web
- **Server settings**: 16 capabilities for everyone or one player, blocks, model bans and allow modes (games, models, workshop packages, orgs, tags), setting a character on a player until they leave, an effects budget, moderation and a log; everyone picks what they see
- **Everyone sees it**: your look, clothes, paint, stickers, effects and weapon skins, sent once per change
- **Works offline**: when the Picasso workshop server can't be reached, everything local keeps working as usual (Paint, Dresser, Customize, Effects, Weapons, View model, Models, Poses, Photo mode, Stickers, Loadouts, the code window, keybinds, Server settings, and what everyone sees of you). Only what needs that server is greyed out with the reason: browsing, publishing, votes, reports, reviews, the Inbox, Moderation and devices. It checks again by itself (after 30 s, 1, 2 and 5 minutes, then every 5 minutes) and comes back without reopening anything

<br>

## Player model switching

Picasso has its own selector too: the Models section. Pick any human, animal or bird from the sbox.game workshop or
from a game installed on your machine (Garry's Mod, Counter-Strike: Source, Half-Life 2 and others, mounted the
game's own way), by its picture, with search and Humans / Animals / Birds filters. It goes on with a transition in
the studio's light and comes back after a respawn. Customize, Paint, the Dresser, Effects and styles work on it like
on the citizen. Players who can't load your model (a game they don't have) see your citizen as you dressed it.

Each player model (character) keeps its own look, body paint, clothes with their places and sizes, cosmetic paint
and outfits. Switch model any way you like: Facepunch's own player models, the Player Model Selector, any other
addon, or a respawn. Picasso notices the change in the same frame and saves what the last model wore. It then puts on
what you made for the new one; a model you never used starts as it comes, with nothing carried over. Effects and
weapon skins aren't tied to a model, so they stay on.

When something else puts its own clothes, skin or materials back on your model, Picasso puts its changes on again
once. It doesn't fight a selector that keeps writing every frame. With the menu open, the page you're on rebuilds
for the new model. Other players see your new model with what you made for it, never the last model's.

Workshop outfits belong to the model they were made on. "For my model" shows only those, and elsewhere Try on and
Wear say "Made for <model>: switch to it to wear this".

<br>

## Documentation

Everything else is on the [wiki].

[wiki]: https://github.com/zeljkovranjes/sbox-picasso/wiki

<br>

#### License

<sup>
This project has no license file yet. Gothic A1 and Roboto Mono ship under the
SIL Open Font License: see <a href="Assets/fonts/gothic-a1/OFL.txt">gothic-a1/OFL.txt</a>
and <a href="Assets/fonts/roboto-mono/OFL.txt">roboto-mono/OFL.txt</a>.
</sup>
