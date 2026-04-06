from pydub import AudioSegment
from utils import match_length, clamp


def build_background(ambience, ship_noise_audio=None, pollution_audio=None, duration_ms=10000, ship_noise_level=0.0, pollution_level=0.0):
    """
    Build the environmental background bed
    """
    background = match_length(ambience, duration_ms, loop=True)

    if ship_noise_audio is not None and ship_noise_level != 0.0:
        ship_layer = match_length(ship_noise_audio, duration_ms, loop=True)
        ship_layer = ship_layer.apply_gain(-20 + (clamp(ship_noise_level) * 18))
        background = background.overlay(ship_layer)

    if pollution_audio is not None:
        pollution_layer = match_length(pollution_audio, duration_ms, loop=True)
        pollution_layer = pollution_layer.apply_gain(-24 + (clamp(pollution_level) * 18))
        background = background.overlay(pollution_layer)
    
    return background

def place_audio(base, clip, start_ms):
    """
    Overlay clip on base at a given time
    """
    return base.overlay(clip, position=start_ms)

def build_final_mix(background, outgoing_call, response_call=None, response_delay_ms=0):
    """
    Place outgoing call and optional response into background
    """
    total_duration = max(
        len(background),
        1500 + len(outgoing_call),
        response_delay_ms + (len(response_call) if response_call is not None else 0) + 1000
    )

    if len(background) < total_duration:
        extra = AudioSegment.silent(duration=total_duration - len(background))
        background = background + extra
    
    final_mix = background

    # outgoing player call starts at 1 second
    final_mix = place_audio(final_mix, outgoing_call, 1000)

    # return response later if present
    if response_call is not None:
        final_mix = place_audio(final_mix, response_call, response_delay_ms)

    return final_mix