import { Autocomplete, Box, Button, Chip, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useEffect, useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { translateTimeline } from '../timelineI18n';
import { apiClient } from '../services/apiClient';

type FamilyOption = { id: string; familyName: string };
type Person = { id: string; firstName: string; middleName?: string; lastName: string; displayName?: string; dateOfBirth?: string; dateOfDeath?: string; placeOfBirth?: string; placeOfDeath?: string; hideDateOfBirth?: boolean };
type Marriage = { id: string; person1Id: string; person2Id: string; person1Name?: string; person2Name?: string; marriageDate?: string; weddingDate?: string; marriagePlace?: string; weddingLocation?: string };
type FamilyEvent = { id: string; eventType: number; eventDate: string; title: string; description?: string; locationName?: string; location?: string; personId?: string; personName?: string };
type TimelineItem = { id: string; eventType: number; eventDate: string; title: string; description?: string; location?: string; personName?: string; personId?: string; relatedPersonIds?: string[] };
const eventTypes = ['', 'Birth', 'Marriage', 'Divorce', 'Death', 'Graduation', 'Migration', 'Employment', 'Military Service', 'Anniversary', 'Family Reunion', 'Other'];
const personName = (person: Person) => person.displayName || [person.firstName, person.middleName, person.lastName].filter(Boolean).join(' ');

export default function FamilyTimelinePage() {
  const { t, language } = useLanguage();
  const tt = (phrase: string) => t(phrase) === phrase ? translateTimeline(language, phrase) : t(phrase);
  const locale = language === 'ta' ? 'ta-IN' : language === 'hi' ? 'hi-IN' : 'en-GB';
  const [searchParams] = useSearchParams();
  const requestedFamilyId = searchParams.get('familyId');
  const requestedPersonId = searchParams.get('personId');
  const [families, setFamilies] = useState<FamilyOption[]>([]);
  const [selectedFamily, setSelectedFamily] = useState<FamilyOption | null>(null);
  const [events, setEvents] = useState<TimelineItem[]>([]);
  const [typeFilter, setTypeFilter] = useState('all');
  const [yearFilter, setYearFilter] = useState('all');
  const [search, setSearch] = useState('');
  const [message, setMessage] = useState('');
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    let active = true;
    apiClient.get<FamilyOption[]>('/Families', { params: { pageNumber: 1, pageSize: 500 } })
      .then((response) => { if (active) setFamilies(response.data); })
      .catch(() => { if (active) setMessage(t('Unable to load families.')); });
    return () => { active = false; };
  }, []);

  useEffect(() => {
    if (!requestedFamilyId || !families.length || selectedFamily) return;
    const family = families.find((item) => item.id === requestedFamilyId);
    if (family) setSelectedFamily(family);
  }, [families, requestedFamilyId, selectedFamily]);

  const loadTimeline = async (family = selectedFamily) => {
    if (!family) { setMessage(t('Select a family to view its timeline.')); return; }
    setLoading(true);
    setMessage('');
    try {
      const [peopleResponse, marriagesResponse, eventsResponse] = await Promise.all([
        apiClient.get<Person[]>(`/Persons/family/${family.id}`),
        apiClient.get<Marriage[]>(`/Marriages/family/${family.id}`),
        apiClient.get<FamilyEvent[]>(`/FamilyEvents/timeline/${family.id}`, { params: { pageNumber: 1, pageSize: 500 } })
      ]);
      const people = peopleResponse.data;
      const names = new Map(people.map((person) => [person.id, personName(person)]));
      const milestones: TimelineItem[] = [];
      people.forEach((person) => {
        const name = personName(person);
        if (person.dateOfBirth && !person.hideDateOfBirth) milestones.push({ id: `${person.id}-birth`, eventType: 1, eventDate: person.dateOfBirth, title: tt('Birth'), personName: name, personId: person.id, location: person.placeOfBirth });
        if (person.dateOfDeath) milestones.push({ id: `${person.id}-death`, eventType: 4, eventDate: person.dateOfDeath, title: tt('Death'), personName: name, personId: person.id, location: person.placeOfDeath });
      });
      marriagesResponse.data.forEach((marriage) => {
        const date = marriage.weddingDate || marriage.marriageDate;
        if (!date) return;
        const first = marriage.person1Name || names.get(marriage.person1Id) || tt('Family member');
        const second = marriage.person2Name || names.get(marriage.person2Id) || tt('Family member');
        milestones.push({ id: `${marriage.id}-marriage`, eventType: 2, eventDate: date, title: tt('Marriage'), personName: `${first} & ${second}`, relatedPersonIds: [marriage.person1Id, marriage.person2Id], location: marriage.weddingLocation || marriage.marriagePlace });
      });
      eventsResponse.data.forEach((event) => milestones.push({ id: event.id, eventType: event.eventType, eventDate: event.eventDate, title: event.title, description: event.description, location: event.locationName || event.location, personName: event.personName, personId: event.personId }));
      const personNameFilter = requestedPersonId ? names.get(requestedPersonId)?.toLocaleLowerCase() : undefined;
      const scoped = requestedPersonId ? milestones.filter((item) => item.personId === requestedPersonId || item.relatedPersonIds?.includes(requestedPersonId) || item.id.startsWith(requestedPersonId) || (!!personNameFilter && item.personName?.toLocaleLowerCase().includes(personNameFilter))) : milestones;
      setEvents(scoped.filter((item) => item.eventDate && !Number.isNaN(new Date(item.eventDate).getTime())).sort((a, b) => new Date(a.eventDate).getTime() - new Date(b.eventDate).getTime()));
    } catch { setMessage(t('Unable to load the family timeline.')); }
    finally { setLoading(false); }
  };

  useEffect(() => { if (selectedFamily && requestedPersonId) void loadTimeline(selectedFamily); }, [selectedFamily, requestedPersonId]);

  const years = useMemo(() => Array.from(new Set(events.map((event) => new Date(event.eventDate).getFullYear()))).sort((a, b) => a - b), [events]);
  const filteredEvents = useMemo(() => events.filter((event) => {
    const matchesType = typeFilter === 'all' || event.eventType === Number(typeFilter);
    const matchesYear = yearFilter === 'all' || new Date(event.eventDate).getFullYear() === Number(yearFilter);
    const haystack = [event.title, event.personName, event.description, event.location, tt(eventTypes[event.eventType] || 'Event')].filter(Boolean).join(' ').toLocaleLowerCase();
    return matchesType && matchesYear && haystack.includes(search.trim().toLocaleLowerCase());
  }), [events, typeFilter, yearFilter, search, language]);
  const groupedEvents = useMemo(() => filteredEvents.reduce<Record<string, TimelineItem[]>>((groups, event) => {
    const year = String(new Date(event.eventDate).getFullYear());
    (groups[year] ||= []).push(event);
    return groups;
  }, {}), [filteredEvents]);

  return <PageCard title={t('Family Timeline')}>
    <Stack spacing={3}>
      <Autocomplete options={families} value={selectedFamily} onChange={(_, value) => { setSelectedFamily(value); setEvents([]); setMessage(''); }} getOptionLabel={(family) => family.familyName} isOptionEqualToValue={(option, value) => option.id === value.id} renderInput={(params) => <TextField {...params} label={t('Family Name')} />} fullWidth />
      <Button variant="contained" onClick={() => void loadTimeline()} disabled={!selectedFamily || loading}>{loading ? t('Loading…') : t('Load Timeline')}</Button>
      {events.length > 0 && <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
        <TextField fullWidth label={tt('Search timeline')} value={search} onChange={(event) => setSearch(event.target.value)} />
        <TextField select label={tt('Event type')} value={typeFilter} onChange={(event) => setTypeFilter(event.target.value)} sx={{ minWidth: 180 }}>
          <MenuItem value="all">{tt('All event types')}</MenuItem>
          {eventTypes.slice(1).map((type, index) => <MenuItem key={type} value={String(index + 1)}>{tt(type)}</MenuItem>)}
        </TextField>
        <TextField select label={tt('Year')} value={yearFilter} onChange={(event) => setYearFilter(event.target.value)} sx={{ minWidth: 140 }}>
          <MenuItem value="all">{tt('All years')}</MenuItem>
          {years.map((year) => <MenuItem key={year} value={String(year)}>{year}</MenuItem>)}
        </TextField>
      </Stack>}
      {message && <Typography color="error">{message}</Typography>}
      {events.length > 0 && <Stack direction="row" spacing={1} flexWrap="wrap" useFlexGap>
        <Chip label={`${filteredEvents.length} ${tt('milestones')}`} color="primary" variant="outlined" />
        <Chip label={`${years.length} ${tt('years represented')}`} variant="outlined" />
        {(typeFilter !== 'all' || yearFilter !== 'all' || search) && <Button size="small" onClick={() => { setTypeFilter('all'); setYearFilter('all'); setSearch(''); }}>{tt('Clear filters')}</Button>}
      </Stack>}
      {Object.entries(groupedEvents).map(([year, yearEvents]) => <Box key={year} sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '76px 1fr' }, columnGap: 2 }}>
        <Typography variant="h5" color="primary" sx={{ fontWeight: 700, pt: 1 }}>{year}</Typography>
        <Stack spacing={0} sx={{ position: 'relative', pl: 2, '&:before': { content: '""', position: 'absolute', left: 5, top: 10, bottom: 10, width: 2, bgcolor: 'primary.light' } }}>
          {yearEvents.map((event) => {
            const date = new Date(event.eventDate);
            return <Stack key={event.id} direction="row" spacing={2} sx={{ position: 'relative', pb: 2 }}>
              <Box sx={{ width: 12, height: 12, mt: 0.8, ml: -2.1, flexShrink: 0, borderRadius: '50%', bgcolor: 'primary.main', zIndex: 1, border: '2px solid', borderColor: 'background.paper' }} />
              <Box sx={{ flex: 1, border: '1px solid', borderColor: 'divider', borderRadius: 2, p: 2, minWidth: 0 }}>
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} alignItems={{ sm: 'center' }}>
                  <Chip size="small" label={tt(eventTypes[event.eventType] || 'Event')} />
                  <Typography variant="body2" color="text.secondary">{date.toLocaleDateString(locale, { day: 'numeric', month: 'short', year: 'numeric' })}</Typography>
                </Stack>
                <Typography variant="subtitle1" sx={{ mt: 0.75, fontWeight: 600 }}>{event.personName ? `${event.personName} — ` : ''}{event.title}</Typography>
                {event.location && <Typography variant="body2" color="text.secondary">{event.location}</Typography>}
                {event.description && <Typography variant="body2" sx={{ mt: 0.5 }}>{event.description}</Typography>}
              </Box>
            </Stack>;
          })}
        </Stack>
      </Box>)}
      {selectedFamily && events.length > 0 && filteredEvents.length === 0 && <Typography color="text.secondary">{tt('No milestones match these filters.')}</Typography>}
      {!message && selectedFamily && events.length === 0 && !loading && <Typography color="text.secondary">{t('No events recorded for this family.')}</Typography>}
    </Stack>
  </PageCard>;
}
