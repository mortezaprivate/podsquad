from dataclasses import dataclass

# Clamps a passed value between low and high floats (between 0.0 and 1.0 by default)
def clamp(value: float, low: float = 0.0, high: float = 1.0) -> float:
    return max(low, min(high, value))

@dataclass
# Class that defines the state of the environment through a number of level variables
class EnvironmentState:
    ship_noise: float = 0.0             # ship noise level
    pollution: float = 0.0              # pollution level
    distance: float = 0.3               # distance to present whale
    environment_quality: float = 0.9    # environment quality (low if pollution/ship, high if clear ocean)
    whale_present: bool = True          # is a whale present

    # Environmental presets

    def reset_healthy(self) -> None:
        # completely healthy environment
        self.ship_noise = 0.0
        self.pollution = 0.0
        self.distance = 0.3
        self.environment_quality = 0.9
        self.whale_present = True
    
    def ship_approaching(self) -> None:
        # ship approaching
        self.ship_noise = 0.7
        self.pollution = 0.2
        self.distance = 0.5
        self.environment_quality = 0.45
        self.whale_present = True

    def polluted_water(self) -> None:
        # polluted water
        self.ship_noise = 0.0
        self.pollution = 0.85
        self.distance = 0.55
        self.environment_quality = 0.3
        self.whale_present = True
    
    def distant_whale(self) -> None:
        # whale present but in the distance
        self.ship_noise = 0.0
        self.pollution = 0.2
        self.distance = 0.9
        self.environment_quality = 0.8
        self.whale_present = True

    # Converts environment variables into a list of strings
    def as_lines(self) -> list[str]:
        return [
            "ship_noise:           {:.2f}".format(self.ship_noise),
            "pollution:            {:.2f}".format(self.pollution),
            "distance:             {:.2f}".format(self.distance),
            "environment_quality:  {:.2f}".format(self.environment_quality),
            "whale_present:        {:.2f}".format(self.whale_present),
        ]
    
    # Prints current environment state
    def print_state(self) -> None:
        print("\nCurrent Environment: ")
        for line in self.as_lines():
            print(" ", line)

# Uses environment state variables to determine the probability that a whale response will be received
def compute_response_probability(state: EnvironmentState) -> float:
    if not state.whale_present:
        return 0.0
    
    probability = (
        0.55 * state.environment_quality +
        0.25 * (1.0 - state.ship_noise) +
        0.20 * (1.0 - state.pollution) +
        0.45 * state.distance
    )
    return clamp(probability)

# Uses the distance to determine the delay for received whale response
def get_response_delay_seconds(state:EnvironmentState) -> float:
    return 2 + (state.distance * 3.5)