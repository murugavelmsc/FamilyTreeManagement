import { AutoAwesomeRounded, ContentCopyRounded, PsychologyAltRounded } from '@mui/icons-material';
import { Alert, Autocomplete, Box, Button, Chip, CircularProgress, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useEffect, useMemo, useState } from 'react';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient } from '../services/apiClient';

type Family = { id: string; familyName: string; description?: string; origin?: string; country?: string; region?: string };
type Person = { id: string; firstName: string; middleName?: string; lastName: string; displayName?: string; dateOfBirth?: string; dateOfDeath?: string; placeOfBirth?: string; placeOfDeath?: string; biography?: string; occupation?: string; education?: string };
type FamilyEvent = { id: string; title: string; description?: string; eventDate: string; eventType: number; locationName?: string; personName?: string };

const taskLabels: Record<string, string> = {
  question: 'Ask about this family',
  biography: 'Write a member biography',
  summary: 'Summarize family history',
  gaps: 'Find missing information',
  consistency: 'Check record consistency',
  translate: 'Translate family story'
};

export default function AIFamilyAssistantPage() {
  const { t, language } = useLanguage();
  const [families, setFamilies] = useState<Family[]>([]);
  const [family, setFamily] = useState<Family | null>(null);
  const [people, setPeople] = useState<Person[]>([]);
  const [events, setEvents] = useState<FamilyEvent[]>([]);
  const [relationshipHierarchy, setRelationshipHierarchy] = useState<unknown>(null);
  const [selectedPerson, setSelectedPerson] = useState<Person | null>(null);
  const [task, setTask] = useState('question');
  const [prompt, setPrompt] = useState('');
  const [sourceText, setSourceText] = useState('');
  const [targetLanguage, setTargetLanguage] = useState(language === 'ta' ? 'Tamil' : language === 'hi' ? 'Hindi' : 'English');
  const [result, setResult] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  const [loadingFamily, setLoadingFamily] = useState(false);

  useEffect(() => {
    apiClient.get<Family[]>('/Families', { params: { pageNumber: 1, pageSize: 500 } })
      .then(response => setFamilies(response.data))
      .catch(() => setError(t('Unable to load families.')));
  }, [t]);

  useEffect(() => {
    if (!family) { setPeople([]); setEvents([]); setRelationshipHierarchy(null); return; }
    let active = true;
    setLoadingFamily(true);
    Promise.all([
      apiClient.get<Person[]>(`/Persons/family/${family.id}`),
      apiClient.get<FamilyEvent[]>(`/FamilyEvents/timeline/${family.id}`, { params: { pageNumber: 1, pageSize: 300 } }),
      apiClient.get('/Relationships/family/' + family.id + '/hierarchy')
    ]).then(([peopleResponse, eventsResponse, hierarchyResponse]) => {
      if (!active) return;
      setPeople(peopleResponse.data);
      setEvents(eventsResponse.data);
      setRelationshipHierarchy(hierarchyResponse.data);
      setSelectedPerson(null);
      setResult('');
    }).catch(() => {
      if (active) setError(t('Unable to load family records. Check your access and try again.'));
    }).finally(() => { if (active) setLoadingFamily(false); });
    return () => { active = false; };
  }, [family, t]);

  const familyContext = useMemo(() => ({
    family: family ? { familyName: family.familyName, description: family.description, origin: family.origin, country: family.country, region: family.region } : null,
    people: people.map(person => ({
      name: person.displayName || [person.firstName, person.middleName, person.lastName].filter(Boolean).join(' '),
      dateOfBirth: person.dateOfBirth, dateOfDeath: person.dateOfDeath,
      placeOfBirth: person.placeOfBirth, placeOfDeath: person.placeOfDeath,
      biography: person.biography, occupation: person.occupation, education: person.education
    })),
    events: events.map(event => ({ title: event.title, description: event.description, date: event.eventDate, type: event.eventType, location: event.locationName, person: event.personName })),
    relationshipHierarchy
  }), [family, people, events, relationshipHierarchy]);

  const runAssistant = async () => {
    if (!family) { setError(t('Select a family first.')); return; }
    if (task === 'translate' ? !sourceText.trim() : !prompt.trim()) {
      setError(task === 'translate' ? t('Enter the story you want translated.') : t('Enter a question or instruction.'));
      return;
    }
    if (task === 'biography' && !selectedPerson) { setError(t('Select a family member for the biography.')); return; }
    setLoading(true); setError(''); setResult('');
    try {
      const response = await apiClient.post<{ result: string; model: string }>('/AI/assist', {
        familyId: family.id,
        task,
        prompt: task === 'biography' && selectedPerson
          ? `Write a biography for ${selectedPerson.displayName || [selectedPerson.firstName, selectedPerson.middleName, selectedPerson.lastName].filter(Boolean).join(' ')}. ${prompt}`
          : prompt,
        sourceText,
        language: targetLanguage,
        familyContext
      }, { timeout: 60000 });
      setResult(response.data.result);
    } catch (requestError: any) {
      setError(requestError?.response?.data?.message || t('The AI request could not be completed.'));
    } finally { setLoading(false); }
  };

  const examples = task === 'question'
    ? ['Who are the oldest recorded members?', 'What major events are recorded for this family?', 'Which relationships are documented?']
    : task === 'gaps' ? ['What questions should I ask older relatives?', 'Which dates or places are missing?']
    : task === 'consistency' ? ['Review the family records for possible conflicts.']
    : task === 'summary' ? ['Create a concise history of this family across generations.'] : [];

  return <PageCard title={t('AI Family Assistant')}>
    <Stack spacing={3}>
      <Alert severity="info" icon={<PsychologyAltRounded />}>
        {t('AI uses the family records you can access to draft answers and suggestions. It can make mistakes. Verify important facts with original sources. Nothing is saved to your family records automatically.')}
      </Alert>
      <Autocomplete options={families} value={family} onChange={(_, value) => { setFamily(value); setError(''); setResult(''); }} getOptionLabel={item => item.familyName} isOptionEqualToValue={(a, b) => a.id === b.id} renderInput={params => <TextField {...params} label={t('Family')} required />} />
      {loadingFamily && <Stack direction="row" spacing={1} alignItems="center"><CircularProgress size={18} /><Typography variant="body2">{t('Loading family records…')}</Typography></Stack>}
      <TextField select label={t('AI feature')} value={task} onChange={event => { setTask(event.target.value); setResult(''); setError(''); }} fullWidth>
        {Object.entries(taskLabels).map(([value, label]) => <MenuItem key={value} value={value}>{t(label)}</MenuItem>)}
      </TextField>
      {task === 'biography' && <Autocomplete options={people} value={selectedPerson} onChange={(_, value) => setSelectedPerson(value)} getOptionLabel={person => person.displayName || [person.firstName, person.middleName, person.lastName].filter(Boolean).join(' ')} isOptionEqualToValue={(a, b) => a.id === b.id} renderInput={params => <TextField {...params} label={t('Family member')} required />} />}
      {task === 'translate' ? <>
        <TextField select label={t('Translate into')} value={targetLanguage} onChange={event => setTargetLanguage(event.target.value)}>
          {['English', 'Tamil', 'Hindi', 'Spanish', 'French', 'German', 'Arabic'].map(value => <MenuItem key={value} value={value}>{value}</MenuItem>)}
        </TextField>
        <TextField label={t('Family story to translate')} value={sourceText} onChange={event => setSourceText(event.target.value)} multiline minRows={5} inputProps={{ maxLength: 8000 }} />
      </> : <TextField label={t('Your question or instructions')} value={prompt} onChange={event => setPrompt(event.target.value)} multiline minRows={3} inputProps={{ maxLength: 4000 }} placeholder={t('Ask a question or describe what you want the assistant to do…')} />}
      {examples.length > 0 && <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
        {examples.map(example => <Chip key={example} label={t(example)} variant="outlined" onClick={() => setPrompt(example)} clickable />)}
      </Stack>}
      {error && <Alert severity="error">{error}</Alert>}
      <Button variant="contained" startIcon={loading ? <CircularProgress size={18} color="inherit" /> : <AutoAwesomeRounded />} onClick={() => void runAssistant()} disabled={loading || loadingFamily || !family}>
        {loading ? t('Working…') : t('Generate with AI')}
      </Button>
      {result && <Box sx={{ border: '1px solid', borderColor: 'divider', borderRadius: 2, p: { xs: 2, md: 3 }, bgcolor: 'background.paper' }}>
        <Stack direction="row" justifyContent="space-between" alignItems="center" spacing={1}>
          <Typography variant="h6">{t('AI result')}</Typography>
          <Button size="small" startIcon={<ContentCopyRounded />} onClick={() => void navigator.clipboard?.writeText(result)}>{t('Copy')}</Button>
        </Stack>
        <Typography component="div" sx={{ mt: 2, whiteSpace: 'pre-wrap', lineHeight: 1.75 }}>{result}</Typography>
      </Box>}
      {family && !loadingFamily && <Typography variant="caption" color="text.secondary">{people.length} {t('members')} · {events.length} {t('events')} {t('included in the private request context')}</Typography>}
    </Stack>
  </PageCard>;
}
