import os
from supabase import create_client
from dotenv import load_dotenv
from flask import Flask, jsonify

app = Flask(__name__)

load_dotenv()

url = os.environ.get("SUPABASE_URL")
key = os.environ.get("SUPABASE_KEY")

supabase = create_client(url, key)

@app.route('/test')
def test():
    response = supabase.table("Offshore Petroleum Well").select("*").limit(3).execute()

    example_data = {
        "ID": response.data[0]["OBJECTID"],
        "Well Name": response.data[0]["WellName"],
        "Rig Type": response.data[0]["Rig"],
        "Latitude": response.data[0]["y"],
        "Longitude": response.data[0]["x"]
    }

    return jsonify(example_data)

if __name__ == "__main__":
    app.run(debug=True)