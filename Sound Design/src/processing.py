import random
from pydub import AudioSegment
from pydub.effects import low_pass_filter, high_pass_filter
from utils import clamp


def apply_distance_effects(call_audio, distance):
    """
    Simulate distance by:
    - lowering volume
    - applying stronger low-pass filtering
    """
    distance = clamp(distance)

    # volume drop: 0 dB nearby to -18dB far away
    gain_db = -(distance * 18.0)
    processed = call_audio.apply_gain(gain_db)

    # low pass filter gets lower as distance increases
    cutoff = int(4000 - (distance * 3000)) # ~4000 Hz down to ~1000Hz
    cutoff = max (500, cutoff)
    processed = low_pass_filter(processed, cutoff)

    return processed

def apply_pollution_effects(call_audio, pollution):
    """
    Simulate environmental degradation / murkiness
    """
    pollution = clamp(pollution)
    
    processed = call_audio

    # more pollution -> stronger muffling
    cutoff = int(3500 - (pollution * 2200))
    cutoff = max(600, cutoff)
    processed = low_pass_filter(processed, cutoff)

    # slight gain reduction
    processed = processed.apply_gain(-(pollution * 4.0))

    return processed

def apply_ship_masking(call_audio, ship_noise):
    """
    Slightly reduces clarity/presence of the call under ship noise conditions
    """
    ship_noise = clamp(ship_noise)

    processed = call_audio

    # moderate attenuation
    processed = processed.apply_gain(-(ship_noise * 3.0))

    # extra low pass because masking makes details less audible
    cutoff = int(3200 - (ship_noise * 1500))
    cutoff = max(700, cutoff)
    processed = low_pass_filter(processed, cutoff)

    return processed

def add_underwater_character(call_audio):
    """
    Some simple tonal shaping to make things feel slightly more underwater
    """
    processed = high_pass_filter(call_audio, 40)
    processed = low_pass_filter(processed, 4500)
    return processed

def process_outgoing_call(call_audio, distance, ship_noise, pollution):
    """
    Main outgoing call processor
    """
    processed = add_underwater_character(call_audio)
    processed = apply_distance_effects(processed, distance)
    processed = apply_pollution_effects(processed, pollution)
    processed = apply_ship_masking(processed, ship_noise)
    return processed

def compute_response_probability(distance, ship_noise, pollution, environment_quality, whale_present):
    """
    Returns probability between 0 and 1
    """
    if not whale_present:
        return 0.0
    
    distance = clamp(distance)
    ship_noise = clamp(ship_noise)
    pollution = clamp(pollution)
    environment_quality = clamp(environment_quality)

    # tuned for a demo, not realism
    probability = (
        0.55 * environment_quality +
        0.25 * (1.0 - ship_noise) +
        0.20 * (1.0 - pollution) -
        0.45 * distance
    )

    return clamp(probability)

def should_generate_response(distance, ship_noise, pollution, environment_quality, whale_present):
    probability = compute_response_probability(distance, ship_noise, pollution, environment_quality, whale_present)
    roll = random.random()
    return roll < probability, probability

def process_response_call(response_audio, distance, ship_noise, pollution):
    """
    Response is typically weaker/more degraded than outgoing call
    """
    processed = add_underwater_character(response_audio)

    # make response effectively feel slightly further / more fragile
    effective_distance = clamp(distance + 0.15)
    effective_pollution = clamp(pollution + 0.1)

    processed = apply_distance_effects(processed, effective_distance)
    processed = apply_pollution_effects(processed, effective_pollution)
    processed = apply_ship_masking(processed, ship_noise)

    # slightly quieter overall than outgoing
    processed = processed.apply_gain(-2.5)

    return processed

def get_response_delay_ms(distance):
    """
    Delay in ms before return call is heard - more distance -> longer delay
    """
    distance = clamp(distance)
    return int(1200 + distance * 3500)