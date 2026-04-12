import os
from supabase import create_client
from dotenv import load_dotenv

load_dotenv()

url = os.environ.get("SUPABASE_URL")
key = os.environ.get("SUPABASE_KEY")

supabase = create_client(url, key)

def get_table_data():
    response = supabase.table("Plastic Data").select("*").limit(10).execute()
    return response.data

if __name__ == "__main__":
    data = get_table_data()
    print(data)