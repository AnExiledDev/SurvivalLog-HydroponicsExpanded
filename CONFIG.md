# Hydroponics Expanded settings

Settings live in `BepInEx\config\com.dev.survivallog.hydroponicsexpanded.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, where they take effect at once, or edit the file while the game is closed. Delete the file to get the defaults back.

## SmallStation and MediumStation

Each station has its own section, `[SmallStation]` and `[MediumStation]`, with the same seven settings. On the Mod Manager's Mods screen (0.14.0 or newer), `Materials` and `Returns` show as item cards you pick from every item in the game, and the screen says when the station cannot use a list.

| Setting | Small default | Medium default | What it does |
| --- | --- | --- | --- |
| `PowerCost` | `2` | `3` | Power the station draws while it runs. The Hydroponic Station (Large) draws 6, the Plant Grow Box (Small) 1 and the Plant Grow Box (Medium) 3. Any value from `0` to `50`. |
| `GrowthBoost` | `0.5` | `0.5` | How much faster plants grow in the station while it has power: `0.5` is 50% faster, the same as the Hydroponic Station (Large). The grow boxes give `0.3`. Any value from `0` to `5`. |
| `Materials` | `20102:1, 20104:1, 20210:1, 20361:1` | `20102:1, 20104:1, 20210:2, 20361:1` | What crafting the station's package takes, written as item id:count pairs split by commas. 20102 is Container, 20104 Wire, 20210 Electronic Components, 20361 Iron Rod and 20362 Iron Parts. Up to 7 different items and up to 99 of each. A list the game cannot use (one it cannot read, an item that does not exist, a dye, or the same materials as another recipe, the other station's included) falls back to the default, with a line in `BepInEx\LogOutput.log` saying why. Taking the station down gives back a share of these (see `Returns` and `ReturnPercent`). |
| `Returns` | blank | blank | What the station gives back when you take it down, written like `Materials`. Left blank, it gives back the share of its materials set by `ReturnPercent`. `none` gives nothing back. A list gives back exactly what it names, and it can name any item in the game. Up to 7 different items and up to 99 of each. A list the game cannot use (one it cannot read, or an item that does not exist) gives back the `ReturnPercent` share instead, with a line in `BepInEx\LogOutput.log` saying why. |
| `ShopPrice` | `60` | `100` | What the flowerpot shops ask for the station before the disaster. The Plant Grow Box (Small) costs 25 there, the Plant Grow Box (Medium) 50 and the Hydroponic Station (Large) 150. Any value from `0` to `9999`. |
| `ShopStock` | `2` | `2` | How many of the station each flowerpot shop has for sale before the disaster. These are the shops that sell the grow box of the same size. `0` takes them off the shelves. If a shop already has more than this, its stock drops to this number. Stations you already bought stay yours. Any value from `0` to `20`. |
| `UnlockLevel` | `3` | `4` | The Planting level that unlocks the station's recipe. Getting the Hydroponic Station (Large)'s recipe, by its level or by the Hydroponic Cultivation talent, also unlocks this one, whatever your Planting level. At `0`, only the Large's recipe unlocks it. A save already at this level gets the recipe when it loads. Any value from `0` to `5`. |

## LargeStation

| Setting | Default | What it does |
| --- | --- | --- |
| `NewLook` | `true` | Gives the game's Hydroponic Station (Large) the new model and icon that match the Small and Medium. Turn it off to keep its old look. A change shows on stations you place or load after it, so load the save again to see it on stations already placed. |
| `UnlockLevel` | `0` | The Planting level that unlocks the Hydroponic Station (Large)'s recipe, which also unlocks the Small and Medium ones. At `0`, the default, only the game's Hydroponic Cultivation talent unlocks it. A save already at this level gets the recipe when it loads. Any value from `0` to `5`. |

## GrowRack

The Grow Rack's package. Its power and growth come from its upgrades, in the two sections below.

| Setting | Default | What it does |
| --- | --- | --- |
| `Materials` | `20106:6, 20361:3, 20104:2` | What crafting a Grow Rack Package takes: 6 Wooden Plank, 3 Iron Rod and 2 Wire. The workbench has room for 6 by 6 spaces, and a list that doesn't fit there can't be crafted. Written and checked like a station's `Materials`. |
| `Returns` | blank | What a Grow Rack gives back when you take it down. Left blank, it gives back the share of its materials set by `ReturnPercent`. `none` gives nothing back for the rack itself. Its upgrades always give back the `ReturnPercent` share of what they cost, on top of this. |
| `ShopPrice` | `90` | What the flowerpot shops ask for a Grow Rack before the disaster. Any value from `0` to `9999`. |
| `ShopStock` | `2` | How many Grow Racks each of those shops has for sale before the disaster. `0` takes them off the shelves. Any value from `0` to `20`. |
| `UnlockLevel` | `1` | The Planting level that unlocks the recipe. At `0` it never unlocks, so racks only come from the shops. Any value from `0` to `5`. |

## GrowRackUpgrades

What each upgrade costs and the Planting level it needs. `none` makes an upgrade free, and level `0` needs no level. A list the game cannot use falls back to the default.

| Upgrade | Cost setting | Default cost | Level setting | Default level |
| --- | --- | --- | --- | --- |
| Second layer | `SecondLayerMaterials` | `20106:6, 20361:4, 20360:3` (6 Wooden Plank, 4 Iron Rod, 3 Fine Sheet Metal) | `SecondLayerLevel` | `2` |
| Third layer | `ThirdLayerMaterials` | `20106:8, 20361:6, 20373:4` (8 Wooden Plank, 6 Iron Rod, 4 Stainless Steel Plate) | `ThirdLayerLevel` | `4` |
| Compost | `CompostMaterials` | `15501:10, 20005:6` (10 Basic Organic Fertilizer, 6 Wood Chips) | `CompostLevel` | `1` |
| Rich soil | `RichSoilMaterials` | `15502:10, 20102:2, 20302:2` (10 Compound Organic Fertilizer, 2 Container, 2 Repair Parts) | `RichSoilLevel` | `3` |
| Nutrient column | `NutrientColumnMaterials` | `15503:15, 20374:4, 20102:2, 20210:3` (15 Premium Organic Fertilizer, 4 Acrylic Sheet, 2 Container, 3 Electronic Components) | `NutrientColumnLevel` | `5` |
| Light bars | `LightBarsMaterials` | `20210:2, 20372:2, 20312:2` (2 Electronic Components, 2 Electrical Wire, 2 Tempered Glass) | `LightBarsLevel` | `2` |
| LED panels | `LedPanelsMaterials` | `20384:1, 20371:2, 20372:4` (1 Spotlight Array, 2 Integrated Circuit, 4 Electrical Wire) | `LedPanelsLevel` | `4` |
| Pump and sprinklers | `SprinklersMaterials` | `20102:2, 20360:4, 20302:3, 20372:2` (2 Container, 4 Fine Sheet Metal, 3 Repair Parts, 2 Electrical Wire) | `SprinklersLevel` | `2` |
| Fan heater | `FanHeaterMaterials` | `20360:4, 20210:2, 20372:2` (4 Fine Sheet Metal, 2 Electronic Components, 2 Electrical Wire) | `FanHeaterLevel` | `3` |
| Heated beds | `HeatedBedsMaterials` | `20373:4, 20361:4, 20380:1` (4 Stainless Steel Plate, 4 Iron Rod, 1 High-Voltage Transformer) | `HeatedBedsLevel` | `5` |
| Pest lamp | `PestLampMaterials` | `20210:1, 20374:1, 20372:1` (1 Electronic Components, 1 Acrylic Sheet, 1 Electrical Wire) | `PestLampLevel` | `2` |
| Weeding arm | `WeedingArmMaterials` | `20381:1, 20371:1, 20362:4, 20372:2` (1 Heavy-Duty Motor, 1 Integrated Circuit, 4 Iron Parts, 2 Electrical Wire) | `WeedingArmLevel` | `4` |

## GrowRackStats

What the upgrades do and how much power they draw. Placed racks change at once.

| Setting | Default | What it does |
| --- | --- | --- |
| `CompostGrowth` | `0.2` | How much faster plants grow with Compost: `0.2` is 20% faster. Works without power. Any value from `0` to `5`. |
| `RichSoilGrowth` | `0.4` | The same for Rich soil. Works without power. |
| `NutrientColumnGrowth` | `0.75` | The same for the Nutrient column. Without power it drops to what Rich soil gives. |
| `LightBarsLight` | `1` | How much light the Light bars give while the rack has power. No plant needs more than 2. Any value from `0` to `3`. |
| `LedPanelsLight` | `2` | The same for the LED panels. |
| `FanHeaterHeat` | `1` | How much heat the Fan heater gives while the rack has power. No plant needs more than 3. Any value from `0` to `3`. |
| `HeatedBedsHeat` | `2` | The same for the Heated beds. |
| `LightBarsPower` | `1` | Power the Light bars draw for each layer. Any value from `0` to `50`, like the settings below. |
| `LedPanelsPower` | `2` | Power the LED panels draw for each layer. |
| `FanHeaterPower` | `2` | Power the Fan heater draws. |
| `HeatedBedsPower` | `4` | Power the Fan heater and the Heated beds draw together. |
| `SprinklersPower` | `1` | Power the Sprinklers draw. |
| `PestLampPower` | `1` | Power the Pest lamp draws. |
| `WeedingArmPower` | `2` | Power the Weeding arm draws. |
| `NutrientColumnPower` | `1` | Power the Nutrient column draws. |

## Dismantle

| Setting | Default | What it does |
| --- | --- | --- |
| `ReturnPercent` | `50` | How much of its materials a station gives back when you take it down, as a percent of its recipe. `50` is about half, like other furniture in the game. At `50`, the Hydroponic Station (Medium) gives back 1 Container and 1 Electronic Components. `0` gives nothing back and `100` gives back everything. The total is rounded down, but it is always at least one item unless this is `0`. A station whose `Returns` list is filled in gives back that list instead. Any value from `0` to `100`. |

## Uninstall

| Setting | Default | What it does |
| --- | --- | --- |
| `UninstallPrep` | `false` | Turn this on before you remove the mod, then load your save. Every station package, in bags, in storage, on the floor and anywhere else in the save, becomes the grow box package of the same size, and the shops stop selling stations. Every Grow Rack Package becomes a Hydroponic Station (Large) Package, and placed or packed Grow Racks are saved as Hydroponic Stations (Large) with their upgrades gone and only one of their crops, so harvest them before you save. Placed and packed Small and Medium stations are always saved as grow boxes, so they are already safe. The recipes of the Small and Medium stations and the Grow Rack are locked again. Then save the game, quit, and remove `HydroponicsExpanded.dll`. `BepInEx\LogOutput.log` says what was changed. Turning it off again does not change the packages back. |
