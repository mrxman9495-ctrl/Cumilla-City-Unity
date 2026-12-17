# CUMILLA CITY — Unity

Realistic open-world Cumilla for Android, by XENO.

## Target
- Unity 2022.3 LTS + Universal Render Pipeline
- Primary phone: Infinix NOTE 50S 5G; fallback: Galaxy A07
- Graphics presets: Low / Medium / High / Ultra / Experimental Extreme
- Asset budget approved by owner: 3-5 GB, split into Addressables/asset packs

## Included now
- Smooth third-person player controller and camera
- Touch joystick + drag camera controls
- Outfit manager: Bunny Suit, Tattoo Street, White Plaid, Arif Casual
- Graphics quality manager
- GitHub Actions Android build workflow (Unity license secrets required)

## World plan
Kandirpar, Dharmasagar + stadium, Tomsom Bridge, mosque pond, old shop rows,
vehicles (car/bike/CNG/rickshaw), traffic/pedestrian AI, missions, police,
day/night, rain and wet roads.

## Build note
Unity is not installed in the current workspace. CI packaging needs a Unity
Personal license activation stored as GitHub secrets
(UNITY_LICENSE, UNITY_EMAIL, UNITY_PASSWORD). Never paste those in chat.

## v10 districts + OpenStreetMap layer
District architecture with distance streaming (DistrictManager/DistrictBuilder):
Kandirpar core plus Town Hall, Dharmasagar, Circuit House, market, residential
alleys, bus terminal, highway, park, mosque, school and hospital.
Optional real-Cumilla layer (OsmCityLayer) built from OpenStreetMap data:
raw tiles and converter in Docs/osm/, trimmed runtime JSON in
Assets/Resources/cumilla-osm.json.txt. Map data (c) OpenStreetMap
contributors, available under the Open Database License (ODbL):
https://www.openstreetmap.org/copyright
