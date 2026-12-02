# NEXO

Mobile open-world city roleplay game for Android. The project is being built as an original game inspired by the broad life-simulation genre; it does not reuse RP City assets or proprietary content.

## Target
- Engine: Unity (Android)
- First target device: Samsung Galaxy A70
- Orientation: landscape
- Initial performance target: stable 30 FPS
- Offline play must work without the online service.

## Development status
This repository is the clean NEXO project workspace. The first milestone is a playable vertical slice, not a feature-complete game. No APK is considered ready until a real Android build and device test have passed.

## Vertical-slice milestones
1. Main menu and character creator
2. One optimized city district
3. Third-person movement and touch camera
4. Minimap and HUD
5. One drivable vehicle
6. Vehicle showroom
7. Delivery job with distance-based reward
8. Offline save data
9. Online room connection to NEXO-SERVER

## Unity setup
Open this repository root in a compatible Unity Editor with Android Build Support installed. The repository currently contains source scaffolding; create/open the Unity project in the Editor before building an APK.

## Architecture
- `Assets/Scripts/Core`: bootstrap and shared services
- `Assets/Scripts/Player`: player movement
- `Assets/Scripts/Networking`: online transport adapters
- `Assets/Scenes`: game scenes (to be authored in Unity)
- `Docs`: technical design and milestones

The online server is maintained separately in [NEXO-SERVER](https://github.com/artinrostae1392-alt/NEXO-SERVER).

## License and assets
Use original or appropriately licensed models, textures, sounds, fonts and other assets. Do not commit credentials, private tokens, or production secrets.
