# Brief 9: Immersive Storytelling & Data Exploration for Whale Conservation
## Problem Space
Whales are vital to marine ecosystems but face increasing threats from climate change, human activity, and underwater noise pollution. Despite extensive research, much of the data remains abstract, inaccessible, or disengaging. Conventional methods - such as spectrograms, migration maps, and reports fail to convey the dynamic nature of whale behaviours and environmental interactions. There is an opportunity to transform marine science data into immersive, multi-sensory experiences that bridge the gap between scientific knowledge and public understanding, fostering greater awareness and engagement with conservation issues


## Project Brief
This project aims to develop an immersive, narrative-driven digital environment that allows users to explore whale conservation, ecology, and communication in an engaging and interactive way. The goal is to move beyond static data representations and create an experience that brings the underwater world to life, combining real scientific data with creative digital storytelling. Users will be able to see, hear, and interact with the rhythms of whale communication, migration patterns, and environmental changes through dynamic generative visualisations. Instead of traditional charts and graphs, this project will translate scientific datasets - such as whale songs, movement patterns, and oceanic conditions - into an evolving, explorable digital landscape.

# Project Build and Run Guide
![PodSquad Intro](Backend/podsquad.png)
PodSquad is an immersive and interactive Unity experience with a small Python/Flask backend. The Unity project runs the whale migration experience, while the backend supplies the live ocean data and plastic/debris data.


## Project Structure
- `Unity Project/` - Unity Project for the main experience
- `Backend/` - Python backend used by Unity at runtime
- `README.md` - Project Brief and Project Build and Run
- `docs` - Design and architecture notes


## Required Software
- Unity Hub and Unity Editor with version `6000.4.0f1`
    - Required to run the experience
    - Unity: https://unity.com/
- Python `3.12`
    - Required to run the backend
    - Python: https://www.python.org/downloads/
- Git
    - Cloning the repo locally
    - Git: https://git-scm.com/


## Cloning the Repo
1. Open a new folder
2. Open terminal at the new folder
3. Git clone repo


## Backend Setup and Run
### Open a Terminal from the Repository Root:
Windows PowerShell:

```powershell
cd Backend
python -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install --upgrade pip
python -m pip install -r requirements.txt
```

macOS/Linux Terminal:

```bash
cd Backend
python3 -m venv .venv
source .venv/bin/activate
python3 -m pip install --upgrade pip
python3 -m pip install -r requirements.txt
```

### Run the Backend:
Windows PowerShell:

```powershell
python app.py
```

macOS/Linux Terminal:
```bash
python3 app.py
```

Keep this terminal open while using the Unity project. The backend runs at:

```text
http://127.0.0.1:5000
```

Useful checks to ensure backend is running with the Unity project:

```text
http://127.0.0.1:5000/getOceanConditions?region=1
http://127.0.0.1:5000/getPlasticData?region=1
```


## Unity Compile, Setup and Run
1. Open Unity Hub.
2. Add/open the folder `Unity Project/`.
3. Ensure editor version `6000.4.0f1` is used.
4. Make sure the Python backend is running.
5. In the Project terminal in Unity, open `Assets/Scenes/IntroScene` or `Assets/Scenes/SampleScene.unity`
6. Press Play in the Unity editor


## Third-party Software and Libraries

### Python Libraries

| Library | Used by | Source |
| --- | --- | --- |
| Flask | `Backend/app.py` HTTP API | https://flask.palletsprojects.com/ |
| Requests | `Backend/app.py` calls Bureau of Meteorology JSON feeds | https://requests.readthedocs.io/ |
| Supabase Python client | `Backend/app.py` reads Supabase tables | https://github.com/supabase/supabase-py |

### Unity Packages

Direct Unity package dependencies are declared in `Unity Project/Packages/manifest.json`. Unity restores these automatically.

Unity built-in modules such as audio, physics, terrain, UIElements, video, XR, and UnityWebRequest are also declared in the manifest. Additional transitive packages are listed in `Unity Project/Packages/packages-lock.json`.

### Third-party Unity Assets and Audio

| Asset and Audio | Local path | Source |
| --- | --- | --- |
| Boats - PolyPack by Alstra Infinite | `Assets/Alstra Infinite/Boats LowPoly/` | https://alstrainfinite.itch.io/boats |
| SimplePoly City - Low Poly Assets by VenCreations | `Assets/SimplePoly City - Low Poly Assets/` | https://marketplace.unity.com/packages/3d/environments/simplepoly-city-low-poly-assets-58899 |
| Low Poly Tree Pack by Broken Vector | `Assets/BrokenVector/LowPolyTreePack/` | https://brokenvector.itch.io/ |
| Plastic Bins | `Assets/Prefabs/Plastics/Plastic_Bin_01/` | https://assetstore.unity.com/packages/3d/props/tools/plastic-bins-211038 |
| Plastic Barrels | `Assets/Prefabs/Plastics/Barrels` | https://assetstore.unity.com/packages/3d/props/industrial/plastic-barrels-122461 |
| Plastic Water Bottles | `Assets/Prefabs/Plastics/water_bottles` | https://www.cgtrader.com/free-3d-models/various/various-models/dirty-plastic-bottles-trash-3-piece-set |
| Rubbish Bags | `Assets/Prefabs/Plastics/rubbish` | https://www.cgtrader.com/free-3d-models/exterior/street-exterior/trash-bag-4a59dbfc-95e7-49b0-bbaa-e2d4591a75f7 |
| Wooden Pallets | `Assets/Prefabs/Plastics/pallet` | https://www.cgtrader.com/free-3d-models/industrial/industrial-part/free-wooden-pallets-one-full-and-two-broken |
| Fishes, Tutles, and Coral | `Assets/Prefabs/Fish` and `Assets/Prefabs/Environment`  | https://rkuhlf-assets.itch.io/aquatic-animal-models |
| Oil Rig | `Assets/Prefabs/OilRig`  | https://www.cgtrader.com/free-3d-models/industrial/industrial-machine/drilling-rig-unit |
| Cargo Ship | `Assets/Prefabs`  | https://www.cgtrader.com/free-3d-models/watercraft/other/boats-db796996-1477-4b6e-848a-11a92d688845 |
| Fishing Boat | `Assets/Prefabs`  | https://assetstore.unity.com/packages/3d/vehicles/sea/boats-polypack-189866 |
| Whale Sounds | `Assets/Audio/Interactions`  | https://whaletrust.org/song-sound-2/ |
| All Other Sounds | `Assets/Audio`  | https://elements.envato.com/?srsltid=AfmBOopNgnw65fVJ65l4yz2hHco0H0sLZQnC_DRHEVSBTcvW8VMDtBvZ |

All third-party assets listed above are have royalty free licences allowed to be used in this project with assets from the official Unity Asset Store following the Standard Unity Asset Store EULA. 


## Data Dependencies

### Runtime Data Used by the Backend

| Data | Used by | Source/link |
| --- | --- | --- |
| Supabase `PlasticMetadata` and `PlasticData` tables | `Backend/app.py` endpoint `/getPlasticData`; Unity script `Assets/Scripts/Encounters/Plastic/DisplayPlastics.cs` | Private Supabase project configured by `SUPABASE_URL` and `SUPABASE_KEY`; Data in tables obtained through https://portal.aodn.org.au/search in the `Marine Plastic Pollution in Waters around Australia` dataset. |
| Bureau of Meteorology latest observations for Willis Island | Region 1 ocean/wind conditions | https://www.bom.gov.au/fwo/IDQ60801/IDQ60801.94299.json |
| Bureau of Meteorology latest observations for Gannett Cay | Region 2 ocean/wind conditions | https://www.bom.gov.au/fwo/IDQ60801/IDQ60801.94379.json |
| Bureau of Meteorology latest observations for Montague Island | Region 3 ocean/wind conditions | https://www.bom.gov.au/fwo/IDN60801/IDN60801.94939.json |
| Bureau of Meteorology latest observations for Friendly Beaches | Region 4 ocean/wind conditions | https://www.bom.gov.au/fwo/IDT60801/IDT60801.94987.json |
| Bureau of Meteorology latest observations for Macquarie Island | Region 5 ocean/wind conditions | https://www.bom.gov.au/fwo/IDT60803/IDT60803.94998.json |

Bureau of Meteorology data services overview: https://www.bom.gov.au/catalogue/data-feeds.shtml

### Other Data Used
| Data | Used by | Source/link |
| --- | --- | --- |
| Whale Migration Path on the East Coast of Australia to Antarctica | Regions and Environement  | https://pmc.ncbi.nlm.nih.gov/articles/PMC10729012/ |


## Notes and Known Setup Caveats
- `Backend/requirements.txt` includes the main backend runtime libraries: Flask, Requests, and Supabase.
- Unity calls the backend at `http://127.0.0.1:5000`. If the backend is not running, the plastic and ocean-condition UI will log connection errors.
- Source/licensing information for some media assets is not documented in the repository. Confirm asset permissions before public release.


## Pop-up Information Sources

Sources used for the encounter info pop-ups:

| Pop-up | Citation | Link |
| --- | --- | --- |
| Cargo Ship | NOAA Fisheries. (n.d.). *Understanding Sound in the Ocean*. | https://www.fisheries.noaa.gov/insight/understanding-sound-ocean |
| Cargo Ship | NOAA Fisheries. (2025). *Marine Mammal Acoustics*. | https://www.fisheries.noaa.gov/new-england-mid-atlantic/science-data/marine-mammal-acoustics |
| Fishing Grounds | NOAA Fisheries. (n.d.). *Entanglement of Marine Life: Risks and Response*. | https://www.fisheries.noaa.gov/insight/entanglement-marine-life-risks-and-response |
| Fishing Grounds | NOAA Fisheries. (2025). *West Coast Large Whale Entanglement Response Program*. | https://www.fisheries.noaa.gov/west-coast/marine-mammal-protection/west-coast-large-whale-entanglement-response-program |
| Trapped Whale | NOAA Fisheries. (2026). *Large Whale Entanglement Response*. | https://www.fisheries.noaa.gov/national/marine-life-distress/large-whale-entanglement-response |
| Trapped Whale | NOAA Fisheries. (n.d.). *Entanglement of Marine Life: Risks and Response*. | https://www.fisheries.noaa.gov/insight/entanglement-marine-life-risks-and-response |
| Submarine Sonar | NOAA Ocean Service. (2024). *What is sonar?* | https://oceanservice.noaa.gov/facts/sonar.html |
| Submarine Sonar | NOAA Fisheries. (n.d.). *Understanding Sound in the Ocean*. | https://www.fisheries.noaa.gov/insight/understanding-sound-ocean |
| Submarine Sonar | NOAA Fisheries. (2025). *Marine Mammal Acoustics*. | https://www.fisheries.noaa.gov/new-england-mid-atlantic/science-data/marine-mammal-acoustics |
| Whale Watchers | Corkeron, P. J. (1995). Humpback whales (*Megaptera novaeangliae*) in Hervey Bay, Queensland: behaviour and responses to whale-watching vessels. *Canadian Journal of Zoology, 73*, 1290-1299. | https://doi.org/10.1139/z95-153 |
| Whale Watchers | Stack, S. H., et al. (2021). The behavioural impacts of commercial swimming with whale tours on humpback whales (*Megaptera novaeangliae*) in Hervey Bay, Australia. *Frontiers in Marine Science, 8*, 696136. | https://doi.org/10.3389/fmars.2021.696136 |
