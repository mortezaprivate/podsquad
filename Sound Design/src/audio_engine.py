import os
import random
import threading
import time
from dataclasses import dataclass

import pygame

from config import(
    AMBIENCE_DIR,
    INTERACTIONS_DIR,
    POLLUTION_DIR,
    WHALE_CALLS_DIR,
    SHIPS_DIR,
    RESPONSES_DIR,
    MIXER_BUFFER,
    MIXER_CHANNELS,
    MIXER_FREQUENCY,
    MIXER_SIZE,
    DEFAULT_EVENT_DURATIONS,
    DEFAULT_VOLUMES,
)

from environment import(
    EnvironmentState,
    compute_response_probability,
    get_response_delay_seconds,
)

def list_wav_files(folder: str) -> list[str]:
    if not os.path.exists(folder):
        return []
    return [
        os.path.join(folder, f)
        for f in os.listdir(folder)
        if f.lower().endswith(".wav")
    ]

def choose_random_file(folder: str, label: str = "unknown") -> str:
    files = list_wav_files(folder)
    if not files:
        raise RuntimeError("No WAV files found in {} ({})".format(folder, label))
    return random.choice(files)

def choose_random_from_subfolder(parent_folder: str, subfolder_name: str) -> str:
    folder = os.path.join(parent_folder, subfolder_name)
    return choose_random_file(folder, subfolder_name)

@dataclass
class TimedEventSpec:
    duration: float
    peak_volume: float
    fade_in_ms: int
    fade_out_ms: int

class TimedEventPlayer:
    def __init__(self, channel: pygame.mixer.Channel):
        self.channel = channel

    def play_looped_for_duration(self, sound: pygame.mixer.Sound, spec: TimedEventSpec) -> None:
        self.channel.set_volume(spec.peak_volume)
        self.channel.play(sound, loops=-1, fade_ms=spec.fade_in_ms)

        def stop_later() -> None:
            sustain_time = max(0.0, spec.duration - (spec.fade_in_ms + spec.fade_out_ms) / 1000.0)
            time.sleep(sustain_time)
            if self.channel.get_busy():
                self.channel.fadeout(spec.fade_out_ms)

        threading.Thread(target=stop_later, daemon=True).start()
    
    def play_one_shot(self, sound: pygame.mixer.Sound, volume: float = 1.0) -> None:
        self.channel.set_volume(volume)
        self.channel.play(sound)

class AudioEngine:
    def __init__(self):
        pygame.init()
        pygame.mixer.init(
            frequency=MIXER_FREQUENCY,
            size=MIXER_SIZE,
            channels=MIXER_CHANNELS,
            buffer=MIXER_BUFFER,
        )

        self.state = EnvironmentState()
        self.running = True

        self.ambience_channel = pygame.mixer.Channel(0)
        self.ship_channel = pygame.mixer.Channel(1)
        self.pollution_channel = pygame.mixer.Channel(2)
        self.whale_channel = pygame.mixer.Channel(3)
        self.response_channel = pygame.mixer.Channel(4)
        self.interaction_channel = pygame.mixer.Channel(5)

        self.ship_player = TimedEventPlayer(self.ship_channel)
        self.pollution_player = TimedEventPlayer(self.pollution_channel)
        self.interaction_player = TimedEventPlayer(self.interaction_channel)
        self.whale_player = TimedEventPlayer(self.whale_channel)
        self.response_player = TimedEventPlayer(self.response_channel)

        self.event_durations = DEFAULT_EVENT_DURATIONS.copy()

        ambience_path = choose_random_file(AMBIENCE_DIR, "ambience")
        print("Using ambience: ", ambience_path)
        self.ambience_sound = pygame.mixer.Sound(ambience_path)

    # Asset Loading

    def load_random_sound(self, category: str, subfolder: str | None = None) -> pygame.mixer.Sound:
        if category == "ships":
            path = choose_random_file(SHIPS_DIR, "ships")
        elif category == "pollution":
            if not subfolder:
                raise ValueError("pollution requires a subfolder")
            path = choose_random_from_subfolder(POLLUTION_DIR, subfolder)
        elif category == "whale_calls":
            path = choose_random_file(WHALE_CALLS_DIR, "whale_calls")
        elif category == "responses":
            path = choose_random_file(RESPONSES_DIR, "responses")
        elif category == "interactions":
            if not subfolder:
                raise ValueError("interactions requires a subfolder")
            path = choose_random_from_subfolder(INTERACTIONS_DIR, subfolder)
        else:
            raise ValueError("Unknown sound category: {}".format(category))
        
        print("Selected {}/{}: {}".format(category, subfolder or '', os.path.basename(path)))
        return pygame.mixer.Sound(path)
    
    # Base Ambience

    def start_ambience(self) -> None:
        self.ambience_channel.set_volume(DEFAULT_VOLUMES["ambience"])
        self.ambience_channel.play(self.ambience_sound, loops=-1)

    # Environmental Presets

    def apply_preset(self, preset_name: str) -> None:
        if preset_name == "healthy":
            self.state.reset_healthy()
            print("\nPreset: Healthy ocean")
        elif preset_name == "ship":
            self.state.ship_approaching()
            print("\nPreset: Ship approaching")
        elif preset_name == "polluted":
            self.state.polluted_water()
            print("\nPreset: Polluted water")
        elif preset_name == "distant":
            self.state.distant_whale()
            print("\nPreset: Distant whale")
        else:
            raise ValueError("Unknown preset: {}".format(preset_name))
        
        self.state.print_state()

    # Event Triggers
    
    def trigger_ship(self, duration: float | None = None) -> None:
        duration = duration or self.event_durations["ship"]
        sound = self.load_random_sound("ships")

        spec = TimedEventSpec(
            duration=duration,
            peak_volume=DEFAULT_VOLUMES["ship"],
            fade_in_ms=3000,
            fade_out_ms=3000,
        )

        self.ship_player.play_looped_for_duration(sound, spec)

        self.state.ship_approaching()
        print("Ship event triggered for {:.1f}s".format(duration))
        self.state.print_state()

    def trigger_pollution(self, pollution_type: str, duration: float | None = None) -> None:
        duration = duration or self.event_durations["pollution"]
        sound = self.load_random_sound("pollution", subfolder=pollution_type)

        spec = TimedEventSpec(
            duration=duration,
            peak_volume=DEFAULT_VOLUMES["pollution"],
            fade_in_ms=800,
            fade_out_ms=1200,
        )

        self.ship_player.play_looped_for_duration(sound, spec)

        self.state.polluted_water()
        print("Pollution event '{}' triggered for {:.1f}s".format(pollution_type, duration))
        self.state.print_state()
    
    def trigger_surfacing(self, duration: float | None = None) -> None:
        duration = duration or self.event_durations["surfacing"]
        sound = self.load_random_sound("interactions", subfolder="surfacing")

        spec = TimedEventSpec(
            duration=duration,
            peak_volume=DEFAULT_VOLUMES["surfacing"],
            fade_in_ms=250,
            fade_out_ms=500,
        )

        self.ship_player.play_looped_for_duration(sound, spec)
        print("Surfacing triggered for {:.1f}s".format(duration))

    def trigger_speak_to_baby(self, duration: float | None = None) -> None:
        duration = duration or self.event_durations["speak_to_baby"]
        sound = self.load_random_sound("interactions", subfolder="speak_to_baby")

        spec = TimedEventSpec(
            duration=duration,
            peak_volume=DEFAULT_VOLUMES["speak_to_baby"],
            fade_in_ms=250,
            fade_out_ms=500,
        )

        self.ship_player.play_looped_for_duration(sound, spec)
        print("Speak-to-baby triggered for {:.1f}s".format(duration))

    def trigger_whale_call(self) -> None:
        print("\nPlayer whale call sent.")
        whale_sound = self.load_random_sound("whale_calls")
        self.whale_player.play_one_shot(whale_sound, volume=0.8)

        probability = compute_response_probability(self.state)
        roll = random.random()
        will_respond = roll < probability

        print("  Response probability:  {:.2f}".format(probability))
        print("  Random Roll:           {:.2f}".format(roll))
        print("  Response triggered:    {}".format(will_respond))

        if will_respond:
            delay = get_response_delay_seconds(self.state)
            print("  Response in {:.2f} seconds".format(delay))

            def delayed_response() -> None:
                time.sleep(delay)
                if self.running:
                    response_sound = self.load_random_sound("responses")
                    self.response_player.play_one_shot(response_sound, 0.5)
                    print("  Whale response received.")

            threading.Thread(target=delayed_response, daemon=True).start()
        else:
            print("  No whale response received")

    # Shutdown

    def stop(self) -> None:
        self.running = False
        pygame.quit()