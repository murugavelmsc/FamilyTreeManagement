import { Alert, Autocomplete, Box, Button, Chip, Divider, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { useEffect, useMemo, useState } from 'react';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient, getApiErrorMessage } from '../services/apiClient';

type FamilyOption = { id: string; familyName: string };
type PersonOption = { id: string; firstName: string; middleName?: string; lastName: string; displayName?: string };
type FamilyEvent = {
  id: string;
  familyId: string;
  personId?: string | null;
  personName?: string;
  eventType: number;
  eventDate: string;
  title: string;
  location?: string | null;
  description?: string | null;
};
type EventDraft = {
  personId: string;
  eventType: number;
  eventDate: string;
  title: string;
  location: string;
  description: string;
};

const eventTypes = [
  { value: 1, label: 'Birth' }, { value: 2, label: 'Marriage' },
  { value: 3, label: 'Divorce' }, { value: 4, label: 'Death' },
  { value: 5, label: 'Graduation' }, { value: 6, label: 'Migration' },
  { value: 7, label: 'Employment' }, { value: 8, label: 'Military Service' },
  { value: 9, label: 'Anniversary' }, { value: 10, label: 'Family Reunion' },
  { value: 11, label: 'Other' }
];
const emptyDraft = (): EventDraft => ({ personId: '', eventType: 11, eventDate: new Date().toISOString().slice(0, 10), title: '', location: '', description: '' });
const fullName = (person: PersonOption) => person.displayName || [person.firstName, person.middleName, person.lastName].filter(Boolean).join(' ');

export default function FamilyEventManagementPage() {
  const { t, language } = useLanguage();
  const locale = language === 'ta' ? 'ta-IN' : language === 'hi' ? 'hi-IN' : 'en-GB';
  const [families, setFamilies] = useState<FamilyOption[]>([]);
  const [family, setFamily] = useState<FamilyOption | null>(null);
  const [people, setPeople] = useState<PersonOption[]>([]);
  const [events, setEvents] = useState<FamilyEvent[]>([]);
  const [draft, setDraft] = useState<EventDraft>(emptyDraft);
  const [editing, setEditing] = useState<string | null>(null);
  const [search, setSearch] = useState('');
  const [typeFilter, setTypeFilter] = useState('all');
  const [periodFilter, setPeriodFilter] = useState('all');
  const [message, setMessage] = useState('');
  const [error, setError] = useState(false);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    apiClient.get<FamilyOption[]>('/Families', { params: { pageNumber: 1, pageSize: 500 } })
      .then(response => setFamilies(response.data ?? []))
      .catch(err => { setError(true); setMessage(getApiErrorMessage(err)); });
  }, []);

  const loadFamilyData = async (selected: FamilyOption | null) => {
    setFamily(selected);
    setEvents([]);
    setPeople([]);
    setEditing(null);
    setDraft(emptyDraft());
    setMessage('');
    if (!selected) return;
    try {
      const [peopleResponse, eventsResponse] = await Promise.all([
        apiClient.get<PersonOption[]>(`/Persons/family/${selected.id}`),
        apiClient.get<FamilyEvent[]>(`/FamilyEvents/family/${selected.id}`, { params: { pageNumber: 1, pageSize: 500, sortBy: 'eventDate' } })
      ]);
      setPeople(peopleResponse.data ?? []);
      setEvents(eventsResponse.data ?? []);
    } catch (err) {
      setError(true);
      setMessage(getApiErrorMessage(err));
    }
  };

  const filteredEvents = useMemo(() => {
    const now = new Date();
    now.setHours(0, 0, 0, 0);
    return events.filter(event => {
      const matchesType = typeFilter === 'all' || event.eventType === Number(typeFilter);
      const date = new Date(event.eventDate);
      const matchesPeriod = periodFilter === 'all' ||
        (periodFilter === 'upcoming' && date >= now) ||
        (periodFilter === 'past' && date < now);
      const haystack = [event.title, event.description, event.location, event.personName, eventTypes.find(type => type.value === event.eventType)?.label].join(' ').toLowerCase();
      return matchesType && matchesPeriod && haystack.includes(search.toLowerCase());
    }).sort((a, b) => new Date(a.eventDate).getTime() - new Date(b.eventDate).getTime());
  }, [events, periodFilter, search, typeFilter]);

  const startEdit = (event: FamilyEvent) => {
    setEditing(event.id);
    setDraft({
      personId: event.personId ?? '',
      eventType: event.eventType,
      eventDate: event.eventDate.slice(0, 10),
      title: event.title,
      location: event.location ?? '',
      description: event.description ?? ''
    });
    setMessage('');
    window.scrollTo({ top: 0, behavior: 'smooth' });
  };

  const resetForm = () => { setEditing(null); setDraft(emptyDraft()); };

  const saveEvent = async () => {
    if (!family || !draft.title.trim() || !draft.eventDate) {
      setError(true);
      setMessage(t('Choose a family and enter an event title and date.'));
      return;
    }
    setSaving(true);
    setError(false);
    try {
      const payload = {
        familyId: family.id,
        personId: draft.personId || null,
        eventType: draft.eventType,
        eventDate: new Date(`${draft.eventDate}T12:00:00`).toISOString(),
        title: draft.title.trim(),
        location: draft.location.trim() || null,
        description: draft.description.trim() || null
      };
      if (editing) {
        await apiClient.put(`/FamilyEvents/${editing}`, { ...payload, id: editing });
        setMessage(t('Family event updated.'));
      } else {
        await apiClient.post('/FamilyEvents', payload);
        setMessage(t('Family event created.'));
      }
      resetForm();
      const response = await apiClient.get<FamilyEvent[]>(`/FamilyEvents/family/${family.id}`, { params: { pageNumber: 1, pageSize: 500, sortBy: 'eventDate' } });
      setEvents(response.data ?? []);
    } catch (err) {
      setError(true);
      setMessage(getApiErrorMessage(err));
    } finally {
      setSaving(false);
    }
  };

  const deleteEvent = async (event: FamilyEvent) => {
    if (!window.confirm(t('Delete this family event?'))) return;
    try {
      await apiClient.delete(`/FamilyEvents/${event.id}`);
      setEvents(current => current.filter(item => item.id !== event.id));
      if (editing === event.id) resetForm();
      setMessage(t('Family event deleted.'));
      setError(false);
    } catch (err) {
      setError(true);
      setMessage(getApiErrorMessage(err));
    }
  };

  return (
    <PageCard title={t('Family Event Management')}>
      <Stack spacing={3}>
        <Typography color="text.secondary">
          {t('Create and maintain family celebrations, milestones and important dates in one shared event register.')}
        </Typography>
        <Autocomplete
          options={families}
          value={family}
          onChange={(_, value) => void loadFamilyData(value)}
          getOptionLabel={option => option.familyName}
          isOptionEqualToValue={(option, value) => option.id === value.id}
          renderInput={params => <TextField {...params} label={t('Family')} placeholder={t('Choose a family')} />}
        />
        {family && <>
          <Paper variant="outlined" sx={{ p: 2 }}>
            <Stack spacing={2}>
              <Typography variant="h6">{editing ? t('Edit family event') : t('Add a family event')}</Typography>
              <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2 }}>
                <TextField select label={t('Event type')} value={draft.eventType} onChange={e => setDraft(current => ({ ...current, eventType: Number(e.target.value) }))} fullWidth>
                  {eventTypes.map(type => <MenuItem key={type.value} value={type.value}>{t(type.label)}</MenuItem>)}
                </TextField>
                <TextField label={t('Event date')} type="date" value={draft.eventDate} onChange={e => setDraft(current => ({ ...current, eventDate: e.target.value }))} InputLabelProps={{ shrink: true }} fullWidth />
              </Box>
              <TextField label={t('Event title')} value={draft.title} onChange={e => setDraft(current => ({ ...current, title: e.target.value }))} required fullWidth />
              <Autocomplete
                options={people}
                value={people.find(person => person.id === draft.personId) ?? null}
                onChange={(_, person) => setDraft(current => ({ ...current, personId: person?.id ?? '' }))}
                getOptionLabel={fullName}
                isOptionEqualToValue={(option, value) => option.id === value.id}
                renderInput={params => <TextField {...params} label={t('Person (optional)')} />}
              />
              <TextField label={t('Location (optional)')} value={draft.location} onChange={e => setDraft(current => ({ ...current, location: e.target.value }))} fullWidth />
              <TextField label={t('Description (optional)')} value={draft.description} onChange={e => setDraft(current => ({ ...current, description: e.target.value }))} multiline minRows={2} fullWidth />
              <Stack direction="row" spacing={1}>
                <Button variant="contained" onClick={() => void saveEvent()} disabled={saving}>{saving ? t('Saving…') : editing ? t('Save changes') : t('Create event')}</Button>
                {editing && <Button onClick={resetForm}>{t('Cancel')}</Button>}
              </Stack>
            </Stack>
          </Paper>
          <Divider />
          <Typography variant="h6">{t('Family events')} ({filteredEvents.length})</Typography>
          <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '2fr 1fr 1fr' }, gap: 2 }}>
            <TextField label={t('Search events')} value={search} onChange={e => setSearch(e.target.value)} fullWidth />
            <TextField select label={t('Event type')} value={typeFilter} onChange={e => setTypeFilter(e.target.value)} fullWidth>
              <MenuItem value="all">{t('All event types')}</MenuItem>
              {eventTypes.map(type => <MenuItem key={type.value} value={String(type.value)}>{t(type.label)}</MenuItem>)}
            </TextField>
            <TextField select label={t('Date range')} value={periodFilter} onChange={e => setPeriodFilter(e.target.value)} fullWidth>
              <MenuItem value="all">{t('All dates')}</MenuItem>
              <MenuItem value="upcoming">{t('Upcoming')}</MenuItem>
              <MenuItem value="past">{t('Past')}</MenuItem>
            </TextField>
          </Box>
          {filteredEvents.length === 0 && <Alert severity="info">{t('No family events match these filters.')}</Alert>}
          {filteredEvents.map(event => {
            const eventDate = new Date(event.eventDate);
            const isUpcoming = eventDate >= new Date(new Date().setHours(0, 0, 0, 0));
            return (
              <Paper key={event.id} variant="outlined" sx={{ p: 2 }}>
                <Stack direction={{ xs: 'column', sm: 'row' }} justifyContent="space-between" spacing={2}>
                  <Box sx={{ minWidth: 0 }}>
                    <Stack direction="row" spacing={1} alignItems="center" flexWrap="wrap">
                      <Typography fontWeight={700}>{event.title}</Typography>
                      <Chip size="small" label={t(eventTypes.find(type => type.value === event.eventType)?.label ?? 'Other')} />
                      <Chip size="small" color={isUpcoming ? 'success' : 'default'} label={isUpcoming ? t('Upcoming') : t('Past')} />
                    </Stack>
                    <Typography variant="body2" color="text.secondary">
                      {eventDate.toLocaleDateString(locale)}{event.personName ? ` · ${event.personName}` : ''}{event.location ? ` · ${event.location}` : ''}
                    </Typography>
                    {event.description && <Typography variant="body2" sx={{ mt: 1 }}>{event.description}</Typography>}
                  </Box>
                  <Stack direction="row" spacing={1} alignItems="center">
                    <Button size="small" onClick={() => startEdit(event)}>{t('Edit')}</Button>
                    <Button size="small" color="error" onClick={() => void deleteEvent(event)}>{t('Delete')}</Button>
                  </Stack>
                </Stack>
              </Paper>
            );
          })}
        </>}
        {message && <Alert severity={error ? 'error' : 'success'}>{message}</Alert>}
      </Stack>
    </PageCard>
  );
}
