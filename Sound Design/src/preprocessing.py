from pydub import AudioSegment
from pydub.effects import low_pass_filter, normalize
import os

# Applies preprocessing to audio files to make them sound more like they're "underwater"

INPUT_FILE = "assets\ships\ship_engine_loop.wav"
OUTPUT_FILE = "assets\ships_underwater\ship_engine_loop.wav"

audio = AudioSegment.from_file(INPUT_FILE)

# Make it feel more underwater:
audio = low_pass_filter(audio, cutoff=700)   # reduce harsh high frequencies
audio = audio - 4                            # slightly quieter / more distant
audio = normalize(audio)

audio.export(OUTPUT_FILE, format="wav")
print(f"Saved to {OUTPUT_FILE}")