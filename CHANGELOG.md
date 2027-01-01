# Changelog

## 0.4.1

- Grow Racks with something growing on them do a lot less work every frame. Crops grow the same as before.

## 0.4.0

- New: all three Hydroponic Stations and the Grow Rack each have a Christmas look. It works like the Christmas looks in the game: pick it in the Renovation tab of Planning Mode. You need the game's free Christmas DLC, Survival Log: Christmas at World's End, and to claim its Christmas Furniture Skins in your save.
- Needs Exiled's Toolkit 0.55.0 or newer.

## 0.3.3

- Works with game version 1.3.26018.
- The game's new Automatic Replanting setting now works on a Grow Rack. What you pick goes for the whole rack, whatever is growing on it. Robots plant nothing there when you pick not to replant.
- Robots now count the seeds on the ground next to a rack, like they do for other planters.
- Now in Spanish too. This is a machine translation. For Spanish you need Exiled's Toolkit 0.53.1 or later.

## 0.3.1

- New: the name bar over a Grow Rack shows a picture of every crop on it, with a number when there is more than one of the same crop.
- Planting robots now plant on a Grow Rack that already has crops on it. They fill only the free spaces, with the seed you picked for a planter the size of the whole rack.
- Robots now look at every crop on a rack for pests, weeds, dry soil and harvests. Before, they saw only one of them.
- When there aren't enough seeds for all the free spaces on a rack, a robot plants the seeds you have.

## 0.3.0

- New: a Grow Rack can hold a different crop in every space. Before, the whole rack had to be the same plant. Now you can grow one large plant and eight small ones side by side, or twelve different small ones.
- New: when you plant on a Grow Rack, you pick how many to plant. You can plant in any free space while other crops are still growing.
- New: when a rack has more than one crop, its details window has arrows to go from one crop to the next. "Remove Plant" removes only the crop you're looking at.
- Harvesting, curing and clearing dead plants now does every crop on the rack that needs it, and you only pay the stamina once.
- Before you remove the mod, harvest your racks. Without the mod, a rack keeps only one of its crops.
- Fixed: a station or Grow Rack could be saved without its direction, and then faced the wrong way every time you loaded the save. It now turns back to the way its spot faces when the save loads.

## 0.2.6

- Fixed: an upgraded Grow Rack could be missing after you quit and loaded the save. When a save has an upgraded rack the game would skip, the mod now adds what the game needs to load it, and says so in the log.

## 0.2.5

- Fixed: the Grow Rack's recipe didn't fit on the workbench, so you couldn't craft it. It now takes 6 Wooden Plank, 3 Iron Rod and 2 Wire.
- If your settings still had the old recipe, they switch to the new one. A recipe you changed yourself stays as it is.

## 0.2.4

- Fixed: the Hydroponic Stations and the Grow Rack faced the wall. They now face the room, and the ones you already placed turn around too.

## 0.2.3

- Fixed: the game could freeze for a moment the first time you placed a station. The models are now made while your save loads, so the first load after you start the game takes a little longer.
- Needs Exiled's Toolkit 0.50.0 or newer.

## 0.2.2

- Made for Survival Log 1.2.24806. Needs Exiled's Toolkit 0.49.0 or newer.
- The code that shows the Grow Rack's upgrades, reads what they cost and works out what a rack gives back is now in Exiled's Toolkit, so other mods can use it. The rack works the same, and your saves and settings carry over.

## 0.2.1

- Now in Korean, Japanese, Russian and French too. These are machine translations. They need Exiled's Toolkit 0.47.0 or later.

## 0.2.0

- Made for Survival Log 1.2.24806. Needs Exiled's Toolkit 0.48.0 or newer.
- New: the Grow Rack, a planter you upgrade with materials. It starts as one bed with 4 spaces and grows to three layers with 12. Pick Upgrade on a placed rack to open its upgrade screen.
- Twelve upgrades: two more layers, three kinds of soil, two kinds of lights, two heaters, sprinklers, a pest lamp and a weeding arm. Each one changes how the rack looks.
- New settings: `GrowRack` for its package, `GrowRackUpgrades` for what each upgrade costs and needs, and `GrowRackStats` for what each one does.
- UninstallPrep also covers the Grow Rack. It becomes a Hydroponic Station (Large).
- With Cheat Menu installed, a new test button gives every placed Grow Rack all its upgrades.

## 0.1.20

- Made for Survival Log 1.2.24510. Needs Exiled's Toolkit 0.33.0 or newer.
- If you play with a community translation pack, the stations and their packages now show their names and descriptions. Before, you could see text keys in their place.
- In Chinese, the Mod Manager note for a list that can't be read now says what is wrong with it, like the English one does.
- Fixed a broken sentence in the Mod Manager note for a dye in a station's materials.

## 0.1.19

- Made for Survival Log 1.2.24330.
- The Small and Medium stations now show Change Water instead of Tilling, like the Large one.
- Fixed: with this mod installed, the game loaded its tables over and over, about once a second. That wasted CPU and filled the log.

## 0.1.18

- Made for Survival Log 1.2.24311.

## 0.1.17

- Fixed: UninstallPrep stopped working on Survival Log 1.1.22650.
- Made for Survival Log 1.1.22650.

## 0.1.16

- The mod no longer checks the game's tables every second. It checks them only after the game loads them or you change a setting.
- Uninstall prep now also turns station packages on the ground in your other game modes into grow box packages.
- Stations are now saved as grow boxes in one rare case too: a save made while nothing around you is loaded.
- Made for Survival Log 1.1.21671.

## 0.1.15

- The stations' recipes now unlock right when your Planting level goes up, a run loads or an unlock setting changes. Before, the mod checked every 5 seconds whether they were due.
- Made for Survival Log 1.1.21671.

## 0.1.14

- Mod Manager's Conflicts tab can now see what Hydroponics Expanded adds to the game, like the stations, their spots in the shops and the Large Station's new look, so it can show when another mod changes the same things.
- Now needs Exiled's Toolkit 0.28.0 or newer.
- Made for Survival Log 1.1.21271.

## 0.1.13

- Clearer wording in the settings and in the stations' descriptions.
- Made for Survival Log 1.1.20719.

## 0.1.12

- Some of the mod's code now comes from Exiled's Toolkit. It still needs Exiled's Toolkit 0.19.0 or newer.
- Made for Survival Log 1.1.20719.

## 0.1.11

- New setting `[Dismantle] ReturnPercent` sets how much of its materials a station gives back when you take it down. The default is `50`, `0` gives nothing back and `100` gives back everything.
- New setting `Returns` for each station sets exactly what it gives back when you take it down. Left blank (the default), it follows `ReturnPercent`. `none` gives nothing back, and a list gives back exactly what it names.
- On the Mod Manager's Mods screen, `Returns` shows as item cards like `Materials`, and the screen tells you why a station can't use a list, for example one with the same materials as another recipe.
- Made for Survival Log 1.1.20719.

## 0.1.10

- The water lines on the Medium and Large now drop into the outer side of each bay, the same on the left and the right. Before, one line came down on top of the big pot's plate, and on the Large the front and back lines ran on top of each other.
- Made for Survival Log 1.1.20719.

## 0.1.9

- By default, the Hydroponic Station (Large) unlocks with the game's Hydroponic Cultivation talent again, because `[LargeStation] UnlockLevel` now defaults to `0`. Set it to `5` for the old default. A value you already saved is kept.
- Made for Survival Log 1.1.20719.

## 0.1.8

- Now needs Exiled's Toolkit 0.19.0 or newer, so a setting changed on the Mod Manager's Mods screen always takes effect without a restart.
- Made for Survival Log 1.1.20719.

## 0.1.7

- The Mod Manager's Mods screen links to this mod's GitHub page and changelog.
- Made for Survival Log 1.1.20719.

## 0.1.6

- The glowing light beam on the Small and Medium now starts at their light bar. 0.1.5 moved only the light itself, so the beam you saw still came from high up.
- The Large's lights are back where they were in 0.1.4, low by the water. 0.1.5 had lifted them to the top, where they lit nothing.
- Made for Survival Log 1.1.20719.

## 0.1.5

- The Small and Medium can now be crafted in any of the 8 colours, like the Large: pick a colour on the recipe card and one dye is added to the materials. Each coloured package has its own icon.
- The Small's and Medium's grow light now shines from their own light bar. Before, it came from much higher up, where the Large's bar is.
- The big pots for medium and large crops sit on a smaller plate, so the water shows around them as it does around the small pots.
- A dye can no longer be one of a station's `Materials`, since picking a colour adds one.
- Made for Survival Log 1.1.20719.

## 0.1.4

- The Small and Medium recipes can now be crafted. Before, they showed at the workbench but stayed locked.
- Reaching a Planting level unlocks the stations: the Small at level 3, the Medium at 4 and the Large at 5. If your save is already past a level, you get the recipe when it loads.
- Getting the Large's recipe, by its level or by the Hydroponic Cultivation talent, unlocks the Small and Medium too.
- New setting `UnlockLevel` for each station. `0` turns the level unlock off for that station.
- Made for Survival Log 1.1.20719.

## 0.1.3

- Each station's pots now change with what is planted: a pot in every bay for small plants, one big pot over two bays for a medium plant, and one over all four for a large plant. Corn, watermelon and other large crops grow in the middle of their pot instead of over the bay walls.
- The grow lights hang higher, so a fully grown crop fits under them: the tallest small crop in the Small, the tallest medium crop in the Medium, and corn in the Large.
- Made for Survival Log 1.1.20719.

## 0.1.2

- On the Mod Manager's Mods screen, each station's `Materials` show as item cards you pick from, with the station's package beside them showing its pieces, weight and value.
- Made for Survival Log 1.1.20151.

## 0.1.1

- Changing `GrowthBoost` now also applies to plants already growing, and they keep the growth they've made so far.

## 0.1.0

- First build: a Small and a Medium Hydroponic Station, each with its own model and icon, and a new look for the game's Hydroponic Station (Large).
- Made for Survival Log 1.1.20151.
