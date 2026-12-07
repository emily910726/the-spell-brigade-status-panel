# Scroll Counter

A counter with the scroll icon in the bottom-right corner, just above the scrolls you've collected (it moves up as
you collect more). It shows how many scrolls are waiting on the map: chests not yet opened, and scrolls dropped but
not picked up.

## Ranges

Scroll chests spawn at a random moment within a time window. While a window is open, and the chest can still come,
the counter shows a range such as **1-2**. It keeps the range for the whole window, even after the chest appears, so
it never gives away the exact moment. This is what you see with **Show Exact Count** turned off; by default it shows
the real number.

Which chests can come depends on the host's quests, the same as in the game.

## Settings

- **Show Scroll Counter** (on)
- **Show Exact Count** (on): the exact number. Turn it off to see a range while a chest could be spawning.
- **Hide When None** (off): hide the counter when there are no scrolls and none can spawn.
- **Size, Move Left / Right, Move Up / Down:** or use **Edit Position & Size** for the HUD layout editor.

Settings are in **Options → Mods** (from Mod Menu, installed with this mod), or in the mod's file in `BepInEx/config`.
