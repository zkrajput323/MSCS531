using LocationTracker.Models;
using LocationTracker.Services;
using LocationTracker.Utilities;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace LocationTracker;

public partial class MainPage : ContentPage
{
    private DatabaseService _databaseService;
    private LocationService _locationService;
    private List<LocationData> _allLocations = new();

    public MainPage()
    {
        InitializeComponent();
        _databaseService = new DatabaseService();
        _locationService = new LocationService();
        _locationService.LocationUpdated += OnLocationUpdated;
        LoadLocationData();
    }

    private async void OnStartTrackingClicked(object sender, EventArgs e)
    {
        var hasPermission = await _locationService.CheckAndRequestLocationPermission();
        
        if (!hasPermission)
        {
            await DisplayAlert("Permission", "Location permission is required", "OK");
            return;
        }

        StartButton.IsEnabled = false;
        StopButton.IsEnabled = true;
        StatusLabel.Text = "Status: Tracking...";

        #pragma warning disable CS4014
        _locationService.StartTrackingLocation(_databaseService);
        #pragma warning restore CS4014
    }

    private void OnStopTrackingClicked(object sender, EventArgs e)
    {
        _locationService.StopTrackingLocation();
        StartButton.IsEnabled = true;
        StopButton.IsEnabled = false;
        StatusLabel.Text = "Status: Stopped";
    }

    private async void OnLocationUpdated(object? sender, LocationData location)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            LocationLabel.Text = $"Location: {location.Latitude:F4}, {location.Longitude:F4}";
            LoadLocationData();
        });
    }

    private async void OnRefreshViewClicked(object sender, EventArgs e)
    {
        LoadLocationData();
        await DisplayAlert("Success", "Heat map refreshed", "OK");
    }

    private async void OnClearDataClicked(object sender, EventArgs e)
    {
        var result = await DisplayAlert("Confirm", "Delete all location data?", "Yes", "No");
        
        if (result)
        {
            await _databaseService.DeleteAllLocations();
            _allLocations.Clear();
            LoadLocationData();
            LocationLabel.Text = "Location: Not tracked";
        }
    }

    private async void LoadLocationData()
    {
        _allLocations = await _databaseService.GetAllLocations();
        DataCountLabel.Text = $"Total points: {_allLocations.Count}";
        
        RedrawCanvases();
    }

    private void RedrawCanvases()
    {
        DrawHeatMap();
        DrawDataPoints();
    }

    private void DrawHeatMap()
    {
        var canvas = HeatMapCanvas;
        var width = canvas.Width;
        var height = canvas.Height;

        canvas.Drawable = new HeatMapDrawable(_allLocations, width, height);
    }

    private void DrawDataPoints()
    {
        var canvas = DataPointsCanvas;
        var width = canvas.Width;
        var height = canvas.Height;

        canvas.Drawable = new DataPointsDrawable(_allLocations, width, height);
    }

    // Custom drawable for heat map
    private class HeatMapDrawable : IDrawable
    {
        private List<LocationData> _locations;
        private double _width;
        private double _height;

        public HeatMapDrawable(List<LocationData> locations, double width, double height)
        {
            _locations = locations;
            _width = width;
            _height = height;
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            canvas.FillColor = Colors.WhiteSmoke;
            canvas.FillRectangle(dirtyRect);

            if (_locations.Count == 0)
            {
                canvas.FontColor = Colors.Gray;
                canvas.FontSize = 12;
                canvas.DrawString("No location data", 10, (float)_height / 2, 100, 20, HorizontalAlignment.Left, VerticalAlignment.Center);
                return;
            }

            var dataPoints = HeatMapGenerator.GetHeatMapDataPoints(_locations);
            var minLat = _locations.Min(l => l.Latitude);
            var maxLat = _locations.Max(l => l.Latitude);
            var minLng = _locations.Min(l => l.Longitude);
            var maxLng = _locations.Max(l => l.Longitude);

            var latRange = maxLat - minLat;
            var lngRange = maxLng - minLng;

            foreach (var point in dataPoints)
            {
                var x = ((point.Longitude - minLng) / lngRange) * (_width - 20) + 10;
                var y = (1 - (point.Latitude - minLat) / latRange) * (_height - 20) + 10;
                
                var color = HeatMapGenerator.GetColorFromIntensity(point.Intensity);
                var radius = 5 + point.Intensity * 15;

                canvas.FillColor = color;
                canvas.FillCircle((float)x, (float)y, (float)radius);
                
                canvas.StrokeColor = Colors.Black;
                canvas.StrokeSize = 1;
                canvas.DrawCircle((float)x, (float)y, (float)radius);
            }
        }
    }

    // Custom drawable for data points
    private class DataPointsDrawable : IDrawable
    {
        private List<LocationData> _locations;
        private double _width;
        private double _height;

        public DataPointsDrawable(List<LocationData> locations, double width, double height)
        {
            _locations = locations;
            _width = width;
            _height = height;
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            canvas.FillColor = Colors.WhiteSmoke;
            canvas.FillRectangle(dirtyRect);

            if (_locations.Count == 0)
            {
                canvas.FontColor = Colors.Gray;
                canvas.FontSize = 12;
                canvas.DrawString("No location data", 10, (float)_height / 2, 100, 20, HorizontalAlignment.Left, VerticalAlignment.Center);
                return;
            }

            var minLat = _locations.Min(l => l.Latitude);
            var maxLat = _locations.Max(l => l.Latitude);
            var minLng = _locations.Min(l => l.Longitude);
            var maxLng = _locations.Max(l => l.Longitude);

            var latRange = maxLat - minLat == 0 ? 1 : maxLat - minLat;
            var lngRange = maxLng - minLng == 0 ? 1 : maxLng - minLng;

            foreach (var location in _locations)
            {
                var x = ((location.Longitude - minLng) / lngRange) * (_width - 20) + 10;
                var y = (1 - (location.Latitude - minLat) / latRange) * (_height - 20) + 10;

                canvas.FillColor = Colors.DodgerBlue;
                canvas.FillCircle((float)x, (float)y, 4);

                canvas.StrokeColor = Colors.Navy;
                canvas.StrokeSize = 1;
                canvas.DrawCircle((float)x, (float)y, 4);
            }
        }
    }
}
