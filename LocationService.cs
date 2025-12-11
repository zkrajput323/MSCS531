using LocationTracker.Models;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Devices.Sensors;

namespace LocationTracker.Services
{
    public class LocationService
    {
        private CancellationTokenSource? _cancelTokenSource;
        private bool _isCheckingLocation;

        public event EventHandler<LocationData>? LocationUpdated;

        public LocationService()
        {
            _isCheckingLocation = false;
        }

        public async Task<bool> CheckAndRequestLocationPermission()
        {
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            
            if (status != PermissionStatus.Granted)
            {
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            }

            return status == PermissionStatus.Granted;
        }

        public async Task<LocationData?> GetCurrentLocation()
        {
            try
            {
                var hasPermission = await CheckAndRequestLocationPermission();
                if (!hasPermission)
                    return null;

                var location = await Location.Default.GetLocationAsync(
                    new GeolocationRequest(
                        GeolocationAccuracy.Best,
                        TimeSpan.FromSeconds(10)));

                if (location == null)
                    return null;

                return new LocationData
                {
                    Latitude = location.Latitude,
                    Longitude = location.Longitude,
                    Accuracy = location.Accuracy ?? 0,
                    Altitude = location.Altitude ?? 0,
                    Speed = location.Speed ?? 0,
                    Timestamp = location.Timestamp.UtcDateTime
                };
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Unable to get location: {ex.Message}");
                return null;
            }
        }

        public async Task StartTrackingLocation(DatabaseService dbService)
        {
            if (_isCheckingLocation)
                return;

            _isCheckingLocation = true;
            _cancelTokenSource = new CancellationTokenSource();

            try
            {
                while (!_cancelTokenSource.Token.IsCancellationRequested)
                {
                    var location = await GetCurrentLocation();
                    if (location != null)
                    {
                        await dbService.SaveLocation(location);
                        LocationUpdated?.Invoke(this, location);
                    }

                    await Task.Delay(5000, _cancelTokenSource.Token);
                }
            }
            catch (OperationCanceledException)
            {
                Debug.WriteLine("Location tracking cancelled");
            }
            finally
            {
                _isCheckingLocation = false;
            }
        }

        public void StopTrackingLocation()
        {
            _cancelTokenSource?.Cancel();
            _isCheckingLocation = false;
        }

        public bool IsTracking => _isCheckingLocation;
    }
}
