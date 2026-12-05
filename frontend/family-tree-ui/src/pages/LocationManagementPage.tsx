import { Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useState } from 'react';
import PageCard from '../components/PageCard';
import { apiClient } from '../services/apiClient';

type LocationItem = {
  id: string;
  locationName: string;
  village?: string;
  city?: string;
  state?: string;
  country?: string;
  latitude?: number;
  longitude?: number;
  locationType?: string;
};

const locationTypes = ['BirthPlace', 'Residence', 'MarriagePlace', 'DeathPlace', 'Migration'];

export default function LocationManagementPage() {
  const [personId, setPersonId] = useState('');
  const [form, setForm] = useState({ locationName: '', address: '', village: '', city: '', state: '', country: '', latitude: '', longitude: '', locationType: 'Residence' });
  const [locations, setLocations] = useState<LocationItem[]>([]);
  const [message, setMessage] = useState('');

  const loadLocations = async () => {
    if (!personId) return;
    try {
      const response = await apiClient.get<LocationItem[]>(`/Locations/person/${personId}`);
      setLocations(response.data);
      setMessage('');
    } catch {
      setMessage('Unable to load locations.');
    }
  };

  const createLocation = async () => {
    if (!personId || !form.locationName) {
      setMessage('Person ID and location name are required.');
      return;
    }
    try {
      const person = await apiClient.get<{ familyId: string }>(`/Persons/${personId}`);
      await apiClient.post('/Locations', {
        familyId: person.data.familyId,
        personId,
        ...form,
        latitude: form.latitude ? Number(form.latitude) : null,
        longitude: form.longitude ? Number(form.longitude) : null
      });
      setMessage('Location created successfully.');
      await loadLocations();
    } catch {
      setMessage('Unable to create location.');
    }
  };

  return (
    <PageCard title="Location Management">
      <Stack spacing={2}>
        <TextField label="Person ID" value={personId} onChange={(event) => setPersonId(event.target.value)} fullWidth />
        <TextField label="Location name" value={form.locationName} onChange={(event) => setForm({ ...form, locationName: event.target.value })} fullWidth />
        <TextField select label="Location type" value={form.locationType} onChange={(event) => setForm({ ...form, locationType: event.target.value })} fullWidth>
          {locationTypes.map((type) => <MenuItem key={type} value={type}>{type}</MenuItem>)}
        </TextField>
        <TextField label="Address" value={form.address} onChange={(event) => setForm({ ...form, address: event.target.value })} fullWidth />
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
          <TextField label="Village" value={form.village} onChange={(event) => setForm({ ...form, village: event.target.value })} fullWidth />
          <TextField label="City" value={form.city} onChange={(event) => setForm({ ...form, city: event.target.value })} fullWidth />
          <TextField label="State" value={form.state} onChange={(event) => setForm({ ...form, state: event.target.value })} fullWidth />
          <TextField label="Country" value={form.country} onChange={(event) => setForm({ ...form, country: event.target.value })} fullWidth />
        </Stack>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
          <TextField label="Latitude" type="number" value={form.latitude} onChange={(event) => setForm({ ...form, latitude: event.target.value })} fullWidth />
          <TextField label="Longitude" type="number" value={form.longitude} onChange={(event) => setForm({ ...form, longitude: event.target.value })} fullWidth />
        </Stack>
        <Stack direction="row" spacing={1}>
          <Button variant="contained" onClick={createLocation}>Add Location</Button>
          <Button variant="outlined" onClick={loadLocations}>Load Person Locations</Button>
        </Stack>
        {locations.map((location) => (
          <Typography key={location.id} variant="body2">
            {location.locationType}: {location.locationName} {location.city ? `, ${location.city}` : ''} {location.country ? `, ${location.country}` : ''}
          </Typography>
        ))}
        {message && <Typography color={message.startsWith('Unable') ? 'error' : 'success'}>{message}</Typography>}
      </Stack>
    </PageCard>
  );
}
