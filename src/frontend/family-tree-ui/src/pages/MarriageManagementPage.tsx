import { Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useState } from 'react';
import PageCard from '../components/PageCard';
import { apiClient } from '../services/apiClient';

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

export default function MarriageManagementPage() {
  const [familyId, setFamilyId] = useState('');
  const [person1Id, setPerson1Id] = useState('');
  const [person2Id, setPerson2Id] = useState('');
  const [marriageDate, setMarriageDate] = useState('');
  const [marriagePlace, setMarriagePlace] = useState('');
  const [marriageType, setMarriageType] = useState(1);
  const [endDate, setEndDate] = useState('');
  const [endReason, setEndReason] = useState(1);
  const [maritalStatus, setMaritalStatus] = useState('');
  const [selectedMarriage, setSelectedMarriage] = useState<Marriage | null>(null);
  const [marriages, setMarriages] = useState<Marriage[]>([]);
  const [message, setMessage] = useState('');

  const loadMarriages = async () => {
    if (!familyId) return;
    try {
      const response = await apiClient.get<Marriage[]>(`/Marriages/family/${familyId}`);
      setMarriages(response.data);
      setMessage(`Loaded ${response.data.length} marriage records.`);
    } catch {
      setMessage('Unable to load marriages.');
    }
  };

  const createMarriage = async () => {
    try {
      await apiClient.post('/Marriages', {
        familyId,
        person1Id,
        person2Id,
        marriageDate: marriageDate || null,
        marriagePlace: marriagePlace || null,
        marriageType,
        endDate: endDate || null,
        endReason: endDate ? endReason : null
      });
      setMessage('Marriage record created.');
      await loadMarriages();
    } catch {
      setMessage('Unable to create marriage record.');
    }
  };

  const selectMarriage = (marriage: Marriage) => {
    setSelectedMarriage(marriage);
    setPerson1Id(marriage.person1Id);
    setPerson2Id(marriage.person2Id);
    setMarriageDate(marriage.marriageDate?.split('T')[0] || marriage.weddingDate?.split('T')[0] || '');
    setMarriagePlace(marriage.marriagePlace || marriage.weddingLocation || '');
    setMarriageType(marriage.marriageType || 1);
    setEndDate(marriage.endDate?.split('T')[0] || '');
    setEndReason(marriage.endReason || 1);
    setMaritalStatus(marriage.maritalStatus || (marriage.endDate ? 'Ended' : 'Married'));
  };

  const updateMarriage = async () => {
    if (!selectedMarriage) return;
    try {
      await apiClient.put(`/Marriages/${selectedMarriage.id}`, {
        marriageDate: marriageDate || null,
        marriagePlace: marriagePlace || null,
        marriageType,
        endDate: endDate || null,
        endReason: endDate ? endReason : null
      });
      setMessage('Marriage record updated.');
      await loadMarriages();
      setSelectedMarriage(null);
    } catch {
      setMessage('Unable to update marriage record.');
    }
  };

  return (
    <PageCard title="Marriage Management">
      <Stack spacing={2}>
        <TextField label="Family ID" value={familyId} onChange={(event) => setFamilyId(event.target.value)} fullWidth />
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
          <TextField label="Person 1 ID" value={person1Id} onChange={(event) => setPerson1Id(event.target.value)} fullWidth />
          <TextField label="Person 2 ID" value={person2Id} onChange={(event) => setPerson2Id(event.target.value)} fullWidth />
        </Stack>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
          <TextField label="Wedding date" type="date" value={marriageDate} onChange={(event) => setMarriageDate(event.target.value)} InputLabelProps={{ shrink: true }} fullWidth />
          <TextField label="Wedding place" value={marriagePlace} onChange={(event) => setMarriagePlace(event.target.value)} fullWidth />
        </Stack>
        <TextField
          label="Marital status"
          value={maritalStatus || 'Not married'}
          InputProps={{ readOnly: true }}
          fullWidth
          helperText="Calculated from the current wedding and end-date status"
        />
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
          <TextField select label="Marriage type" value={marriageType} onChange={(event) => setMarriageType(Number(event.target.value))} fullWidth>
            <MenuItem value={1}>First marriage</MenuItem>
            <MenuItem value={2}>Second marriage</MenuItem>
            <MenuItem value={3}>Common law</MenuItem>
            <MenuItem value={4}>Religious</MenuItem>
            <MenuItem value={5}>Civil</MenuItem>
          </TextField>
          <TextField type="date" label="End date" value={endDate} onChange={(event) => setEndDate(event.target.value)} InputLabelProps={{ shrink: true }} fullWidth />
          <TextField select label="End reason" value={endReason} onChange={(event) => setEndReason(Number(event.target.value))} fullWidth disabled={!endDate}>
            <MenuItem value={1}>Divorce</MenuItem>
            <MenuItem value={2}>Widowed</MenuItem>
            <MenuItem value={3}>Annulment</MenuItem>
            <MenuItem value={4}>Separation</MenuItem>
          </TextField>
        </Stack>
        <Stack direction="row" spacing={1}>
          {selectedMarriage ? <Button variant="contained" onClick={updateMarriage}>Update Marriage</Button> : <Button variant="contained" onClick={createMarriage}>Create Marriage</Button>}
          <Button variant="outlined" onClick={loadMarriages}>Load Family Marriages</Button>
        </Stack>
        {marriages.map((marriage) => (
          <Button key={marriage.id} variant="text" onClick={() => selectMarriage(marriage)} sx={{ justifyContent: 'flex-start', display: 'block', textAlign: 'left' }}>
            {marriage.person1Id} + {marriage.person2Id} {marriage.marriagePlace ? `at ${marriage.marriagePlace}` : ''}
            {marriage.maritalStatus ? ` — ${marriage.maritalStatus}` : ''}
            {marriage.weddingDate ? ` — Wedding ${new Date(marriage.weddingDate).toLocaleDateString()}` : ''}
            {marriage.endReason ? ` (${['', 'Divorce', 'Widowed', 'Annulment', 'Separation'][marriage.endReason]})` : ''}
          </Button>
        ))}
        {message && <Typography color={message.startsWith('Unable') ? 'error' : 'success'}>{message}</Typography>}
      </Stack>
    </PageCard>
  );
}
