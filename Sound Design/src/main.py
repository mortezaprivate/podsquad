import os
import random

from utils import ensure_output_dir, safe_load_audio, random_choice_or_none
from scenarios import SCENARIOS
from processing import (
    process_outgoing_call,
    process_response_call,
    should_generate_response,
    get_response_delay_ms
)
from mixing import build_background, build_final_mix

BASE_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.dirname(BASE_DIR)

ASSET_DIR = os.path.join(PROJECT_ROOT, "assets")
OUTPUT_DIR = os.path.join(PROJECT_ROOT, "output")

WHALE_CALLS_DIR = os.path.join(ASSET_DIR, "whale_calls")
RESPONSES_DIR = os.path.join(ASSET_DIR, "responses")
AMBIENCE_DIR = os.path.join(ASSET_DIR, "ambience")
SHIPS_DIR = os.path.join(ASSET_DIR, "ships")
POLLUTION_DIR = os.path.join(ASSET_DIR, "pollution")

def list_audio_files(folder):
    valid_exts = (".wav", ".mp3", ".ogg", ".flac", ".m4a")
    if not os.path.exists(folder):
        return []
    return [
        os.path.join(folder, f)
        for f in os.listdir(folder)
        if f.lower().endswith(valid_exts)
    ]

def choose_assets():
    whale_call_files = list_audio_files(WHALE_CALLS_DIR)
    response_files = list_audio_files(RESPONSES_DIR)
    ambience_files = list_audio_files(AMBIENCE_DIR)
    ship_files = list_audio_files(SHIPS_DIR)
    pollution_files = list_audio_files(POLLUTION_DIR)

    if not whale_call_files:
        raise RuntimeError("No whale call files found in {}".format(WHALE_CALLS_DIR))
    if not ambience_files:
        raise RuntimeError("No ambience files found in {}".format(WHALE_CALLS_DIR))
    
    chosen = {
        "whale_call": random_choice_or_none(whale_call_files),
        "response": random_choice_or_none(response_files) or random_choice_or_none(whale_call_files),
        "ambience": random_choice_or_none(ambience_files),
        "ship": random_choice_or_none(ship_files),
        "pollution": random_choice_or_none(pollution_files)
    }

    return chosen

def render_scenario(name, config, asset_paths):
    print("\n=== Rendering scenario: {} ===".format(name))
    print(config["description"])

    whale_call = safe_load_audio(asset_paths["whale_call"])
    response_call = safe_load_audio(asset_paths["response"])
    ambience = safe_load_audio(asset_paths["ambience"])
    ship_noise = safe_load_audio(asset_paths["ship"]) if asset_paths["ship"] else None
    pollution_noise = safe_load_audio(asset_paths["pollution"]) if asset_paths["pollution"] else None

    duration_ms = 10000

    background = build_background(
        ambience=ambience,
        ship_noise_audio=ship_noise,
        pollution_audio=pollution_noise,
        duration_ms=duration_ms,
        ship_noise_level=config["ship_noise"],
        pollution_level=config["pollution"]
    )

    outgoing = process_outgoing_call(
        call_audio=whale_call,
        distance=config["distance"],
        ship_noise=config["ship_noise"],
        pollution=config["pollution"]
    )

    response_happens, response_probability = should_generate_response(
        distance=config["distance"],
        ship_noise=config["ship_noise"],
        pollution=config["pollution"],
        environment_quality=config["environment_quality"],
        whale_present=config["whale_present"]
    )

    print("Response probability: {:.2f}".format(response_probability))
    print("Response generated: {}".format(response_happens))

    processed_response = None
    response_delay_ms = 0

    if response_happens:
        processed_response = process_response_call(
            response_audio=response_call,
            distance=config["distance"],
            ship_noise=config["ship_noise"],
            pollution=config["pollution"]
        )
        response_delay_ms = get_response_delay_ms(config["distance"])

    final_mix = build_final_mix(
        background=background,
        outgoing_call=outgoing,
        response_call=processed_response,
        response_delay_ms=response_delay_ms
    )

    output_path = os.path.join(OUTPUT_DIR, "{}.wav".format(name))
    final_mix.export(output_path, format="wav")
    print("Exported:", output_path)

def main():
    #random.seed(67)
    ensure_output_dir(OUTPUT_DIR)

    asset_paths = choose_assets()

    print("Using assets:")
    for key, value in asset_paths.items():
        print(" {}: {}".format(key, value))
    
    for scenario_name, scenario_config in SCENARIOS.items():
        render_scenario(scenario_name, scenario_config, asset_paths)
    
    print("\nDone. Check the output folder for rendered scenario files.")

if __name__ == "__main__":
    main()