import { Alert, CircularProgress, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient, getApiErrorMessage } from '../services/apiClient';

type PersonOption = { id: string; firstName: string; lastName: string };
type Generation = { generation: number; persons: PersonOption[] };

export default function GenerationManagementPage() {
  const { t } = useLanguage();
  const [persons, setPersons] = useState<PersonOption[]>([]);
  const [personId, setPersonId] = useState('');
  const [direction, setDirection] = useState<'ancestors' | 'descendants'>('ancestors');
  const [generations, setGenerations] = useState<Generation[]>([]);
  const [message, setMessage] = useState('');
  const [isLoadingPersons, setIsLoadingPersons] = useState(true);
  const [isLoadingGenerations, setIsLoadingGenerations] = useState(false);

  useEffect(() => {
    setIsLoadingPersons(true);
    apiClient.get<PersonOption[]>('/Persons', { params: { pageNumber: 1, pageSize: 500 } })
      .then((response) => {
        setPersons(response.data);
        if (!personId && response.data.length > 0) setPersonId(response.data[0].id);
      })
      .catch((error) => setMessage(getApiErrorMessage(error)))
      .finally(() => setIsLoadingPersons(false));
  }, []);

  const load = async () => {
    if (!personId) { setMessage(t("Select a person.")); return; }
    setIsLoadingGenerations(true);
    try {
      const endpoint = direction === 'ancestors'
        ? `/Persons/${personId}/ancestor-generations`
        : `/Persons/${personId}/descendant-generations`;
      const response = await apiClient.get<Generation[]>(endpoint);
      setGenerations(response.data);
      setMessage('');
    } catch (error) { setMessage(getApiErrorMessage(error)); }
    finally { setIsLoadingGenerations(false); }
  };

  useEffect(() => { if (personId) void load(); }, [personId, direction]);

  return (
    <PageCard title={t("Generation Management")}>
      <Stack spacing={3}>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
          <TextField select label={t("Person")} value={personId} onChange={(event) => setPersonId(event.target.value)} fullWidth disabled={isLoadingPersons}>
            {persons.map((person) => <MenuItem key={person.id} value={person.id}>{person.firstName} {person.lastName}</MenuItem>)}
          </TextField>
          <TextField select label={t("Direction")} value={direction} onChange={(event) => setDirection(event.target.value as 'ancestors' | 'descendants')} sx={{ minWidth: 180 }}>
            <MenuItem value="ancestors">{t("Ancestors")}</MenuItem>
            <MenuItem value="descendants">{t("Descendants")}</MenuItem>
          </TextField>
        </Stack>
        {message && <Alert severity="error">{message}</Alert>}
        {isLoadingPersons || isLoadingGenerations ? (
          <Stack alignItems="center" py={4}><CircularProgress /></Stack>
        ) : null}
        {!isLoadingGenerations && personId && generations.length === 0 && (
          <Typography color="text.secondary">No {direction} are available for this person.</Typography>
        )}
        {generations.map((generation) => (
          <Stack key={generation.generation} spacing={1}>
            <Typography variant="h6">Generation {generation.generation}</Typography>
            <Stack direction="row" spacing={1} flexWrap="wrap">
              {generation.persons.map((person) => (
                <Typography key={person.id} sx={{ px: 1.5, py: 0.7, borderRadius: 20, bgcolor: 'action.hover' }}>
                  {person.firstName} {person.lastName}
                </Typography>
              ))}
            </Stack>
          </Stack>
        ))}
      </Stack>
    </PageCard>
  );
}
