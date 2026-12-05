import { Alert, Autocomplete, Box, Button, Chip, Divider, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient } from '../services/apiClient';

type PersonOption = { id: string; firstName: string; middleName?: string; lastName: string; displayName?: string };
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
const personName = (person: PersonOption) => person.displayName || [person.firstName, person.middleName, person.lastName].filter(Boolean).join(' ');

export default function LocationManagementPage() {
  const { t } = useLanguage();
  const [persons, setPersons] = useState<PersonOption[]>([]);
  const [person, setPerson] = useState<PersonOption | null>(null);
  const [form, setForm] = useState({ locationName: '', address: '', village: '', city: '', state: '', country: '', latitude: '', longitude: '', locationType: 'Residence' });
  const [locations, setLocations] = useState<LocationItem[]>([]);
  const [message, setMessage] = useState('');
  const [isLoading, setIsLoading] = useState(false);
  const [isSaving, setIsSaving] = useState(false);

  useEffect(() => {
    apiClient.get<PersonOption[]>('/Persons', { params: { pageNumber: 1, pageSize: 500 } })
      .then((response) => setPersons(response.data ?? []))
      .catch(() => setMessage(t("Unable to load family members.")));
  }, []);

  const loadLocations = async () => {
    if (!person) return;
    setIsLoading(true);
    try {
      const response = await apiClient.get<LocationItem[]>(`/Locations/person/${person.id}`);
      setLocations(response.data ?? []);
      setMessage('');
    } catch {
      setMessage(t("Unable to load this person’s locations."));
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    setLocations([]);
    if (person) void loadLocations();
  }, [person?.id]);

  const createLocation = async () => {
    if (!person || !form.locationName.trim()) {
      setMessage(t("Choose a person and enter a location name."));
      return;
    }
    setIsSaving(true);
    setMessage('');
    try {
      const personResponse = await apiClient.get<{ familyId: string }>(`/Persons/${person.id}`);
      await apiClient.post('/Locations', {
        familyId: personResponse.data.familyId,
        personId: person.id,
        ...form,
        latitude: form.latitude ? Number(form.latitude) : null,
        longitude: form.longitude ? Number(form.longitude) : null
      });
      setForm({ locationName: '', address: '', village: '', city: '', state: '', country: '', latitude: '', longitude: '', locationType: 'Residence' });
      await loadLocations();
      setMessage(t("Location added successfully."));
    } catch {
      setMessage(t("Unable to add this location. Please check the details and try again."));
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <PageCard title={t("Location Management")}>
      <Stack spacing={3}>
        <Box>
          <Typography variant="body2" color="text.secondary">
            Record important places in a family member’s life, including homes, birthplaces and migration history.
          </Typography>
        </Box>
        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', md: 'minmax(240px, 0.8fr) 1.2fr' }, gap: 2 }}>
          <Autocomplete
            options={persons}
            value={person}
            onChange={(_, value) => setPerson(value)}
            getOptionLabel={personName}
            isOptionEqualToValue={(option, value) => option.id === value.id}
            renderInput={(params) => <TextField {...params} label={t("Family member")} placeholder={t("Search by name")} />}
          />
          <TextField
            label={t("Location name")}
            value={form.locationName}
            onChange={(event) => setForm({ ...form, locationName: event.target.value })}
            placeholder={t("e.g. Ancestral home")}
            fullWidth
          />
        </Box>
        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2 }}>
          <TextField select label={t("Location type")} value={form.locationType} onChange={(event) => setForm({ ...form, locationType: event.target.value })} fullWidth>
            {locationTypes.map((type) => <MenuItem key={type} value={type}>{t(type.replace(/([A-Z])/g, ' $1').trim())}</MenuItem>)}
          </TextField>
          <TextField label={t("Street address")} value={form.address} onChange={(event) => setForm({ ...form, address: event.target.value })} fullWidth />
        </Box>
        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: 'repeat(2, 1fr)' }, gap: 2 }}>
          <TextField label={t("Village / Town")} value={form.village} onChange={(event) => setForm({ ...form, village: event.target.value })} fullWidth />
          <TextField label={t("City")} value={form.city} onChange={(event) => setForm({ ...form, city: event.target.value })} fullWidth />
          <TextField label={t("State / Region")} value={form.state} onChange={(event) => setForm({ ...form, state: event.target.value })} fullWidth />
          <TextField label={t("Country")} value={form.country} onChange={(event) => setForm({ ...form, country: event.target.value })} fullWidth />
        </Box>
        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2 }}>
          <TextField label={t("Latitude")} type="number" value={form.latitude} onChange={(event) => setForm({ ...form, latitude: event.target.value })} fullWidth />
          <TextField label={t("Longitude")} type="number" value={form.longitude} onChange={(event) => setForm({ ...form, longitude: event.target.value })} fullWidth />
        </Box>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.25}>
          <Button variant="contained" onClick={() => void createLocation()} disabled={isSaving || !person || !form.locationName.trim()}>
            {isSaving ? 'Saving…' : 'Add location'}
          </Button>
          <Button variant="outlined" onClick={() => void loadLocations()} disabled={!person || isLoading}>
            {isLoading ? 'Refreshing…' : 'Refresh locations'}
          </Button>
        </Stack>
        {message && <Alert severity={message.startsWith('Unable') ? 'error' : 'success'}>{message}</Alert>}
        <Divider />
        <Stack direction="row" justifyContent="space-between" alignItems="center">
          <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>{t("Recorded places")}</Typography>
          <Chip size="small" label={locations.length} />
        </Stack>
        {locations.length ? locations.map((location) => (
          <Paper key={location.id} variant="outlined" sx={{ p: 1.75, borderRadius: 2 }}>
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} alignItems={{ sm: 'center' }}>
              <Chip size="small" label={(location.locationType || 'Location').replace(/([A-Z])/g, ' $1').trim()} />
              <Box sx={{ flex: 1, minWidth: 0 }}>
                <Typography variant="body2" sx={{ fontWeight: 700 }}>{location.locationName}</Typography>
                <Typography variant="caption" color="text.secondary">{[location.village, location.city, location.state, location.country].filter(Boolean).join(', ') || 'Address not recorded'}</Typography>
              </Box>
              {location.latitude != null && location.longitude != null && <Typography variant="caption" color="text.secondary">{t("Geocoded")}</Typography>}
            </Stack>
          </Paper>
        )) : (
          <Box sx={{ py: 3, textAlign: 'center', border: '1px dashed', borderColor: 'divider', borderRadius: 2 }}>
            <Typography variant="body2" color="text.secondary">{person ? 'No locations have been added for this person yet.' : 'Choose a family member to view their recorded places.'}</Typography>
          </Box>
        )}
      </Stack>
    </PageCard>
  );
}
