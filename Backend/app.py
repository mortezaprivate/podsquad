import os
import requests
from supabase import create_client
from dotenv import load_dotenv
from flask import Flask, jsonify, request

app = Flask(__name__)

load_dotenv()

url = os.environ.get("SUPABASE_URL")
key = os.environ.get("SUPABASE_KEY")

supabase = create_client(url, key)

BOM_URLS = {
    'Region_1': 'https://www.bom.gov.au/fwo/IDQ60801/IDQ60801.94299.json', # Willis Island
    'Region_2': 'https://www.bom.gov.au/fwo/IDQ60801/IDQ60801.94379.json', # Gannett Cay
    'Region_3': 'https://www.bom.gov.au/fwo/IDN60801/IDN60801.94939.json', # Montague Island
    'Region_4': 'https://www.bom.gov.au/fwo/IDT60801/IDT60801.94987.json', # Friendly Beaches
    'Region_5': 'https://www.bom.gov.au/fwo/IDT60803/IDT60803.94998.json' # Macquarie Island
}

@app.route('/getPlasticData', methods=['GET'])
def get_plastic_data():

    # Get parameters from unity
    top_latitude = request.args.get('maxLat', type=float)
    bottom_latitude = request.args.get('minLat', type=float)
    top_longitude = request.args.get('maxLon', type=float)
    bottom_longitude = request.args.get('minLon', type=float)

    print(f"Received request with parameters: maxLat={top_latitude}, minLat={bottom_latitude}, maxLon={top_longitude}, minLon={bottom_longitude}")

    # Get data based on parameters from database
    response = supabase.from_("PlasticMetadata").select('ID, ' \
    'StartLatitude, ' \
    'EndLatitude, ' \
    'StartLongitude, ' \
    'EndLongitude, '
    '"PlasticData"(Length, Colour, Type, PolymerType)').gt("EndLatitude", bottom_latitude).lt("StartLatitude", top_latitude).gt("EndLongitude", bottom_longitude).lt("StartLongitude", top_longitude).execute()

    return jsonify({"items": response.data})

@app.route('/getOceanConditions')
def get_ocean_conditions():
    region = request.args.get('region', default=1, type=int)
    bom_url = BOM_URLS.get(f"Region_{region}", BOM_URLS["Region_1"])
    print(f"Fetching ocean conditions for Region_{region}: {bom_url}")

    headers = {
        'User-Agent': 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36'
    }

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

    return jsonify(result)
    

if __name__ == "__main__":
    app.run(debug=True)
