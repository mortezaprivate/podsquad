import os
import random
from pydub import AudioSegment


def clamp(value, min_value=0.0, max_value=1.0):
    return max(min_value, min(value, max_value))

def ensure_output_dir(path):
    if not os.path.exists(path):
        os.makedirs(path)

def safe_load_audio(path):
    """
    Load an audio file and return a mono 44.1kHz AudioSegment.
    """
    if not os.path.exists(path):
        raise FileNotFoundError("Audio file not found: {}".format(path))
    
    audio = AudioSegment.from_file(path)
    audio = audio.set_frame_rate(44100).set_channels(1)
    return audio

def match_length(audio, target_length_ms, loop=True):
    """
    Extend or trim an AudioSegment to exactly targer_length_ms.
    """
    if len(audio) == target_length_ms:
        return audio
    
    if len(audio) > target_length_ms:
        return audio[:target_length_ms]
    
    if not loop:
        silence_needed = target_length_ms - len(audio)
        return audio + AudioSegment.silent(duration=silence_needed)
    
    output = audio
    while len(output) < target_length_ms:
        output += audio
    
    return output[:target_length_ms]

def random_choice_or_none(items):
    if not items:
        return None
    return random.choice(items)