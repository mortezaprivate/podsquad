import os
from supabase import create_client
from dotenv import load_dotenv
from flask import Flask, jsonify

app = Flask(__name__)

load_dotenv()

url = os.environ.get("SUPABASE_URL")
key = os.environ.get("SUPABASE_KEY")

supabase = create_client(url, key)

@app.route('/')
def get_plastic_data():

    TOP_LATITUDE = -39
    BOTTOM_LATITUDE = -42
    TOP_LONGITUDE = 164
    BOTTOM_LONGITUDE = 144

    response = supabase.from_("Plastic Metadata").select('ID, ' \
    'StartLatitude, ' \
    'EndLatitude, ' \
    'StartLongitude, ' \
    'EndLongitude, '
    '"Plastic Data"(Length, Colour, Type, PolymerType)').gt("EndLatitude", BOTTOM_LATITUDE).lt("StartLatitude", TOP_LATITUDE).gt("EndLongitude", BOTTOM_LONGITUDE).lt("StartLongitude", TOP_LONGITUDE).execute()

    return jsonify(response.data)

if __name__ == "__main__":
    app.run(debug=True)