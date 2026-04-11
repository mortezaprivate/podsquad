import geopandas as gpd
import pandas as pd


def process_geojson_file(file_path: str) -> list[dict]:
    """
    Extracts the information from the GeoJSON file into a new structure with the latitude and longitude.

    Parameters:
        - The path to the GeoJSON file.

    Returns:
        - A list of dictionaries containing information from each area.

    Note:
        - If the latitude and longitude coordinates are inland, this implies the area covered is very large and across multiple coasts.

    """
    # Read the GeoJSON file
    data = gpd.read_file(file_path)

    # Find the center of the geometry shapes
    data['centroid'] = data.geometry.centroid

    result = []

    # Extract data from the file
    for row in data.iterrows():
        result.append({
            "ID": row[1]['Id'],
            "Intensity": row[1]['RelativeIntensity'],
            "Latitude": row[1]['centroid'].y,
            "Longitude": row[1]['centroid'].x,
            "Range": row[1]['Range'],
            "Units": row[1]['Units'],
            "Season": row[1]['Season']
        })

    # Return data
    return result


def create_csv_file(file_path: str, save_path: str) -> None:
    """
    Creates a CSV file from the GeoJSON data.
    
    Parameters:
        - The path to the GeoJSON file.
        - The path to save the CSV file (with the .csv extension).

    Returns:
        - None
    """
    # Obtain data
    try:
        data = process_geojson_file(file_path)
        print(f"GeoJSON file sucessfully processed at: {save_path}")
    except Exception as e: 
        print(f"An error occurred while trying to process the GeoJSON file. {e}")
        return

    # Convert to DataFrame
    df = pd.DataFrame(data)

    # Save to CSV file
    df.to_csv(save_path, index=False)
    print(f"CSV file created successfully at: {save_path}")





if __name__ == "__main__":
    create_csv_file("aaa.geojson", "output.csv")




# Add error handling
