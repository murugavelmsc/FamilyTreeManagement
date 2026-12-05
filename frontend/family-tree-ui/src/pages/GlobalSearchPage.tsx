import { Button, Chip, Divider, Stack, TextField, Typography } from '@mui/material';
import { useState } from 'react';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient } from '../services/apiClient';

type SearchResult = {
  personId: string;
  familyId: string;
  personName: string;
  familyName: string;
  dateOfBirth?: string;
  occupation?: string;
  location?: string;
  generation?: number;
  relationships: string[];
  events: string[];
};

export default function GlobalSearchPage() {
  const { t } = useLanguage();
  const [searchTerm, setSearchTerm] = useState('');
  const [familyId, setFamilyId] = useState('');
  const [dateOfBirth, setDateOfBirth] = useState('');
  const [relationshipType, setRelationshipType] = useState('');
  const [generation, setGeneration] = useState('');
  const [results, setResults] = useState<SearchResult[]>([]);
  const [message, setMessage] = useState('');

  const search = async () => {
    try {
      const response = await apiClient.get<SearchResult[]>('/Search', {
        params: {
          searchTerm: searchTerm || undefined,
          familyId: familyId || undefined,
          dateOfBirth: dateOfBirth || undefined,
          relationshipType: relationshipType || undefined,
          generation: generation || undefined
        }
      });
      setResults(response.data);
      setMessage(response.data.length ? '' : 'No matching family members found.');
    } catch {
      setMessage(t("Unable to complete the family search."));
    }
  };

  return (
    <PageCard title={t("Family Search")}>
      <Stack spacing={2}>
        <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
          <TextField label={t("Search name, location, occupation, event")} value={searchTerm} onChange={(event) => setSearchTerm(event.target.value)} fullWidth />
          <Button variant="contained" onClick={search}>{t("Search")}</Button>
        </Stack>
        <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
          <TextField label={t("Family ID")} value={familyId} onChange={(event) => setFamilyId(event.target.value)} fullWidth />
          <TextField type="date" label={t("Date of birth")} value={dateOfBirth} onChange={(event) => setDateOfBirth(event.target.value)} InputLabelProps={{ shrink: true }} fullWidth />
          <TextField label={t("Relationship type ID")} type="number" value={relationshipType} onChange={(event) => setRelationshipType(event.target.value)} fullWidth />
          <TextField label={t("Generation")} type="number" value={generation} onChange={(event) => setGeneration(event.target.value)} fullWidth />
        </Stack>
        {message && <Typography color={message.startsWith('Unable') ? 'error' : 'text.secondary'}>{message}</Typography>}
        <Stack spacing={2}>
          {results.map((result) => (
            <Stack key={result.personId} spacing={1} sx={{ p: 2, border: '1px solid', borderColor: 'divider', borderRadius: 1 }}>
              <Typography variant="h6">{result.personName}</Typography>
              <Typography variant="body2" color="text.secondary">
                {result.dateOfBirth ? `Born: ${new Date(result.dateOfBirth).toLocaleDateString()}` : 'Birth date unknown'}
                {result.familyName ? ` | Family: ${result.familyName}` : ''}
                {result.generation != null ? ` | Generation: ${result.generation}` : ''}
              </Typography>
              {result.occupation && <Typography variant="body2">Occupation: {result.occupation}</Typography>}
              {result.location && <Typography variant="body2">Location: {result.location}</Typography>}
              <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
                {result.relationships.map((relationship) => <Chip key={relationship} size="small" label={relationship} />)}
              </Stack>
              {result.events.length > 0 && (
                <>
                  <Divider />
                  <Typography variant="body2">{result.events.join(' | ')}</Typography>
                </>
              )}
            </Stack>
          ))}
        </Stack>
      </Stack>
    </PageCard>
  );
}
