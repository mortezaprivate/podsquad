import os
from supabase import create_client
from dotenv import load_dotenv
from flask import Flask, jsonify, request
import json

app = Flask(__name__)

load_dotenv()

url = os.environ.get("SUPABASE_URL")
key = os.environ.get("SUPABASE_KEY")

supabase = create_client(url, key)

@app.route('/getPlasticData', methods=['GET'])
def get_plastic_data():

    top_latitude = request.args.get('maxLat', type=float)
    bottom_latitude = request.args.get('minLat', type=float)
    top_longitude = request.args.get('maxLon', type=float)
    bottom_longitude = request.args.get('minLon', type=float)

    print(f"Received request with parameters: maxLat={top_latitude}, minLat={bottom_latitude}, maxLon={top_longitude}, minLon={bottom_longitude}")

    response = supabase.from_("PlasticMetadata").select('ID, ' \
    'StartLatitude, ' \
    'EndLatitude, ' \
    'StartLongitude, ' \
    'EndLongitude, '
    '"PlasticData"(Length, Colour, Type, PolymerType)').gt("EndLatitude", bottom_latitude).lt("StartLatitude", top_latitude).gt("EndLongitude", bottom_longitude).lt("StartLongitude", top_longitude).limit(10).execute()

    return jsonify({"items": response.data})

if __name__ == "__main__":
    app.run(debug=True)