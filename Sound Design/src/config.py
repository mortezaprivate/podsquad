import os

# Directory paths
BASE_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.dirname(BASE_DIR)
ASSET_DIR = os.path.join(PROJECT_ROOT, "assets")

AMBIENCE_DIR = os.path.join(ASSET_DIR, "ambience")
WHALE_CALLS_DIR = os.path.join(ASSET_DIR, "whale_calls")
RESPONSES_DIR = os.path.join(ASSET_DIR, "responses")
SHIPS_DIR = os.path.join(ASSET_DIR, "ships_underwater")
POLLUTION_DIR = os.path.join(ASSET_DIR, "pollution")
INTERACTIONS_DIR = os.path.join(ASSET_DIR, "interactions")

# Screen and clock settings
SCREEN_WIDTH = 980
SCREEN_HEIGHT = 440
FPS = 60

# Audio mixer settings
MIXER_FREQUENCY = 44100
MIXER_SIZE = -16
MIXER_CHANNELS = 2
MIXER_BUFFER = 1024

# Default durations (in seconds) for each event
DEFAULT_EVENT_DURATIONS = {
    "ship": 15.0,
    "pollution": 10.0,
    "surfacing": 3.0,
    "speak_to_baby": 3.5
}

# Default volume levels for each sound/audio channel
DEFAULT_VOLUMES = {
    "ambience": 0.35,
    "ship": 0.75,
    "pollution": 0.55,
    "surfacing": 0.70,
    "speak_to_baby": 0.70,
}