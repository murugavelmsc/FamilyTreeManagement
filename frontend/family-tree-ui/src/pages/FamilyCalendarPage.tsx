import { Autocomplete, Box, Button, Divider, Stack, TextField, Typography } from '@mui/material';
import { useEffect, useMemo, useState } from 'react';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient } from '../services/apiClient';

type Family = { id: string; familyName: string };
type Person = { id: string; firstName: string; middleName?: string; lastName: string; displayName?: string; dateOfBirth?: string; dateOfDeath?: string };
type Marriage = { id: string; person1Id: string; person2Id: string; marriageDate?: string; person1Name?: string; person2Name?: string };
type FamilyEvent = { id: string; eventType: number; eventDate: string; title: string; personName?: string };
type CalendarEntry = { date: Date; title: string; kind: string };

const eventNames = ['', 'Birth', 'Marriage', 'Divorce', 'Death', 'Graduation', 'Migration', 'Employment', 'Military Service', 'Anniversary', 'Family Reunion', 'Other'];
const personName = (person: Person) => person.displayName || [person.firstName, person.middleName, person.lastName].filter(Boolean).join(' ');

export default function FamilyCalendarPage() {
  const { t, language } = useLanguage();
  const locale = language === 'ta' ? 'ta-IN' : language === 'hi' ? 'hi-IN' : 'en-GB';
  const [families, setFamilies] = useState<Family[]>([]);
  const [family, setFamily] = useState<Family | null>(null);
  const [people, setPeople] = useState<Person[]>([]);
  const [marriages, setMarriages] = useState<Marriage[]>([]);
  const [events, setEvents] = useState<FamilyEvent[]>([]);
  const [month, setMonth] = useState(() => new Date(new Date().getFullYear(), new Date().getMonth(), 1));
  const [message, setMessage] = useState('');

  useEffect(() => {
    const loadFamilies = async () => {
      try {
        const response = await apiClient.get<Family[]>('/Families', { params: { pageNumber: 1, pageSize: 500 } });
        setFamilies(response.data);
      } catch { setMessage(t("Unable to load families.")); }
    };
    void loadFamilies();
  }, []);

  const loadCalendar = async (selectedFamily: Family | null) => {
    setFamily(selectedFamily);
    setPeople([]);
    setMarriages([]);
    setEvents([]);
    if (!selectedFamily) return;
    try {
      const [peopleResponse, marriagesResponse, eventsResponse] = await Promise.all([
        apiClient.get<Person[]>(`/Persons/family/${selectedFamily.id}`),
        apiClient.get<Marriage[]>(`/Marriages/family/${selectedFamily.id}`),
        apiClient.get<FamilyEvent[]>(`/FamilyEvents/timeline/${selectedFamily.id}`, { params: { pageNumber: 1, pageSize: 500 } })
      ]);
      setPeople(peopleResponse.data);
      setMarriages(marriagesResponse.data);
      setEvents(eventsResponse.data);
      setMessage('');
    } catch { setMessage(t("Unable to load this family calendar.")); }
  };

  const entries = useMemo<CalendarEntry[]>(() => {
    const monthNumber = month.getMonth();
    const year = month.getFullYear();
    const result: CalendarEntry[] = [];
    const addAnnual = (value: string | undefined, title: string, kind: string) => {
      if (!value) return;
      const source = new Date(value);
      if (source.getMonth() === monthNumber) result.push({ date: new Date(year, monthNumber, source.getDate()), title, kind });
    };
    people.forEach((person) => {
      const name = personName(person);
      addAnnual(person.dateOfBirth, `${name}'s Birthday`, 'Birthday');
      addAnnual(person.dateOfDeath, `${name}'s Death Anniversary`, 'Death anniversary');
    });
    marriages.forEach((marriage) => {
      const first = marriage.person1Name || people.find((person) => person.id === marriage.person1Id);
      const second = marriage.person2Name || people.find((person) => person.id === marriage.person2Id);
      const firstName = typeof first === 'string' ? first : first ? personName(first) : 'Person 1';
      const secondName = typeof second === 'string' ? second : second ? personName(second) : 'Person 2';
      addAnnual(marriage.marriageDate, `${firstName} & ${secondName} Anniversary`, 'Wedding anniversary');
    });
    events.forEach((event) => {
      const date = new Date(event.eventDate);
      if (date.getMonth() === monthNumber && date.getFullYear() === year) result.push({ date, title: `${event.personName ? `${event.personName}: ` : ''}${event.title}`, kind: t(eventNames[event.eventType] || 'Family event') });
    });
    return result.sort((left, right) => left.date.getDate() - right.date.getDate() || left.title.localeCompare(right.title));
  }, [events, marriages, month, people]);

  return (
    <PageCard title={t("Family Calendar")}>
      <Stack spacing={3}>
        <Autocomplete options={families} value={family} onChange={(_, value) => void loadCalendar(value)} getOptionLabel={(option) => option.familyName} isOptionEqualToValue={(option, value) => option.id === value.id} renderInput={(params) => <TextField {...params} label={t("Family")} />} />
        <Stack direction="row" justifyContent="space-between" alignItems="center">
          <Button onClick={() => setMonth(new Date(month.getFullYear(), month.getMonth() - 1, 1))}>{t("Previous")}</Button>
          <Typography variant="h5">{month.toLocaleDateString(locale, { month: 'long', year: 'numeric' })}</Typography>
          <Button onClick={() => setMonth(new Date(month.getFullYear(), month.getMonth() + 1, 1))}>{t("Next")}</Button>
        </Stack>
        <Divider />
        {!family && <Typography color="text.secondary">{t("Select a family to view birthdays, anniversaries, and events.")}</Typography>}
        {family && entries.length === 0 && <Typography color="text.secondary">{t("No family events recorded for this month.")}</Typography>}
        {entries.map((entry) => (
          <Stack key={`${entry.kind}-${entry.date.toISOString()}-${entry.title}`} direction="row" spacing={2} alignItems="baseline">
            <Typography variant="h6" sx={{ minWidth: 34 }}>{entry.date.getDate()}</Typography>
            <Box><Typography>{entry.title}</Typography><Typography variant="caption" color="text.secondary">{entry.kind}</Typography></Box>
          </Stack>
        ))}
        {message && <Typography color="error">{message}</Typography>}
      </Stack>
    </PageCard>
  );
}
