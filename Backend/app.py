import requests
from supabase import create_client
from flask import Flask, jsonify, request

app = Flask(__name__)

SUPABASE_URL = "https://qkgukmbovskynftkgshj.supabase.co"
SUPABASE_KEY = "sb_publishable_8vsddGq4cJx5ub_IS0Bo0w_mdc99KII"

supabase = create_client(SUPABASE_URL, SUPABASE_KEY)

REGION_INFO = {
    'Region_1': {
        'wind': 'https://www.bom.gov.au/fwo/IDQ60801/IDQ60801.94299.json', # Willis Island
        'StartLatitude': -9.45,
        'EndLatitude': -17.983,
        'StartLongitude': 142.017,
        'EndLongitude': 158.1
    },
    'Region_2': {
        'wind': 'https://www.bom.gov.au/fwo/IDQ60801/IDQ60801.94379.json', # Gannett Cay
        'StartLatitude': -17.617,
        'EndLatitude': -28.967,
        'StartLongitude': 151.283,
        'EndLongitude': 177.117
    },
    'Region_3': {
        'wind': 'https://www.bom.gov.au/fwo/IDN60801/IDN60801.94939.json', # Montague Island
        'StartLatitude': -29.45,
        'EndLatitude': -38.183,
        'StartLongitude': 150.117,
        'EndLongitude': 165.45
    },
    'Region_4': {
        'wind' : 'https://www.bom.gov.au/fwo/IDT60801/IDT60801.94987.json', # Friendly Beaches
        'StartLatitude': -38.583,
        'EndLatitude': -44.033,
        'StartLongitude': 144.017,
        'EndLongitude': 165.5
    },
    'Region_5': {
        'wind': 'https://www.bom.gov.au/fwo/IDT60803/IDT60803.94998.json', # Macquarie Island
        'StartLatitude': -47.15,
        'EndLatitude': -65.617,
        'StartLongitude': 144.783,
        'EndLongitude': 165.7
    }
}


@app.route('/getPlasticData', methods=['GET'])
def get_plastic_data():

    # Obtain region info
    region_number = request.args.get('region', default=1, type=int)
    region_data = REGION_INFO.get(f"Region_{region_number}")

    start_latitude = region_data["StartLatitude"]
    end_latitude = region_data["EndLatitude"]
    start_longitude = region_data["StartLongitude"]
    end_longitude = region_data["EndLongitude"]

    print(f"Received request with parameters: startLat={end_latitude}, endLat={start_latitude}, startLong={end_longitude}, endLong={start_longitude}")

    # Get data based on parameters from database
    response = supabase.from_("PlasticMetadata").select('ID, ' \
    'StartLatitude, ' \
    'EndLatitude, ' \
    'StartLongitude, ' \
    'EndLongitude, '
    '"PlasticData"(Length, Colour, Type, PolymerType)').lt("StartLatitude", start_latitude).gt("EndLatitude", end_latitude).gt("StartLongitude", start_longitude).lt("EndLongitude", end_longitude).execute()

    items = []
    for data in response.data or []:
        plastic_data = data.get("PlasticData") or []

        # If data contains multiple plastics
        if isinstance(plastic_data, dict):
            plastic_data = [plastic_data]

        # Append plastic data
        for plastic in plastic_data or []:
            items.append({
                "metadata_id": data.get("ID"),
                "type": plastic.get("Type") or "",
                "polymer_type": plastic.get("PolymerType") or ""
            })
    
    print(f"Number of plastics: {len(items)}. Example: {items[0]}")

    return jsonify({"items": items, "count": len(items)})

@app.route('/getOceanConditions', methods=['GET'])
def get_ocean_conditions():

    # Obtain region info
    region_number = request.args.get('region', default=1, type=int)
    region_data = REGION_INFO.get(f"Region_{region_number}")

    bom_url = region_data["wind"]
    print(f"Fetching ocean conditions for Region_{region_number}: {bom_url}")

    # Used to send request to BOM
    headers = {
        'User-Agent': 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36'
    }

    # Obtain data
    response = requests.get(bom_url, headers=headers)
    data = response.json()

    # Get most recent observation data
    latest_data = data['observations']['data'][0]

    # Get specific data
    result = {
        "station": latest_data['name'],
        "temperature": latest_data['air_temp'],
        "wind_speed": latest_data['wind_spd_kmh'],
        "wind_direction": latest_data['wind_dir'],
        "pressure": latest_data['press']
    }

    print(result)

    return jsonify(result)

if __name__ == "__main__":
    app.run(debug=False)