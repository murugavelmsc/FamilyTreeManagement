import { Alert, Autocomplete, Box, Button, Chip, Divider, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient } from '../services/apiClient';

type FamilyOption = { id: string; familyName: string };
type PersonOption = { id: string; firstName: string; middleName?: string; lastName: string; displayName?: string };
type Marriage = {
  id: string;
  person1Id: string;
  person2Id: string;
  marriageDate?: string;
  weddingDate?: string;
  marriagePlace?: string;
  weddingLocation?: string;
  marriageType?: number;
  endDate?: string;
  endReason?: number;
  maritalStatus?: string;
};
const personName = (person: PersonOption) => person.displayName || [person.firstName, person.middleName, person.lastName].filter(Boolean).join(' ');
const endReasons = ['', 'Divorce', 'Widowed', 'Annulment', 'Separation'];

export default function MarriageManagementPage() {
  const { t, language } = useLanguage();
  const locale = language === 'ta' ? 'ta-IN' : language === 'hi' ? 'hi-IN' : 'en-GB';
  const [families, setFamilies] = useState<FamilyOption[]>([]);
  const [family, setFamily] = useState<FamilyOption | null>(null);
  const [persons, setPersons] = useState<PersonOption[]>([]);
  const [person1, setPerson1] = useState<PersonOption | null>(null);
  const [person2, setPerson2] = useState<PersonOption | null>(null);
  const [marriageDate, setMarriageDate] = useState('');
  const [marriagePlace, setMarriagePlace] = useState('');
  const [marriageType, setMarriageType] = useState(1);
  const [endDate, setEndDate] = useState('');
  const [endReason, setEndReason] = useState(1);
  const [maritalStatus, setMaritalStatus] = useState('');
  const [selectedMarriage, setSelectedMarriage] = useState<Marriage | null>(null);
  const [marriages, setMarriages] = useState<Marriage[]>([]);
  const [message, setMessage] = useState('');
  const [isLoading, setIsLoading] = useState(false);
  const [isSaving, setIsSaving] = useState(false);

  useEffect(() => {
    apiClient.get<FamilyOption[]>('/Families', { params: { pageNumber: 1, pageSize: 500 } })
      .then((response) => setFamilies(response.data ?? []))
      .catch(() => setMessage(t("Unable to load families.")));
  }, []);

  useEffect(() => {
    setPersons([]);
    setPerson1(null);
    setPerson2(null);
    setMarriages([]);
    setSelectedMarriage(null);
    if (!family) return;
    apiClient.get<PersonOption[]>(`/Persons/family/${family.id}`)
      .then((response) => setPersons(response.data ?? []))
      .catch(() => setMessage(t("Unable to load members for this family.")));
  }, [family?.id]);

  const loadMarriages = async () => {
    if (!family) {
      setMessage(t("Choose a family before loading marriage records."));
      return;
    }
    setIsLoading(true);
    try {
      const response = await apiClient.get<Marriage[]>(`/Marriages/family/${family.id}`);
      setMarriages(response.data ?? []);
      setMessage(`Loaded ${response.data?.length ?? 0} marriage records.`);
    } catch {
      setMessage(t("Unable to load marriages."));
    } finally {
      setIsLoading(false);
    }
  };

  const createMarriage = async () => {
    if (!family || !person1 || !person2 || person1.id === person2.id) {
      setMessage(t("Choose a family and two different family members."));
      return;
    }
    setIsSaving(true);
    try {
      await apiClient.post('/Marriages', {
        familyId: family.id,
        person1Id: person1.id,
        person2Id: person2.id,
        marriageDate: marriageDate || null,
        marriagePlace: marriagePlace || null,
        marriageType,
        endDate: endDate || null,
        endReason: endDate ? endReason : null
      });
      setMessage(t("Marriage record created."));
      await loadMarriages();
    } catch {
      setMessage(t("Unable to create marriage record."));
    } finally {
      setIsSaving(false);
    }
  };

  const selectMarriage = (marriage: Marriage) => {
    setSelectedMarriage(marriage);
    setPerson1(persons.find((person) => person.id === marriage.person1Id) ?? null);
    setPerson2(persons.find((person) => person.id === marriage.person2Id) ?? null);
    setMarriageDate(marriage.marriageDate?.split('T')[0] || marriage.weddingDate?.split('T')[0] || '');
    setMarriagePlace(marriage.marriagePlace || marriage.weddingLocation || '');
    setMarriageType(marriage.marriageType || 1);
    setEndDate(marriage.endDate?.split('T')[0] || '');
    setEndReason(marriage.endReason || 1);
    setMaritalStatus(marriage.maritalStatus || (marriage.endDate ? 'Ended' : 'Married'));
  };

  const updateMarriage = async () => {
    if (!selectedMarriage) return;
    setIsSaving(true);
    try {
      await apiClient.put(`/Marriages/${selectedMarriage.id}`, {
        marriageDate: marriageDate || null,
        marriagePlace: marriagePlace || null,
        marriageType,
        endDate: endDate || null,
        endReason: endDate ? endReason : null
      });
      setMessage(t("Marriage record updated."));
      await loadMarriages();
      setSelectedMarriage(null);
    } catch {
      setMessage(t("Unable to update marriage record."));
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <PageCard title={t("Marriage Management")}>
      <Stack spacing={3}>
        <Typography variant="body2" color="text.secondary">
          Record marriages and partnerships between members of a family, including dates, places and status.
        </Typography>
        <Autocomplete
          options={families}
          value={family}
          onChange={(_, value) => { setFamily(value); setMessage(''); }}
          getOptionLabel={(option) => option.familyName}
          isOptionEqualToValue={(option, value) => option.id === value.id}
          renderInput={(params) => <TextField {...params} label={t("Family")} placeholder={t("Search family names")} />}
        />
        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', md: '1fr 1fr' }, gap: 2 }}>
          <Autocomplete
            options={persons}
            value={person1}
            onChange={(_, value) => setPerson1(value)}
            getOptionLabel={personName}
            isOptionEqualToValue={(option, value) => option.id === value.id}
            disabled={!family}
            renderInput={(params) => <TextField {...params} label={t("First family member")} placeholder={t("Search by name")} />}
          />
          <Autocomplete
            options={persons}
            value={person2}
            onChange={(_, value) => setPerson2(value)}
            getOptionLabel={personName}
            isOptionEqualToValue={(option, value) => option.id === value.id}
            disabled={!family}
            renderInput={(params) => <TextField {...params} label={t("Second family member")} placeholder={t("Search by name")} />}
          />
        </Box>
        <Divider />
        <Typography variant="subtitle2" sx={{ fontWeight: 700 }}>{t("Marriage details")}</Typography>
        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2 }}>
          <TextField label={t("Wedding date")} type="date" value={marriageDate} onChange={(event) => setMarriageDate(event.target.value)} InputLabelProps={{ shrink: true }} fullWidth />
          <TextField label={t("Wedding place")} value={marriagePlace} onChange={(event) => setMarriagePlace(event.target.value)} fullWidth />
        </Box>
        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2 }}>
          <TextField select label={t("Marriage type")} value={marriageType} onChange={(event) => setMarriageType(Number(event.target.value))} fullWidth>
            <MenuItem value={1}>{t("First marriage")}</MenuItem>
            <MenuItem value={2}>{t("Second marriage")}</MenuItem>
            <MenuItem value={3}>{t("Common law")}</MenuItem>
            <MenuItem value={4}>{t("Religious")}</MenuItem>
            <MenuItem value={5}>{t("Civil")}</MenuItem>
          </TextField>
          <TextField label={t("Current status")} value={maritalStatus || (endDate ? 'Ended' : 'Not recorded')} InputProps={{ readOnly: true }} fullWidth helperText={t("Based on the saved marriage record")} />
        </Box>
        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2 }}>
          <TextField type="date" label={t("End date (optional)")} value={endDate} onChange={(event) => setEndDate(event.target.value)} InputLabelProps={{ shrink: true }} fullWidth />
          <TextField select label={t("End reason")} value={endReason} onChange={(event) => setEndReason(Number(event.target.value))} fullWidth disabled={!endDate}>
            <MenuItem value={1}>{t("Divorce")}</MenuItem>
            <MenuItem value={2}>{t("Widowed")}</MenuItem>
            <MenuItem value={3}>{t("Annulment")}</MenuItem>
            <MenuItem value={4}>{t("Separation")}</MenuItem>
          </TextField>
        </Box>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.25}>
          <Button variant="contained" onClick={() => void (selectedMarriage ? updateMarriage() : createMarriage())} disabled={isSaving || !family || !person1 || !person2}>
            {isSaving ? 'Saving…' : selectedMarriage ? 'Update marriage' : 'Create marriage'}
          </Button>
          <Button variant="outlined" onClick={() => void loadMarriages()} disabled={!family || isLoading}>
            {isLoading ? 'Loading…' : 'Load marriages'}
          </Button>
          {selectedMarriage && <Button variant="text" onClick={() => { setSelectedMarriage(null); setPerson1(null); setPerson2(null); setMarriageDate(''); setMarriagePlace(''); setEndDate(''); setMaritalStatus(''); }}>{t("Clear selection")}</Button>}
        </Stack>
        {message && <Alert severity={message.startsWith('Unable') ? 'error' : 'success'}>{message}</Alert>}
        <Divider />
        <Stack direction="row" justifyContent="space-between" alignItems="center">
          <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>{t("Marriage records")}</Typography>
          <Chip size="small" label={marriages.length} />
        </Stack>
        {marriages.length ? marriages.map((marriage) => {
          const first = persons.find((person) => person.id === marriage.person1Id);
          const second = persons.find((person) => person.id === marriage.person2Id);
          return (
            <Paper key={marriage.id} variant="outlined" sx={{ p: 1.75, borderRadius: 2, borderColor: selectedMarriage?.id === marriage.id ? 'primary.main' : 'divider' }}>
              <Stack direction={{ xs: 'column', sm: 'row' }} alignItems={{ sm: 'center' }} spacing={1.25}>
                <Box sx={{ flex: 1, minWidth: 0 }}>
                  <Typography variant="body2" sx={{ fontWeight: 700 }}>{first ? personName(first) : 'Unknown member'} & {second ? personName(second) : 'Unknown member'}</Typography>
                  <Typography variant="caption" color="text.secondary">
                    {[marriage.marriagePlace || marriage.weddingLocation, marriage.marriageDate || marriage.weddingDate ? new Date(marriage.marriageDate || marriage.weddingDate!).toLocaleDateString(locale) : t('Date not recorded')].filter(Boolean).join(' · ')}
                  </Typography>
                </Box>
                <Chip size="small" label={marriage.maritalStatus || (marriage.endDate ? 'Ended' : 'Recorded')} />
                <Button size="small" variant="outlined" onClick={() => selectMarriage(marriage)}>{t("Edit")}</Button>
              </Stack>
              {marriage.endReason && <Typography variant="caption" color="text.secondary">{endReasons[marriage.endReason] || 'Marriage ended'}</Typography>}
            </Paper>
          );
        }) : (
          <Box sx={{ py: 3, textAlign: 'center', border: '1px dashed', borderColor: 'divider', borderRadius: 2 }}>
            <Typography variant="body2" color="text.secondary">{family ? 'No marriage records loaded for this family.' : 'Choose a family to manage its marriage records.'}</Typography>
          </Box>
        )}
      </Stack>
    </PageCard>
  );
}
