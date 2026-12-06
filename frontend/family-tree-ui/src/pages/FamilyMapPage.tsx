import { Alert, Autocomplete, Box, Button, Chip, Paper, Stack, TextField, Typography } from '@mui/material';
import { useEffect, useMemo, useState } from 'react';
import { MapContainer, Marker, Popup, TileLayer, Polyline, useMap } from 'react-leaflet';
import L from 'leaflet';
import 'leaflet/dist/leaflet.css';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient } from '../services/apiClient';

type FamilyOption = { id: string; familyName: string };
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
  BirthPlace: '#47789a',
  MarriagePlace: '#a66f4f',
  Migration: '#ad773c',
  Residence: '#38815f',
  DeathPlace: '#78827b'
};

function MapViewport({ positions }: { positions: [number, number][] }) {
  const map = useMap();
  useEffect(() => {
    if (positions.length > 0) map.fitBounds(L.latLngBounds(positions), { padding: [32, 32] });
  }, [map, positions]);
  return null;
}

function createMarkerIcon(locationType?: string) {
  const color = markerColors[locationType || ''] || '#65736b';
  return L.divIcon({
    className: 'family-map-marker',
    html: `<span style="display:block;width:18px;height:18px;border-radius:50%;background:${color};border:3px solid white;box-shadow:0 1px 5px rgba(0,0,0,.2)"></span>`,
    iconSize: [24, 24],
    iconAnchor: [12, 12]
  });
}

export default function FamilyMapPage() {
  const { t } = useLanguage();
  const [families, setFamilies] = useState<FamilyOption[]>([]);
  const [family, setFamily] = useState<FamilyOption | null>(null);
  const [locations, setLocations] = useState<LocationItem[]>([]);
  const [message, setMessage] = useState('');
  const [isLoading, setIsLoading] = useState(false);

  useEffect(() => {
    apiClient.get<FamilyOption[]>('/Families', { params: { pageNumber: 1, pageSize: 500 } })
      .then((response) => setFamilies(response.data ?? []))
      .catch(() => setMessage(t("Unable to load your families.")));
  }, []);

  const loadMap = async () => {
    if (!family) {
      setMessage(t("Choose a family to view its locations."));
      return;
    }
    setIsLoading(true);
    setMessage('');
    try {
      const response = await apiClient.get<LocationItem[]>(`/Locations/family/${family.id}/migration-map`);
      setLocations((response.data ?? []).filter((location) => location.latitude != null && location.longitude != null));
    } catch {
      setMessage(t("Unable to load family locations. Please try again."));
    } finally {
      setIsLoading(false);
    }
  };

  const positions = useMemo<[number, number][]>(
    () => locations.map((location) => [location.latitude!, location.longitude!]),
    [locations]
  );
  const center = positions[0] || [20, 0];

  return (
    <PageCard title={t("Family Map")}>
      <Stack spacing={2.5}>
        <Box>
          <Typography variant="body2" color="text.secondary">
            Explore the places connected to your family history, from birthplaces to later homes and migrations.
          </Typography>
        </Box>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5} alignItems={{ sm: 'flex-start' }}>
          <Autocomplete
            options={families}
            value={family}
            onChange={(_, value) => { setFamily(value); setLocations([]); setMessage(''); }}
            getOptionLabel={(option) => option.familyName}
            isOptionEqualToValue={(option, value) => option.id === value.id}
            fullWidth
            renderInput={(params) => <TextField {...params} label={t("Select family")} placeholder={t("Search family names")} />}
          />
          <Button variant="contained" onClick={() => void loadMap()} disabled={!family || isLoading} sx={{ minWidth: 132, minHeight: 42 }}>
            {isLoading ? 'Loading…' : 'Load map'}
          </Button>
        </Stack>
        {message && <Alert severity={message.startsWith('Unable') ? 'error' : 'info'}>{message}</Alert>}
        <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap" alignItems="center">
          {Object.entries(markerColors).map(([type, color]) => (
            <Chip key={type} size="small" label={type.replace(/([A-Z])/g, ' $1').trim()} sx={{ '& .MuiChip-label': { borderLeft: `3px solid ${color}`, ml: 0.25 } }} />
          ))}
          {locations.length > 0 && <Typography variant="caption" color="text.secondary" sx={{ ml: 'auto' }}>{locations.length} mapped {locations.length === 1 ? 'place' : 'places'}</Typography>}
        </Stack>
        <Box sx={{ height: { xs: 360, md: 520 }, width: '100%', overflow: 'hidden', borderRadius: 2, border: '1px solid', borderColor: 'divider', bgcolor: '#edf2ed' }}>
          <MapContainer center={center as [number, number]} zoom={locations.length ? 4 : 2} scrollWheelZoom style={{ height: '100%', width: '100%' }}>
            <MapViewport positions={positions} />
            <TileLayer attribution='&copy; OpenStreetMap contributors' url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png" />
            {locations.map((location) => (
              <Marker key={location.id} position={[location.latitude!, location.longitude!]} icon={createMarkerIcon(location.locationType)}>
                <Popup>
                  <strong>{location.locationName}</strong><br />
                  {location.locationType || 'Location'}<br />
                  {[location.village, location.city, location.state, location.country].filter(Boolean).join(', ')}
                </Popup>
              </Marker>
            ))}
            {positions.length > 1 && <Polyline positions={positions} pathOptions={{ color: '#71877a', weight: 2, dashArray: '6 7' }} />}
          </MapContainer>
        </Box>
        {locations.length > 0 ? (
          <Stack spacing={1}>
            <Typography variant="subtitle2" sx={{ fontWeight: 700 }}>{t("Mapped places")}</Typography>
            {locations.map((location) => (
              <Paper key={location.id} variant="outlined" sx={{ p: 1.5, borderRadius: 2, display: 'flex', alignItems: { sm: 'center' }, flexDirection: { xs: 'column', sm: 'row' }, gap: 1.25 }}>
                <Chip size="small" label={(location.locationType || 'Location').replace(/([A-Z])/g, ' $1').trim()} />
                <Box sx={{ flex: 1, minWidth: 0 }}>
                  <Typography variant="body2" sx={{ fontWeight: 700 }}>{location.locationName}</Typography>
                  <Typography variant="caption" color="text.secondary">{[location.city, location.state, location.country].filter(Boolean).join(', ') || 'Address not recorded'}</Typography>
                </Box>
                {location.residenceStartDate && <Typography variant="caption" color="text.secondary">{new Date(location.residenceStartDate).getFullYear()}</Typography>}
              </Paper>
            ))}
          </Stack>
        ) : (
          <Box sx={{ py: 3, textAlign: 'center', border: '1px dashed', borderColor: 'divider', borderRadius: 2 }}>
            <Typography variant="body2" color="text.secondary">
              {family ? 'No geocoded locations found for this family yet.' : 'Select a family to display its places on the map.'}
            </Typography>
          </Box>
        )}
      </Stack>
    </PageCard>
  );
}
