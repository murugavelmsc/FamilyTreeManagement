import { Autocomplete, Button, FormControlLabel, Stack, Switch, TextField, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient } from '../services/apiClient';

type FamilyOption = {
  id: string;
  familyName: string;
  description?: string;
  familyCode?: string;
  origin?: string;
  country?: string;
  region?: string;
  isPrivate?: boolean;
  timeZoneId?: string;
};

export default function FamilyManagementPage() {
  const { t } = useLanguage();
  const [families, setFamilies] = useState<FamilyOption[]>([]);
  const [selectedFamily, setSelectedFamily] = useState<FamilyOption | null>(null);
  const [familyName, setFamilyName] = useState('');
  const [description, setDescription] = useState('');
  const [familyCode, setFamilyCode] = useState('');
  const [origin, setOrigin] = useState('');
  const [country, setCountry] = useState('');
  const [region, setRegion] = useState('');
  const [isPrivate, setIsPrivate] = useState(true);
  const [timeZoneId, setTimeZoneId] = useState('UTC');
  const [message, setMessage] = useState('');
  const [isUpdating, setIsUpdating] = useState(false);

  useEffect(() => {
    const loadFamilies = async () => {
      try {
        const response = await apiClient.get<FamilyOption[]>('/Families', {
          params: { pageNumber: 1, pageSize: 500 }
        });
        setFamilies(response.data);
      } catch {
        setMessage(t("Unable to load families."));
      }
    };
    loadFamilies();
  }, []);

  const handleSelectFamily = (family: FamilyOption | null) => {
    setSelectedFamily(family);
    if (family) {
      setFamilyName(family.familyName);
      setDescription(family.description || '');
      setFamilyCode(family.familyCode || '');
      setOrigin(family.origin || '');
      setCountry(family.country || '');
      setRegion(family.region || '');
      setIsPrivate(family.isPrivate ?? true);
      setTimeZoneId(family.timeZoneId ?? 'UTC');
      setIsUpdating(true);
    } else {
      setFamilyName('');
      setDescription('');
      setFamilyCode('');
      setOrigin('');
      setCountry('');
      setRegion('');
      setIsPrivate(true);
      setTimeZoneId('UTC');
      setIsUpdating(false);
    }
  };

  const createFamily = async () => {
    try {
      const response = await apiClient.post('/Families', { familyName, description, familyCode: familyCode || null, origin, country, region, isPrivate, timeZoneId });
      setMessage(`Created family ${response.data.familyName}`);
      setFamilyName('');
      setDescription('');
      setTimeZoneId('UTC');
      setFamilies([...families, response.data]);
    } catch (error: any) {
      const apiMessage = error?.response?.data?.message ?? error?.response?.data?.title;
      setMessage(apiMessage ?? 'Unable to create family.');
    }
  };

  const updateFamily = async () => {
    if (!selectedFamily) return;
    try {
      await apiClient.put(`/Families/${selectedFamily.id}`, { familyName, description, familyCode: familyCode || null, origin, country, region, isPrivate, timeZoneId });
      setMessage(`Updated family ${familyName}`);
      setFamilies(families.map(f => f.id === selectedFamily.id ? { ...f, familyName, description, familyCode, origin, country, region, isPrivate, timeZoneId } : f));
      setSelectedFamily(null);
      setFamilyName('');
      setDescription('');
      setTimeZoneId('UTC');
      setIsUpdating(false);
    } catch (error: any) {
      const apiMessage = error?.response?.data?.message ?? error?.response?.data?.title;
      setMessage(apiMessage ?? 'Unable to update family.');
    }
  };

  const resetForm = () => {
    setSelectedFamily(null);
    setFamilyName('');
    setDescription('');
    setFamilyCode('');
    setOrigin('');
    setCountry('');
    setRegion('');
    setIsPrivate(true);
    setTimeZoneId('UTC');
    setIsUpdating(false);
  };

  return (
    <PageCard title={t("Family Management")}>
      <Stack spacing={2}>
        <Typography variant="h6">{isUpdating ? 'Update Family' : 'Create New Family'}</Typography>
        {!isUpdating && (
          <>
            <Autocomplete
              options={families}
              value={selectedFamily}
              onChange={(_, value) => handleSelectFamily(value)}
              getOptionLabel={(option) => option.familyName}
              isOptionEqualToValue={(option, value) => option.id === value.id}
              renderInput={(params) => <TextField {...params} label={t("Select Family to Update")} fullWidth />}
            />
            <Typography variant="caption" color="textSecondary">
              Select a family to update, or create new below
            </Typography>
          </>
        )}
        <TextField label={t("Family Name")} value={familyName} onChange={(e) => setFamilyName(e.target.value)} fullWidth />
        <TextField label={t("Family Code (optional)")} value={familyCode} onChange={(e) => setFamilyCode(e.target.value)} fullWidth />
        <TextField label={t("Description")} value={description} onChange={(e) => setDescription(e.target.value)} fullWidth multiline minRows={3} />
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
          <TextField label={t("Origin")} value={origin} onChange={(e) => setOrigin(e.target.value)} fullWidth />
          <TextField label={t("Country")} value={country} onChange={(e) => setCountry(e.target.value)} fullWidth />
          <TextField label={t("Region")} value={region} onChange={(e) => setRegion(e.target.value)} fullWidth />
        </Stack>
        <TextField
          label={t("Family time zone ID")}
          value={timeZoneId}
          onChange={(e) => setTimeZoneId(e.target.value)}
          helperText={t("Use an IANA or Windows time zone ID, such as Asia/Kolkata.")}
          fullWidth
        />
        <FormControlLabel
          control={<Switch checked={isPrivate} onChange={(e) => setIsPrivate(e.target.checked)} />}
          label={t("Private family tree")}
        />
        <Stack direction="row" spacing={1}>
          {isUpdating ? (
            <>
              <Button variant="contained" color="success" onClick={updateFamily} fullWidth>{t("Update Family")}</Button>
              <Button variant="outlined" onClick={resetForm}>{t("Cancel")}</Button>
            </>
          ) : (
            <Button variant="contained" onClick={createFamily} fullWidth>{t("Create Family")}</Button>
          )}
        </Stack>
        {message && <Typography color={message.includes('Unable') ? 'error' : 'success'}>{message}</Typography>}
      </Stack>
    </PageCard>
  );
}
