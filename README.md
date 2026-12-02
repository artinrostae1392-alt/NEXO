# NEXO

NEXO is an original Android open-world city roleplay prototype built with Unity. The first playable milestone focuses on a compact urban district and offline gameplay.

## Current prototype scope

- Procedurally generated city block with roads, sidewalks, multi-storey buildings, windows, street lights, parks and trees.
- Main menu, simple character color customization, third-person player movement and independent touch camera.
- On-screen movement joystick, independent camera drag area and a live district minimap.
- One drivable compact car with enter/exit interaction.
- A small set of lightweight walking pedestrians to make the district feel less empty.
- Delivery job with a blue destination beacon and distance-based reward.
- Starting wallet of $500, with one-time migration for existing local saves.
- Survival needs: hunger, thirst, rest and health; zeroed needs drain health, with offline persistence.
- Hotel room rental and resting interaction.
- Food economy prototype: purchasable Baker and Chef jobs, bread/sandwich/soup crafting, inventory persistence, high-priced system food, and lower-price wholesale sales back to the system.
- Offline save of wallet and player position.
- Landscape orientation target and 30 FPS cap for the first Android device target.

This is an early gameplay slice, not the finished NEXO game. It does not yet include the full character creator, vehicle showroom, NPC traffic, houses, general shops, in-game phone, weather/day-night cycle, or online multiplayer integration. Player-to-player food trading is not live yet; the current food economy is offline and only supports sales to the system.

## Open in Unity

1. Install Unity **2022.3 LTS** with Android Build Support, Android SDK & NDK tools, and OpenJDK.
2. Open this repository root as a Unity project.
3. Wait for Unity to import packages and compile scripts.
4. In the Unity menu, choose **NEXO → Generate Playable City Scene**.
5. Open `Assets/Scenes/NexoCity.unity` if it is not already open, then press Play.

The editor menu creates the initial scene and adds it to Build Settings. The city is generated at runtime from original primitive-based geometry; replace these prototype visuals with optimized original assets during the art pass.

## Android build

Switch the Unity build target to Android, set the package identifier, confirm Landscape orientation, then use Build. A real APK has not yet been built or tested from this repository. Do not treat source commits as proof of a working device build.

## Online service

The online backend and separate server manager app live in [NEXO-SERVER](https://github.com/artinrostae1392-alt/NEXO-SERVER). The current city prototype runs offline and is not yet connected to the online backend.

## Performance notes

The first target is Samsung Galaxy A70 at around 30 FPS. The generated prototype uses basic meshes and materials; profile on-device before increasing draw distance, lighting quality, or object density.


## City careers prototype

The current career menu includes ten unlockable careers: Fuel Producer, Fuel Tanker Driver, Miner, Carpenter, Fisher, Farmer, Mechanic, Taxi Driver, Construction Worker, and Recycler. Career unlocks persist locally, each career has its own unlock cost and task payout, and work orders have a 15-second cooldown.

This is an early career-loop prototype, not yet a full RP City-style job simulation. Dedicated workplaces, vehicles/tools, route-based tasks, production chains (including refinery-to-gas-station fuel logistics), and multiplayer player trading still need implementation. The Unity project has not yet been compiled or device-tested.


## Vehicle and fuel prototype

The city now spawns low-poly placeholder vehicles named Saipa Pride 131, Peugeot 405, Samand LX, and NEXO Fuel Tanker. Each has an independent fuel tank and consumption rate; the tanker also consumes fuel while being driven. Vehicles stop accepting drive input when empty. Fuel levels are saved locally per vehicle. A NEXO fuel station is placed in the district; refueling costs $2 per litre and can be done while seated in a vehicle or on foot beside a parked vehicle at the station.

Vehicle visuals are currently primitive-based blockout models, not accurate production-quality Iranian car meshes. The fuel tanker can be driven and refueled, but the complete refinery-to-station delivery mission and actual fuel unloading are not implemented yet. Unity compilation, play testing, and APK build have not been performed in this environment.
