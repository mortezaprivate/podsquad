SCENARIOS = {
    "healthy_ocean": {
        "ship_noise": 0.0,
        "pollution": 0.1, 
        "distance": 0.3,
        "environment_quality": 0.9,
        "whale_present": True,
        "description": "Healthy environment, low interference, clear response likely."
    },

    "shipping_lane": {
        "ship_noise": 0.85,
        "pollution": 0.2, 
        "distance": 0.45,
        "environment_quality": 0.5,
        "whale_present": True,
        "description": "Heavy ship presence masks communication."
    },

    "polluted_water": {
        "ship_noise": 0.4,
        "pollution": 0.85, 
        "distance": 0.55,
        "environment_quality": 0.35,
        "whale_present": True,
        "description": "Degraded environment reduces clarity and response chance."
    },

    "distance_no_response": {
        "ship_noise": 0.15,
        "pollution": 0.2, 
        "distance": 0.95,
        "environment_quality": 0.6,
        "whale_present": True,
        "description": "Whale is far away, response is unlikely."
    },
}