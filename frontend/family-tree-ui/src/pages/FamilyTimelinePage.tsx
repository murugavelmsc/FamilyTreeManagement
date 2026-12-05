import { Autocomplete, Box, Button, Chip, Stack, TextField, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient } from '../services/apiClient';

type FamilyOption = {
  id: string;
  familyName: string;
};

type FamilyEvent = {
  id: string;
  eventType: number;
  eventDate: string;
  title: string;
  description?: string;
  locationName?: string;
  location?: string;
  personName?: string;
};

const eventTypes = ['', 'Birth', 'Marriage', 'Divorce', 'Death', 'Graduation', 'Migration', 'Employment', 'Military Service', 'Anniversary', 'Family Reunion', 'Other'];

export default function FamilyTimelinePage() {
  const { t, language } = useLanguage();
  const locale = language === 'ta' ? 'ta-IN' : language === 'hi' ? 'hi-IN' : 'en-GB';
  const [searchParams] = useSearchParams();
  const requestedFamilyId = searchParams.get('familyId');
  const requestedPersonId = searchParams.get('personId');
  const [families, setFamilies] = useState<FamilyOption[]>([]);
  const [selectedFamily, setSelectedFamily] = useState<FamilyOption | null>(null);
  const [events, setEvents] = useState<FamilyEvent[]>([]);
  const [message, setMessage] = useState('');

  useEffect(() => {
    const loadFamilies = async () => {
      try {
        const response = await apiClient.get<FamilyOption[]>('/Families', { params: { pageNumber: 1, pageSize: 500 } });
        setFamilies(response.data);
      } catch {
        setMessage(t("Unable to load families."));
      }
    };
    void loadFamilies();
  }, []);

  const loadTimeline = async () => {
    if (!selectedFamily) {
      setMessage(t("Select a family to view its timeline."));
      return;
    }

    try {
      const response = requestedPersonId
        ? await apiClient.get<FamilyEvent[]>(`/FamilyEvents/person/${requestedPersonId}`)
        : await apiClient.get<FamilyEvent[]>(`/FamilyEvents/timeline/${selectedFamily.id}`, {
            params: { pageNumber: 1, pageSize: 500 }
          });
      setEvents([...response.data].sort((left, right) => new Date(left.eventDate).getTime() - new Date(right.eventDate).getTime()));
      setMessage('');
    } catch {
      setMessage(t("Unable to load the family timeline."));
    }
  };

  useEffect(() => {
    if (!requestedFamilyId || families.length === 0 || selectedFamily) return;
    const requestedFamily = families.find((family) => family.id === requestedFamilyId);
    if (requestedFamily) setSelectedFamily(requestedFamily);
  }, [families, requestedFamilyId, selectedFamily]);

  useEffect(() => {
    if (selectedFamily && requestedPersonId) void loadTimeline();
  }, [selectedFamily, requestedPersonId]);

  return (
    <PageCard title={t("Family Timeline")}>
      <Stack spacing={3}>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
          <Autocomplete
            options={families}
            value={selectedFamily}
            onChange={(_, value) => {
              setSelectedFamily(value);
              setEvents([]);
            }}
            getOptionLabel={(family) => family.familyName}
            isOptionEqualToValue={(option, value) => option.id === value.id}
            renderInput={(params) => <TextField {...params} label={t("Family Name")} />}
            fullWidth
          />
          <Button variant="contained" onClick={loadTimeline}>{t("Load Timeline")}</Button>
        </Stack>
        {message && <Typography color="error">{message}</Typography>}
        {events.length > 0 && (
          <Stack spacing={0} sx={{ position: 'relative', pl: { xs: 1, sm: 3 }, '&:before': { content: '""', position: 'absolute', left: { xs: 8, sm: 20 }, top: 8, bottom: 8, width: 2, bgcolor: 'primary.light' } }}>
            {events.map((event) => {
              const date = new Date(event.eventDate);
              return (
                <Stack key={event.id} direction="row" spacing={2} sx={{ position: 'relative', pb: 3 }}>
                  <Box sx={{ width: 14, height: 14, mt: 0.7, flexShrink: 0, borderRadius: '50%', bgcolor: 'primary.main', zIndex: 1 }} />
                  <Box sx={{ flex: 1, borderBottom: '1px solid', borderColor: 'divider', pb: 2 }}>
                    <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} alignItems={{ sm: 'center' }}>
                      <Typography variant="h6" component="span">{date.getFullYear()}</Typography>
                      <Chip size="small" label={t(eventTypes[event.eventType] || 'Event')} />
                      <Typography variant="body2" color="text.secondary">{date.toLocaleDateString(locale)}</Typography>
                    </Stack>
                    <Typography variant="body1" sx={{ mt: 0.5 }}>
                      {event.personName ? `${event.personName} ` : ''}{event.title}
                    </Typography>
                    {(event.locationName || event.location) && <Typography variant="body2" color="text.secondary">{event.locationName || event.location}</Typography>}
                    {event.description && <Typography variant="body2" color="text.secondary">{event.description}</Typography>}
                  </Box>
                </Stack>
              );
            })}
          </Stack>
        )}
        {!message && selectedFamily && events.length === 0 && <Typography color="text.secondary">{t("No events recorded for this family.")}</Typography>}
      </Stack>
    </PageCard>
  );
}
