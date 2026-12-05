import { Box, Button, Chip, Stack, TextField, Typography } from '@mui/material';
import { useMemo, useState } from 'react';
import { MapContainer, Marker, Popup, TileLayer, Polyline, useMap } from 'react-leaflet';
import L from 'leaflet';
import 'leaflet/dist/leaflet.css';
import PageCard from '../components/PageCard';
import { apiClient } from '../services/apiClient';

type LocationItem = {
  id: string;
  locationName: string;
  address?: string;
  village?: string;
  city?: string;
  state?: string;
  country?: string;
  latitude?: number;
  longitude?: number;
  locationType?: string;
  residenceStartDate?: string;
};

const markerColors: Record<string, string> = {
  BirthPlace: '#1976d2',
  MarriagePlace: '#c2185b',
  Migration: '#ed6c02',
  Residence: '#2e7d32',
  DeathPlace: '#616161'
};

function MapViewport({ positions }: { positions: [number, number][] }) {
  const map = useMap();
  if (positions.length > 0) {
    const bounds = L.latLngBounds(positions);
    map.fitBounds(bounds, { padding: [32, 32] });
  }
  return null;
}

function createMarkerIcon(locationType?: string) {
  const color = markerColors[locationType || ''] || '#455a64';
  return L.divIcon({
    className: 'family-map-marker',
    html: `<span style="display:block;width:18px;height:18px;border-radius:50%;background:${color};border:3px solid white;box-shadow:0 1px 5px rgba(0,0,0,.45)"></span>`,
    iconSize: [24, 24],
    iconAnchor: [12, 12]
  });
}

export default function FamilyMapPage() {
  const [familyId, setFamilyId] = useState('');
  const [locations, setLocations] = useState<LocationItem[]>([]);
  const [message, setMessage] = useState('');

  const loadMap = async () => {
    if (!familyId) {
      setMessage('Enter a family ID to load the map.');
      return;
    }
    try {
      const response = await apiClient.get<LocationItem[]>(`/Locations/family/${familyId}/migration-map`);
      setLocations(response.data.filter((location) => location.latitude != null && location.longitude != null));
      setMessage('');
    } catch {
      setMessage('Unable to load family locations.');
    }
  };

  const positions = useMemo<[number, number][]>(
    () => locations.map((location) => [location.latitude!, location.longitude!]),
    [locations]
  );
  const center = positions[0] || [20, 0];

  return (
    <PageCard title="Family Map">
      <Stack spacing={2}>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
          <TextField label="Family ID" value={familyId} onChange={(event) => setFamilyId(event.target.value)} fullWidth />
          <Button variant="contained" onClick={loadMap}>Load Map</Button>
        </Stack>
        {message && <Typography color="error">{message}</Typography>}
        <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
          {Object.entries(markerColors).map(([type, color]) => <Chip key={type} label={type} sx={{ borderLeft: `14px solid ${color}` }} />)}
        </Stack>
        <Box sx={{ height: { xs: 420, md: 560 }, width: '100%', overflow: 'hidden', borderRadius: 1 }}>
          <MapContainer center={center as [number, number]} zoom={locations.length ? 4 : 2} scrollWheelZoom style={{ height: '100%', width: '100%' }}>
            <MapViewport positions={positions} />
            <TileLayer attribution='&copy; OpenStreetMap contributors' url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png" />
            {locations.map((location) => (
              <Marker
                key={location.id}
                position={[location.latitude!, location.longitude!]}
                icon={createMarkerIcon(location.locationType)}
              >
                <Popup>
                  <strong>{location.locationName}</strong><br />
                  {location.locationType || 'Location'}<br />
                  {[location.village, location.city, location.state, location.country].filter(Boolean).join(', ')}
                </Popup>
              </Marker>
            ))}
            {positions.length > 1 && <Polyline positions={positions} pathOptions={{ color: '#455a64', weight: 3, dashArray: '8 8' }} />}
          </MapContainer>
        </Box>
        {locations.map((location) => (
          <Stack key={location.id} direction={{ xs: 'column', sm: 'row' }} spacing={1} alignItems={{ sm: 'center' }} sx={{ borderBottom: '1px solid', borderColor: 'divider', pb: 1 }}>
            <Chip size="small" label={location.locationType || 'Location'} />
            <Typography>{location.locationName}</Typography>
            <Typography variant="body2" color="text.secondary">{[location.city, location.country].filter(Boolean).join(', ')}</Typography>
            {location.residenceStartDate && <Typography variant="body2" color="text.secondary">{new Date(location.residenceStartDate).getFullYear()}</Typography>}
          </Stack>
        ))}
        {!message && locations.length === 0 && <Typography color="text.secondary">No geocoded locations loaded.</Typography>}
      </Stack>
    </PageCard>
  );
}
