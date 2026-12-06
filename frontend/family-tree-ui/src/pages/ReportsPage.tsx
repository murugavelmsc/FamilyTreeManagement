import { Box, Button, CircularProgress, Divider, MenuItem, Stack, Table, TableBody, TableCell, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { useEffect, useMemo, useState } from 'react';
import { apiClient } from '../services/apiClient';
import { useLanguage } from '../i18n';

type FamilyOption = { id: string; familyName: string; description?: string };
type Person = { id: string; displayName?: string; firstName: string; middleName?: string; lastName: string; gender: string | number; dateOfBirth?: string; dateOfDeath?: string; isAlive?: boolean };
type Relationship = { personId: string; relatedPersonId: string; relationshipType: number };
type Event = { id: string; eventType: number; eventDate: string; title: string; description?: string; personId?: string; personName?: string };
type Location = { id: string; locationName: string; city?: string; state?: string; country?: string };
type TreeNode = { name: string; children?: TreeNode[] };
type FamilyStatistics = { totalMembers: number; livingMembers: number; deceasedMembers: number; maleMembers: number; femaleMembers: number; otherOrUnknownGender: number; averageRecordedAge?: number | null; oldestRecordedAge?: number | null; marriages: number; historicalEvents: number; recordedLocations: number; generations: number; earliestBirthYear?: number | null; latestBirthYear?: number | null };
type GenerationReport = { generationCount: number; generations: Array<{ generation: number; memberCount: number; members: Array<{ id: string; name: string; birthYear?: number | null; deceased: boolean }> }> };
type ReportType = 'tree' | 'person' | 'book';

const relationshipNames = ['', 'Father', 'Mother', 'Son', 'Daughter', 'Brother', 'Sister', 'Husband', 'Wife', 'Grandfather', 'Grandmother', 'Uncle', 'Aunt', 'Cousin', 'Parent', 'Child', 'Spouse', 'Partner'];
const eventNames = ['', 'Birth', 'Marriage', 'Divorce', 'Death', 'Graduation', 'Migration', 'Employment', 'Military Service', 'Anniversary', 'Family Reunion', 'Other'];
const nameOf = (person: Person) => person.displayName || [person.firstName, person.middleName, person.lastName].filter(Boolean).join(' ');
const formatDate = (value: string | undefined, locale: string) => value ? new Date(value).toLocaleDateString(locale) : 'Not recorded';

export default function ReportsPage() {
  const { t, language } = useLanguage();
  const locale = language === 'ta' ? 'ta-IN' : language === 'hi' ? 'hi-IN' : 'en-GB';
  const [families, setFamilies] = useState<FamilyOption[]>([]);
  const [familyId, setFamilyId] = useState('');
  const [reportType, setReportType] = useState<ReportType>('tree');
  const [people, setPeople] = useState<Person[]>([]);
  const [relationships, setRelationships] = useState<Relationship[]>([]);
  const [events, setEvents] = useState<Event[]>([]);
  const [locations, setLocations] = useState<Location[]>([]);
  const [tree, setTree] = useState<TreeNode[]>([]);
  const [statistics, setStatistics] = useState<FamilyStatistics | null>(null);
  const [generationReport, setGenerationReport] = useState<GenerationReport | null>(null);
  const [personId, setPersonId] = useState('');
  const [message, setMessage] = useState('');
  const [isDownloadingPdf, setIsDownloadingPdf] = useState(false);

  useEffect(() => {
    const loadFamilies = async () => {
      try {
        const response = await apiClient.get<FamilyOption[]>('/Families', { params: { pageNumber: 1, pageSize: 500 } });
        setFamilies(response.data);
      } catch { setMessage(t("Unable to load families.")); }
    };
    void loadFamilies();
  }, []);

  const loadFamilyData = async (id: string) => {
    setFamilyId(id);
    setPersonId('');
    setPeople([]);
    setRelationships([]);
    setEvents([]);
    setTree([]);
    setStatistics(null);
    setGenerationReport(null);
    if (!id) return;
    try {
      const [peopleResponse, eventsResponse, treeResponse, statisticsResponse, generationResponse] = await Promise.all([
        apiClient.get<Person[]>(`/Persons/family/${id}`),
        apiClient.get<Event[]>(`/FamilyEvents/timeline/${id}`, { params: { pageNumber: 1, pageSize: 500 } }),
        apiClient.get<{ nodes?: TreeNode[] }>(`/Relationships/family/${id}/tree`),
        apiClient.get<FamilyStatistics>(`/reports/family/${id}/statistics`),
        apiClient.get<GenerationReport>(`/reports/family/${id}/generations`)
      ]);
      setPeople(peopleResponse.data);
      setEvents(eventsResponse.data);
      setTree(treeResponse.data.nodes ?? []);
      setStatistics(statisticsResponse.data);
      setGenerationReport(generationResponse.data);
      setMessage('');
    } catch { setMessage(t("Unable to load report data for this family.")); }
  };

  const loadPersonData = async (id: string) => {
    setPersonId(id);
    if (!id) { setRelationships([]); setLocations([]); return; }
    try {
      const [relationshipResponse, locationResponse] = await Promise.all([
        apiClient.get<Relationship[]>(`/Relationships/person/${id}`),
        apiClient.get<Location[]>(`/Locations/person/${id}`)
      ]);
      setRelationships(relationshipResponse.data);
      setLocations(locationResponse.data);
    } catch { setMessage(t("Unable to load person report data.")); }
  };

  const downloadFamilyPdf = async () => {
    if (!familyId) return;
    setIsDownloadingPdf(true);
    setMessage('');
    try {
      const response = await apiClient.get(`/reports/family/${familyId}/pdf`, { params: { language }, responseType: 'blob' });
      const url = window.URL.createObjectURL(new Blob([response.data], { type: 'application/pdf' }));
      const link = document.createElement('a');
      link.href = url;
      link.download = 'family-report.pdf';
      document.body.appendChild(link);
      link.click();
      link.remove();
      window.URL.revokeObjectURL(url);
    } catch {
      setMessage(t("Unable to generate the secure family PDF report."));
    } finally {
      setIsDownloadingPdf(false);
    }
  };

  const family = families.find((item) => item.id === familyId);
  const selectedPerson = people.find((item) => item.id === personId);
  const peopleById = useMemo(() => new Map(people.map((person) => [person.id, person])), [people]);
  const personRelationships = relationships.filter((item) => item.personId === personId || item.relatedPersonId === personId);
  const personEvents = events.filter((event) => event.personId === personId || (!event.personId && event.personName === (selectedPerson ? nameOf(selectedPerson) : '')));

  const generations = (nodes: TreeNode[], depth = 1): string[][] => {
    const current = nodes.map((node) => node.name);
    const descendants = nodes.flatMap((node) => node.children ?? []);
    return current.length ? [current, ...generations(descendants, depth + 1)] : [];
  };
  const generationRows = generations(tree);

  return (
    <Box>
      <Stack direction={{ xs: 'column', sm: 'row' }} justifyContent="space-between" alignItems={{ sm: 'center' }} spacing={2} sx={{ mb: 3 }}>
        <Typography variant="h4">{t('Family Reports')}</Typography>
        <Stack direction="row" spacing={1}>
          <Button variant="outlined" onClick={() => window.print()} disabled={!familyId}>{t("Print preview")}</Button>
          <Button className="print-action" variant="contained" onClick={() => void downloadFamilyPdf()} disabled={!familyId || isDownloadingPdf}>
            {isDownloadingPdf ? <CircularProgress size={20} color="inherit" /> : 'Download family PDF'}
          </Button>
        </Stack>
      </Stack>
      <Stack spacing={3} className="report-content">
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
          <TextField select label={t("Report")} value={reportType} onChange={(event) => setReportType(event.target.value as ReportType)} fullWidth>
            <MenuItem value="tree">{t("Family Tree PDF")}</MenuItem>
            <MenuItem value="person">{t("Person Report")}</MenuItem>
            <MenuItem value="book">{t("Family Book")}</MenuItem>
          </TextField>
          <TextField select label={t("Family")} value={familyId} onChange={(event) => void loadFamilyData(event.target.value)} fullWidth>
            <MenuItem value="">{t("Select a family")}</MenuItem>
            {families.map((item) => <MenuItem key={item.id} value={item.id}>{item.familyName}</MenuItem>)}
          </TextField>
        </Stack>

        {reportType === 'person' && familyId && (
          <TextField select label={t("Person")} value={personId} onChange={(event) => void loadPersonData(event.target.value)} fullWidth>
            <MenuItem value="">{t("Select a person")}</MenuItem>
            {people.map((person) => <MenuItem key={person.id} value={person.id}>{nameOf(person)}</MenuItem>)}
          </TextField>
        )}

        {familyId && statistics && (
          <Box>
            <Typography variant="h5">{t("Family statistics")}</Typography>
            <Table size="small"><TableBody>
              <TableRow><TableCell>{t("Total members")}</TableCell><TableCell align="right">{statistics.totalMembers}</TableCell><TableCell>{t("Living")}</TableCell><TableCell align="right">{statistics.livingMembers}</TableCell></TableRow>
              <TableRow><TableCell>{t("Deceased")}</TableCell><TableCell align="right">{statistics.deceasedMembers}</TableCell><TableCell>{t("Marriages")}</TableCell><TableCell align="right">{statistics.marriages}</TableCell></TableRow>
              <TableRow><TableCell>{t("Male")}</TableCell><TableCell align="right">{statistics.maleMembers}</TableCell><TableCell>{t("Female")}</TableCell><TableCell align="right">{statistics.femaleMembers}</TableCell></TableRow>
              <TableRow><TableCell>{t("Historical events")}</TableCell><TableCell align="right">{statistics.historicalEvents}</TableCell><TableCell>{t("Recorded locations")}</TableCell><TableCell align="right">{statistics.recordedLocations}</TableCell></TableRow>
              <TableRow><TableCell>{t("Generations")}</TableCell><TableCell align="right">{statistics.generations}</TableCell><TableCell>{t("Average recorded age")}</TableCell><TableCell align="right">{statistics.averageRecordedAge ?? t("Not available")}</TableCell></TableRow>
            </TableBody></Table>
          </Box>
        )}

        {familyId && generationReport && (
          <Box>
            <Typography variant="h5">{t("Generation-wise report")}</Typography>
            {generationReport.generations.map((generation) => (
              <Box key={generation.generation} sx={{ mb: 1 }}>
                <Typography variant="subtitle1">{t("Generation")} {generation.generation} ({generation.memberCount})</Typography>
                <Typography color="text.secondary">{generation.members.map(member => member.birthYear ? member.name + ' (' + member.birthYear + ')' : member.name).join(', ')}</Typography>
              </Box>
            ))}
          </Box>
        )}

        {familyId && reportType === 'tree' && (
          <Box>
            <Typography variant="h5">{family?.familyName}</Typography>
            <Typography color="text.secondary">{t("Family Tree")}</Typography>
            <Divider sx={{ my: 2 }} />
            {generationRows.map((generation, index) => <Typography key={index} variant="h6" sx={{ mb: 1 }}>Generation {index + 1}: {generation.join(', ')}</Typography>)}
            {!generationRows.length && <Typography color="text.secondary">{t("No generations recorded.")}</Typography>}
          </Box>
        )}

        {reportType === 'person' && selectedPerson && (
          <Box>
            <Typography variant="h5">{nameOf(selectedPerson)}</Typography>
            <Typography color="text.secondary">Family: {family?.familyName}</Typography>
            <Divider sx={{ my: 2 }} />
            <Typography variant="h6">{t("Parents, spouse, children, and siblings")}</Typography>
            {personRelationships.map((relationship, index) => {
              const relatedId = relationship.personId === personId ? relationship.relatedPersonId : relationship.personId;
              return <Typography key={`${relatedId}-${index}`}>{t(relationshipNames[relationship.relationshipType] || 'Relationship')}: {peopleById.get(relatedId) ? nameOf(peopleById.get(relatedId)!) : 'Unknown'}</Typography>;
            })}
            <Typography variant="h6" sx={{ mt: 2 }}>{t("Events")}</Typography>
            {personEvents.length ? personEvents.map((event) => <Typography key={event.id}>{t(eventNames[event.eventType] || 'Event')}: {event.title} ({formatDate(event.eventDate, locale)})</Typography>) : <Typography color="text.secondary">{t("No events recorded.")}</Typography>}
            <Typography variant="h6" sx={{ mt: 2 }}>{t("Locations")}</Typography>
            {locations.length ? locations.map((location) => <Typography key={location.id}>{location.locationName}, {[location.city, location.state, location.country].filter(Boolean).join(', ')}</Typography>) : <Typography color="text.secondary">{t("No locations recorded.")}</Typography>}
          </Box>
        )}

        {reportType === 'book' && familyId && (
          <Stack spacing={3}>
            <Box><Typography variant="h3">{family?.familyName}</Typography><Typography variant="h5">{t("Family Book")}</Typography></Box>
            <Divider />
            <Box><Typography variant="h5">{t("Family Introduction")}</Typography><Typography>{family?.description || 'A record of the family history and members.'}</Typography></Box>
            <Box><Typography variant="h5">{t("Family Tree and Generations")}</Typography>{generationRows.map((generation, index) => <Typography key={index}>Generation {index + 1}: {generation.join(', ')}</Typography>)}</Box>
            <Box><Typography variant="h5">{t("Member Profiles")}</Typography>{people.map((person) => <Typography key={person.id}>{nameOf(person)} | {t('Born')} {formatDate(person.dateOfBirth, locale)} | {person.isAlive ?? !person.dateOfDeath ? t('Living') : `${t('Died')} ${formatDate(person.dateOfDeath, locale)}`}</Typography>)}</Box>
            <Box><Typography variant="h5">{t("Timeline and Historical Events")}</Typography>{events.map((event) => <Typography key={event.id}>{formatDate(event.eventDate, locale)} | {event.title}</Typography>)}</Box>
            <Box><Typography variant="h5">{t("Family Locations and Photos")}</Typography><Typography>{t("Locations and uploaded family media are preserved in the family record.")}</Typography></Box>
          </Stack>
        )}
        {message && <Typography color="error">{message}</Typography>}
      </Stack>
    </Box>
  );
}
