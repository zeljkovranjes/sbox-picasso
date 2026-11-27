# Changelog

## 2026-11-27
Title: First Canvas
### Added
# Menu
Picasso menu - P opens it in Sandbox and P or Escape closes it: your character stands still in front of the camera, alone on a lit floor with a grid (the world is hidden from the menu's camera only), your first-person arms, crosshair and HUD hidden; closing puts every value it changed back as it was
Sections - seven badges on the left (Paint, Dresser, Customize, Effects, Weapons, Workshop, Server), picked by click or the keys 1 to 7; Paint, Dresser, Customize and Effects work on the character, Weapons, Workshop and Server open as a 520 px page on the right
Camera - Blender's controls: middle drag turns, Shift + middle drag slides, Ctrl + middle drag or the wheel zooms (20 to 180 inches), Home puts the camera back; opening a part flies the camera to it in 0.8 s and back
Going back - Escape and Go back (beside the logo) go back one step at a time: a popup, the appearance code, a part, the section, then the menu; Go back is the only back or close mark anywhere
Command palette - Ctrl+K searches sections, body parts, appearance code (whole or by part), theme, settings, the camera, the floor grid, reduced motion and closing the menu; arrow keys, Enter, Escape
Right-click menus - a right click on a body part (Colour and shape, Finish, Paint here, Effects on this part, Edit as code, Reset colour), on something you wear (Move, turn, size; Colour; Edit as code; Duplicate; Take off), on your weapon (Customize weapon, Presets, Skins, Effects, Edit as code) or on empty space (Reset camera, floor grid, theme)
Weapon click - a left click on the weapon in your hands opens Weapons on it
# Customize
Labels - every part of your character (Head, Face, Torso, Arms, Hands, Legs, Feet) is labelled in 3D from the model's own bones and attachments, on any humanoid model; labels follow the camera, keep their lines off the body and hide round the far side; a part with nothing to change is dimmed ("Nothing to adjust yet")
Looks - arrows beside the Head, Torso, Arms, Hands, Legs and Feet step through the part's own looks, or the skins on the Torso; a look that hides a part is never offered
Part colours - each part takes a finish (the skin itself, Gold, Silver, Chrome, Copper, Bronze, Gloss, Clay, Matte black), a hue and a strength, or any colour from the colour panel; match badges copy another part's paint; legs, feet, hands and body are each painted on their own
Face - the face is shaped by dragging its features (brows, inner brows, eyes, cheeks, nose, mouth corners, lips, chin) on the face itself or on a drawn head beside it, onto the 52 face-tracking shapes; both sides move together, Ctrl moves one, a double-click rests one; the header hides clothing while you work and puts the whole face back
Face panel - a model whose face can't be dragged gets sliders instead: body groups (side by side up to 5 looks, a searchable list beyond), skin tone and face shapes folded by region
# Dresser
Wearing - labels on the body (and Accessories) open a picker of the stock clothing (193 items on the citizen, 24 cards a page), searchable for one part or all; up to 8 items, any mix, with Undo
Auto-fit - every item is fitted to your skin, not a box round it: items made for your body sit as made, the others are moved and stretched onto the skin and pushed out where they sink, one step a frame
Gizmo - a worn item is moved, turned and sized with the mouse or G, R, S, X, Y, Z and typed numbers; Enter confirms, Escape cancels, Alt+G/R/S resets, Shift+D wears a copy, Delete takes it off, Ctrl+Z/Ctrl+Y undo and redo (64 steps); sizes from 0.7 to 1.35 of the fitted size
Item colours - the whole item or any of its parts (lit and picked on the item) takes a finish, any colour and a moving colour; clothes that bend with the body take one colour
Cosmetic skins - up to 32 skins per item like a weapon's: As made, then each skin to use, rename, duplicate or delete with Undo, each with part, finish, colour and pattern
Poses - Default, 7 stances, Crouch, three sits, Float, A-pose and T-pose, the weapon hidden
# Paint
Painting - left-drag paints on your character with seven tools: Brush (B), Airbrush (A), Spray paint (S), Marker (M), Glow (N), Fill the part (G) and Eraser (E); a stroke keeps to the piece it started on (face, chest, arms, hands, legs, feet)
Brush - any colour from the colour panel or the eyedropper (I), size 0.15 to 4 inches ([ and ] step it) and softness 0 to 100%; a ring in the brush's colour shows where it lands
Undo and clear - Ctrl+Z undoes a stroke, fill or clear (16 steps); Clear part clears the piece painted last
Paint on top - paint shows over every Customize colour and finish, each head keeps its own, and it is saved per character half a second after the last stroke
# Effects
Effects page - Mine lists your effects (30 a page, filtered by body part, searched by name) with a switch to wear each (up to 8 at once, on every character); an effect's page renames, wears, duplicates and deletes it (with Undo) and opens its code
Starting effects - a new library has Halo, Ember hands, Wings, Magic circle and Heart orbit
Presets - 61 ready-made effects in 18 categories (Auras, Hands, Head, Smoke, Fire, Electricity, Halos, Hits, Moves, Hearts, Stars, Orbits, Sparkles, Trails, Feet, Weapons, Weather, Wings): clicking one shows it on you, Use copies it, Edit code forks it
Plays - without code, an effect plays Always or On jump, land, death, respawn, crouch, sprint, shoot, reload, weapon change, hit, getting hit (any part or one), kill or a key; Once, for 0.1 to 10 s, or until the next time; optionally colouring a part of you for a moment or for good. It writes a block at the end of the script and reads it back
Effect scripts - every effect is a C#-style script in its own language: sprites, lights, trails and drawn shapes on 17 joints, particle functions, 15 events (jump, land, move, crouch, sprint, death, respawn, shoot, reload, weapon change, hit, hurt, kill, key and every frame), shots with tracers, showing and hiding, and skin colour changes
Shapes - scripts draw shapes (points, circles, polygons, stars, arcs, solids, stamps, mirrors; 14 stock shapes) and show them in 3D or spray sprites from them (500 points and 32 solids a shape, 32 shapes an effect)
Weapon effects - an effect on Joint.Weapon or Joint.Muzzle runs on the weapon you hold while a skin that carries it is in use (up to 4 a skin), and others see it
Budgets - an effect builds in 30,000 instructions and runs in 2,000 a frame; a script over budget stops where it is and keeps what it showed, with its line and mistake on its row
# Weapons
Weapon skins - up to 32 skins per weapon, one in use at a time (or As made), 8 a page; use, rename, duplicate, copy and paste paint, delete with Undo
Whole and parts - the whole weapon and each of its parts (found from the model, up to 64 painted) take a colour, a finish, a pattern (Stripes, Checker, Dots, Camo, Tiger, Carbon, Gradient, Wood, Marble, Brushed) with a second colour and scroll, and a motion (Rainbow, Rain, Cycl, Cyln, Pulse, Glow, Shimmer, Palette) with speed (0.1 to 10), bands (2 to 32) and a palette of up to 8 colours
Presets - 6 finishes (Satin metal, Cast iron, Candy, Ceramic, Neon, Glass) and 18 skins, one per pattern and one per motion, tried on by pointing, used with Undo or forked as code
Your finishes - up to 64 finishes of your own: Shiny, Plain or Glass, colour, metalness, roughness and glow; every skin naming one shows each change at once
Skin code - every skin and finish is a few lines of code (Skin.Color, Skin.Finish, Part( "x" ).Finish, Effects.Add( "x" ), Finish.Metalness …), edited and applied on the page, shared as text with its effects and imported
First person - your weapon in first person shows the skin's whole colour and finish
# Code
Appearance code - C, the code button, Ctrl+K or Edit as code opens your whole appearance (look, cosmetics, paint, effects, weapon skins) as C#-style code beside your character; it shows on you as you type, Save keeps only what changed, Go back puts back what you wore; at most 96 KB
Code editor - completion as you type, signature help, hover docs, a live reference with Try on me and Insert (F1), find and replace (Ctrl+F, Ctrl+H), go to line (Ctrl+G), go to definition (F12), comment (Ctrl+/), format (Alt+Shift+F), self-closing brackets, colour swatches in the gutter that rewrite the colour in its own form, and the first mistake underlined with its words
Live scripts - an effect compiles 0.4 s after the last key and replaces what you wear at once; everything typed is saved at that moment; old Lua-like scripts are upgraded line for line
# Outfits
Outfits - your look, clothes, paint and worn effects kept as one outfit (up to 40 per character) in Workshop → Mine, worn again with one click; clothes and effects go on any character, look and paint on the one it was made on
# Workshop
Server workshop - the host keeps every share (500 at most) for everyone on the server: outfits, effects, weapon effects, weapon skins, cosmetic skins and finishes, on Home (popular this week, new), Browse (by kind; New, Top, Trending) and Mine, 24 cards a page
Search - free words and filters (author, kind, character, weapon, cosmetic, effect, part, finish, code, votes, within) with up to 8 suggestions as you type, chips, and quick filters (This character, Weapon I hold, What I wear, Has code, Score 5+, This week)
Try on, Add, Fork - try a share on without keeping it, add a copy to your own things and put it on, or fork it into the code editor, the appearance code or Weapons; Take off undoes an Add; a copy stays yours
Votes - one vote up or down per player per share, again to take it back; Trending weighs this week's votes, newer counting more
Reports - offensive, broken, stolen or spam, one per player; a share reported by 5 players who are at least 20% of its voters and reporters is held back for the host, then deleted after 24 h unless restored
Publishing - a three-step dialog (Details, Preview, Publish), names up to 32 characters and descriptions up to 160 checked for bad words; per player 5 outfits per character, 5 skins per item, 20 effects, 20 weapon effects and 10 finishes; the same code is never kept twice
Profiles - an author's shares with their Steam profile and a profile link; Picasso's creator shows with a gold name and badge
# Server
Server page - the host's Home, Players, Rules, Workshop, Blocked and Log tabs; nothing is written into a player's data, the host's own always shows, and changes apply at once
Rules - 14 capabilities (look, cosmetics, cosmetic colours, paint, effects, scripts, workshop effects, weapon skins, finishes, weapon effects, publishing, voting, reporting, workshop items), each off for everyone or for one player for 10 min, 1 hour, 1 day or until lifted
Effects budget - Low (6 layers, 1 light, 150 sprites), Normal (16, 4, 400), High (24, 6, 1,000) or Custom (up to 32, 8, 2,000) per player, and the longest script that runs (2 to 16 KB)
Moderation and blocks - reported and held shares to restore, block with every copy or delete; cosmetics, categories and weapon skins blocked; authors' work hidden; publish rate (3 in 10 min by default) and report thresholds set by the host; every change logged (1,000 entries)
What you see - every player picks effects quality (High, Normal, Low, Off) and hides any player's effects or skins on their own screen, and sees what the host holds back from them and why
# Networking
Everyone sees it - your look, clothes (placed, sized and coloured), paint, worn effects, weapon skins and weapon effects reach every player about a second after a change, and players who join later; nothing is sent while nothing changes
Host checks - the host takes each player's appearance at most twice a second, refuses oversized sections and applies the server rules before anyone sees it
Distance - other players' effects run within 1,500 units on screen; their look, clothes and paint are kept up within 3,000 and put away beyond; effect events cost no traffic except physgun clicks and keys (about 40 bytes each)
# Interface
Design - a quiet near-black stage, precise monospace labels and hairlines, gold for what you touch or picked and red for what deletes; Gothic A1 and Roboto Mono, nothing under 16 px at 1080p
Themes - dark and light, or System to follow Sandbox's own theme; flipped with the sun/moon button (a 200 ms cross-fade)
Menu settings - theme, Reduce motion (fades only) and the floor grid, kept on your machine
Shared controls - sliders you can type into (double-click resets, Shift ten times finer), dropdowns with search, a colour panel (square, hue, hex, palette, recent colours, eyedropper), Undo in toasts instead of confirmations, empty states, tooltips with keys
