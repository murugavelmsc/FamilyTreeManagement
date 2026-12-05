import { Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useState } from 'react';
import PageCard from '../components/PageCard';
import { apiClient } from '../services/apiClient';

type Share = {
  id: string;
  sharedWithUserId: string;
  accessLevel: number;
  expiryDate?: string;
  notes?: string;
};

const accessLevels = [
  { value: 2, label: 'Family Admin' },
  { value: 3, label: 'Editor' },
  { value: 4, label: 'Contributor' },
  { value: 5, label: 'Viewer' },
  { value: 6, label: 'Guest' }
];

export default function FamilySharingPage() {
  const [familyId, setFamilyId] = useState('');
  const [userId, setUserId] = useState('');
  const [accessLevel, setAccessLevel] = useState(5);
  const [expiryDate, setExpiryDate] = useState('');
  const [notes, setNotes] = useState('');
  const [shares, setShares] = useState<Share[]>([]);
  const [message, setMessage] = useState('');

  const loadShares = async () => {
    if (!familyId) return;
    try {
      const response = await apiClient.get<Share[]>(`/FamilySharing/family/${familyId}`);
      setShares(response.data);
      setMessage('');
    } catch {
      setMessage('Unable to load family access.');
    }
  };

  const shareFamily = async () => {
    try {
      await apiClient.post('/FamilySharing', {
        familyId,
        sharedWithUserId: userId,
        accessLevel,
        expiryDate: expiryDate || null,
        notes: notes || null
      });
      setMessage('Family access updated.');
      await loadShares();
    } catch {
      setMessage('Unable to update family access.');
    }
  };

  return (
    <PageCard title="Family Sharing">
      <Stack spacing={2}>
        <TextField label="Family ID" value={familyId} onChange={(event) => setFamilyId(event.target.value)} fullWidth />
        <TextField label="User ID" value={userId} onChange={(event) => setUserId(event.target.value)} fullWidth />
        <TextField select label="Access level" value={accessLevel} onChange={(event) => setAccessLevel(Number(event.target.value))} fullWidth>
          {accessLevels.map((level) => <MenuItem key={level.value} value={level.value}>{level.label}</MenuItem>)}
        </TextField>
        <TextField type="date" label="Expiry date (optional)" value={expiryDate} onChange={(event) => setExpiryDate(event.target.value)} InputLabelProps={{ shrink: true }} fullWidth />
        <TextField label="Notes" value={notes} onChange={(event) => setNotes(event.target.value)} fullWidth />
        <Stack direction="row" spacing={1}>
          <Button variant="contained" onClick={shareFamily}>Grant Access</Button>
          <Button variant="outlined" onClick={loadShares}>Load Access List</Button>
        </Stack>
        {shares.map((share) => (
          <Typography key={share.id} variant="body2">
            {share.sharedWithUserId} - {accessLevels.find((level) => level.value === share.accessLevel)?.label || 'Unknown'}
            {share.expiryDate ? ` until ${new Date(share.expiryDate).toLocaleDateString()}` : ''}
          </Typography>
        ))}
        {message && <Typography color={message.startsWith('Unable') ? 'error' : 'success'}>{message}</Typography>}
      </Stack>
    </PageCard>
  );
}
